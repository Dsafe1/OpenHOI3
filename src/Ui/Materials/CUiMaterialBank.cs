using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Shading;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Ui.Materials;

/// <summary>
/// The materials a surface draws layers through (<c>docs/mechanics/uilanguage.md</c>, sections 15.2 and 15.4): the
/// engine's, each a <c>.shade</c> file shipped in <c>res://ui/shaders/</c>, and a mod's own, its file taken by path from
/// the frontmost layer. Each file is read, checked, written and compiled **once for each set of parameters its uses set
/// for each node** - which are a node's own is the material's use, not the file's - and kept; **one material for each
/// picture** it is drawn with, the same for every node of it, its parameters set once; each node's own values - its size,
/// the screen's pixel, its shape's corners, its states as eased, its fill's colour, its picture's frame, the parameters a
/// layer or a state sets - packed into the per-instance uniforms the writer laid out, set on the node's own canvas item
/// by the slots' names made once. A file that fails its check, or that the renderer refuses, is reported once with its
/// lines and its layers are filled with the material's <c>fallback</c> - magenta where none is given.
/// </summary>
public sealed class CUiMaterialBank
{
	private const string EngineFolder = "res://ui/shaders/";

	private readonly Func<CUiSet> _set;
	private readonly Func<CUiLook> _look;
	private readonly CDirectorySettings? _directories;
	private readonly CUiGodotPictures _pictures;
	private readonly Dictionary<string, Compiled?> _compiled = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> _reported = new(StringComparer.Ordinal);
	private static readonly StringName[] Slots = Enumerable.Range(0, CShadeInstancePacking.Limit)
		.Select(slot => new StringName(CShadeGodotShader.InstancePrefix + slot)).ToArray();
	private static readonly StringName PictureUniform = new(CShadeGodotShader.PictureUniform);

	public CUiMaterialBank(Func<CUiSet> set, Func<CUiLook> look, CDirectorySettings? directories, CUiGodotPictures pictures)
	{
		_set = set;
		_look = look;
		_directories = directories;
		_pictures = pictures;
	}

	/// <summary>How many shaders compiled and how many fell back, for the inspector and the check.</summary>
	public (int Compiled, int Refused) Count => (_compiled.Values.Count(c => c is not null), _compiled.Values.Count(c => c is null));

	/// <summary>A compiled material's shader and what the writer said of it, and its materials by picture.</summary>
	private sealed class Compiled
	{
		public required Shader Shader { get; init; }
		public required CShadeGodotShader Written { get; init; }
		public required string Name { get; init; }
		public required CUiMaterial? Declared { get; set; }
		public Dictionary<string, ShaderMaterial> ByPicture { get; } = new(StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>
	/// Another theme or density: every material made takes its parameters from the look again where it stands, so that what is
	/// drawn with it is right without being drawn anew; a shader the look has another of is found as it is next drawn.
	/// </summary>
	public void TakeLook()
	{
		foreach (Compiled? compiled in _compiled.Values)
		{
			if (compiled is null)
			{
				continue;
			}
			compiled.Declared = _look().Material(compiled.Name);
			foreach (ShaderMaterial material in compiled.ByPicture.Values)
			{
				SetParameters(material, compiled);
			}
		}
	}

	/// <summary>
	/// The materials it holds now, each shared by all that is drawn with it: not to be let go of with an interface that goes
	/// (CSession.ReleaseMaterials), since the next is drawn with them.
	/// </summary>
	public HashSet<ShaderMaterial> Held() => _compiled.Values.OfType<Compiled>().SelectMany(compiled => compiled.ByPicture.Values).ToHashSet();

	/// <summary>Every file read again on its next use: what a reload of the files does.</summary>
	public void Forget()
	{
		_compiled.Clear();
		_reported.Clear();
		_halved.Clear();
	}

	/// <summary>
	/// Draws a layer through its material on a canvas item of its own; false where the material cannot be used, the
	/// caller then filling the layer with <see cref="Fallback"/>.
	/// </summary>
	/// <param name="own">The picture an element's screen gave it, where the layer draws that and no sprite names it.</param>
	public bool Draw(Rid item, CUiDrawMaterial command, Func<string, double> state, double pixel, double changed, Texture2D? own = null)
	{
		Compiled? compiled = Find(command);
		if (compiled is null)
		{
			return false;
		}
		ShaderMaterial? material;
		if (own is not null)
		{
			material = ByTexture(compiled, own);
		}
		else
		{
			string picture = compiled.Written.ReadsPicture ? command.Sprite : "";
			if (!compiled.ByPicture.TryGetValue(picture, out material))
			{
				material = Make(compiled, picture);
				compiled.ByPicture[picture] = material;
			}
		}
		RenderingServer.CanvasItemSetMaterial(item, material.GetRid());
		SetInstance(item, compiled.Written, command, state, pixel, changed);
		CUiRect rect = command.Rect;
		// A rectangle of the renderer's own, which runs from nought to one across and down as the shader reads it: a polygon would have
		// buffers of its own on the card.
		RenderingServer.CanvasItemAddRect(item, new Rect2((float)rect.X, (float)rect.Y, (float)rect.W, (float)rect.H), new Color(1f, 1f, 1f, (float)command.Alpha));
		return true;
	}

	/// <summary>
	/// An element's own picture drawn through a material where it stands: the node's material and its values set. Nothing
	/// is done where the material cannot be used, and the picture is drawn as it is.
	/// </summary>
	public void Apply(CanvasItem node, string material, Texture2D picture, double width, double height, double pixel)
	{
		var command = new CUiDrawMaterial(0, material, new CUiRect(0, 0, width, height), Interface.Ui.Shapes.CUiShape.Rectangle);
		if (Find(command) is not { } compiled)
		{
			return;
		}
		node.Material = ByTexture(compiled, picture);
		SetInstance(node.GetCanvasItem(), compiled.Written, command, _ => 0, pixel, 0);
	}

	/// <summary>The material for a picture no sprite names, by the picture itself.</summary>
	private ShaderMaterial ByTexture(Compiled compiled, Texture2D picture)
	{
		string key = "texture:" + picture.GetInstanceId();
		if (!compiled.ByPicture.TryGetValue(key, out ShaderMaterial? made))
		{
			made = Make(compiled, "");
			made.SetShaderParameter(PictureUniform, picture);
			compiled.ByPicture[key] = made;
		}
		return made;
	}

	/// <summary>The colour a layer is filled with where its material cannot be used: its <c>fallback</c>, else magenta.</summary>
	public CUiRgba Fallback(string material)
	{
		if (_look().Material(material)?.Fallback is { } fallback)
		{
			return _look().ColourOf(fallback);
		}
		return CUiRgba.Magenta;
	}

	private Compiled? Find(CUiDrawMaterial command)
	{
		var perNode = command.Params.Keys.OrderBy(key => key, StringComparer.Ordinal).ToList();
		string key = command.Material + "|" + (_look().Material(command.Material)?.Shader ?? "") + "|" + string.Join(",", perNode);
		if (_compiled.TryGetValue(key, out Compiled? known))
		{
			return known;
		}
		Compiled? made = Compile(command.Material, perNode);
		_compiled[key] = made;
		return made;
	}

	private Compiled? Compile(string name, IReadOnlyCollection<string> perNode)
	{
		CUiSet set = _set();
		CUiMaterial? declared = _look().Material(name);
		string path;
		string? text;
		if (declared is { Shader.Length: > 0 } || (declared is not null && !set.Registry.Materials.ContainsKey(name)))
		{
			path = declared.Shader;
			string file = _directories?.Resolve(path) ?? path;
			text = System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : null;
		}
		else if (set.Registry.Materials.ContainsKey(name))
		{
			path = "ui/shaders/" + name + ".shade";
			text = Godot.FileAccess.FileExists(EngineFolder + name + ".shade") ? Godot.FileAccess.GetFileAsString(EngineFolder + name + ".shade") : null;
		}
		else
		{
			Report(name, $"interface language: no material is named '{name}'; its layers are filled with magenta");
			return null;
		}
		if (text is null)
		{
			Report(name, $"interface language: the material {name}'s shader '{path}' is not there; its layers are filled with its fallback");
			return null;
		}
		// What a layer gives that this shader has no param for: a theme's material in another's place is still drawn, without it.
		CShadeFile parsed = CShadeParser.Parse(text, path);
		var known = parsed.Items.OfType<CShadeParam>().Select(param => param.Name).ToHashSet(StringComparer.Ordinal);
		foreach (string unknown in perNode.Where(param => !known.Contains(param)))
		{
			Report($"{name} param {unknown}", $"interface language: a layer drawn with the material {name} sets `{unknown}`, and '{path}' has no param of that name; passed over");
		}
		CShadeChecked result = CShadeChecker.Check(parsed, perNode.Where(known.Contains).ToList());
		foreach (CShadeProblem problem in result.Problems.Where(p => p.IsWarning))
		{
			Report(name + problem, "interface language: " + problem);
		}
		if (!result.Ok)
		{
			foreach (CShadeProblem problem in result.Errors)
			{
				Report(name + problem, "interface language: " + problem);
			}
			Report(name, $"interface language: the material {name} fails its shader's check; its layers are filled with its fallback");
			return null;
		}
		CShadeGodotShader written = CShadeGodotWriter.Write(result);
		Shader? shader = CUiShadeCompiler.Compile(written, path, out List<string> refused);
		if (shader is null)
		{
			foreach (string line in refused)
			{
				Report(name + line, "interface language: the renderer refused a shader, the engine's fault and not the mod's: " + line);
			}
			Report(name, $"interface language: the material {name} is drawn with its fallback: the renderer refused the text written from '{path}'");
			return null;
		}
		return new Compiled { Name = name, Shader = shader, Written = written, Declared = declared };
	}

	private void Report(string key, string message)
	{
		if (_reported.Add(key))
		{
			CDiagnostics.Problem(message);
			GD.Print(message);                                  // in the run's own log too: what is drawn is not what was asked
		}
	}

	/// <summary>A material for one picture: the parameters only the material sets, each once.</summary>
	private ShaderMaterial Make(Compiled compiled, string picture)
	{
		var material = new ShaderMaterial { Shader = compiled.Shader };
		SetParameters(material, compiled);
		if (compiled.Written.ReadsPicture && picture.Length > 0 && _pictures.Find(picture).Texture is { } shown)
		{
			material.SetShaderParameter(PictureUniform, compiled.Written.ReadsBlurred ? Halved(shown) : shown);
		}
		return material;
	}

	/// <summary>The parameters the material sets, as the look has them; the shader's own where it sets none.</summary>
	private void SetParameters(ShaderMaterial material, Compiled compiled)
	{
		CUiLook look = _look();
		CUiProps given = compiled.Declared?.Parameters ?? CUiProps.Empty;
		foreach (CShadeGodotUniform uniform in compiled.Written.Uniforms)
		{
			if (given.Get(uniform.Param.Name) is not { } value)
			{
				material.SetShaderParameter(uniform.Uniform, default);
				continue;
			}
			if (uniform.Param.Type == EShadeType.Picture)
			{
				(Texture2D? texture, CSpriteType? sprite) = _pictures.Find(look.Picture(value.Text));
				if (texture is not null)
				{
					material.SetShaderParameter(uniform.Uniform, compiled.Written.ReadsBlurred ? Halved(texture) : texture);
					material.SetShaderParameter(uniform.Frame!, FrameOf(1, sprite?.FrameCount ?? 1));
				}
				continue;
			}
			material.SetShaderParameter(uniform.Uniform, uniform.Param.Type switch
			{
				EShadeType.Color => Colour(look.ColourOf(value)),
				EShadeType.Vec4 when value.Form == EUiValueForm.Colour || value.Form == EUiValueForm.Token => Colour(look.ColourOf(value)),
				EShadeType.Vec3 => Colour(look.ColourOf(value)) is var tone ? new Vector3(tone.R, tone.G, tone.B) : default,
				EShadeType.Int => (int)look.NumberOf(value),
				EShadeType.Bool => value.IsTrue,
				_ => (float)look.NumberOf(value),
			});
		}
	}

	/// <summary>A picture with its halvings, which a blurred read of it is made from: itself where its file has them.</summary>
	private Texture2D Halved(Texture2D texture)
	{
		if (_halved.TryGetValue(texture, out Texture2D? made))
		{
			return made;
		}
		made = texture;
		if (texture.GetImage() is { } image && !image.HasMipmaps() && (!image.IsCompressed() || image.Decompress() == Error.Ok))
		{
			image.GenerateMipmaps();
			made = ImageTexture.CreateFromImage(image);
		}
		return _halved[texture] = made;
	}

	private readonly Dictionary<Texture2D, Texture2D> _halved = new();

	private static Vector4 FrameOf(int frame, int frames)
	{
		int count = Math.Max(1, frames);
		int at = Math.Clamp(frame, 1, count) - 1;
		return new Vector4(at / (float)count, 0f, 1f / count, 1f);
	}

	/// <summary>Each slot's four figures: every value the written shader packed into it, by its place.</summary>
	private void SetInstance(Rid item, CShadeGodotShader written, CUiDrawMaterial command, Func<string, double> state, double pixel,
		double changed)
	{
		var slots = new float[CShadeInstancePacking.Slots(written.Instance) * 4];
		foreach (CShadeInstanceValue value in written.Instance)
		{
			IReadOnlyList<double> figures = Figures(value, command, state, pixel, changed);
			for (int i = 0; i < value.Components; i++)
			{
				slots[value.Slot * 4 + value.Offset + i] = (float)(i < figures.Count ? figures[i] : 0);
			}
		}
		for (int slot = 0; slot < slots.Length / 4; slot++)
		{
			// Four figures, a colour's too, and never a Color: Godot turns one given to an instance into linear light.
			RenderingServer.CanvasItemSetInstanceShaderParameter(item, Slots[slot],
				new Vector4(slots[slot * 4], slots[slot * 4 + 1], slots[slot * 4 + 2], slots[slot * 4 + 3]));
		}
	}

	private IReadOnlyList<double> Figures(CShadeInstanceValue value, CUiDrawMaterial command, Func<string, double> state, double pixel,
		double changed)
	{
		if (value.Param is not null)
		{
			return command.Params.TryGetValue(value.Name, out object? given) ? given switch
			{
				CUiRgba colour => new[] { colour.R, colour.G, colour.B, colour.A },
				double figure => new[] { figure },
				bool on => new[] { on ? 1.0 : 0.0 },
				_ => value.Defaults,
			} : value.Defaults;
		}
		Interface.Ui.Shapes.CUiShape shape = command.Shape;
		static double Corner(double cut, double round) => cut > 0 ? cut : round > 0 ? -round : 0;
		return value.Name switch
		{
			"size" => new[] { command.Rect.W, command.Rect.H },
			"pixel" => new[] { pixel },
			"shape" => new[]
			{
				Corner(shape.CutUpperLeft, shape.RoundUpperLeft), Corner(shape.CutUpperRight, shape.RoundUpperRight),
				Corner(shape.CutLowerRight, shape.RoundLowerRight), Corner(shape.CutLowerLeft, shape.RoundLowerLeft),
			},
			"seed" => new[] { Seed(command.Node) },
			"changed" => new[] { changed },
			"fill" => new[] { command.Base.R, command.Base.G, command.Base.B, command.Base.A },
			"frame" => Frame(command),
			"tint" => new[] { command.Tint.R, command.Tint.G, command.Tint.B, command.Tint.A },
			_ => new[] { state(value.Name) },
		};
	}

	private double[] Frame(CUiDrawMaterial command)
	{
		int frames = command.Frames > 0 ? command.Frames : _pictures.Find(command.Sprite).Sprite?.FrameCount ?? 1;
		Vector4 frame = FrameOf(command.Frame, frames);
		CUiRect source = command.Source;
		return new[] { frame.X + source.X * frame.Z, source.Y, source.W * frame.Z, source.H };
	}

	/// <summary>A number of the node's own, nought to one, the same every frame: so two rows do not shimmer alike.</summary>
	private static double Seed(int node)
	{
		uint x = (uint)node * 2654435761u;
		x ^= x >> 15;
		return (x & ((1u << 24) - 1)) / 16777216.0;
	}

	private static Color Colour(CUiRgba colour) => new((float)colour.R, (float)colour.G, (float)colour.B, (float)colour.A);
}
