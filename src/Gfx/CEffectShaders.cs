using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Shaders;

namespace OpenHOI3.Gfx;

/// <summary>
/// The install's effect files as Godot shaders: each read through the layers - a mod's over the install's - the first
/// time it is asked for, each pass of a technique translated for the target asked and made a <see cref="Shader"/> once,
/// and what a translation reports told once. A technique the file does not have, or a file no layer has, gives none.
/// See <c>docs/mechanics/shaders.md</c>.
/// </summary>
public sealed class CEffectShaders
{
	private readonly CDirectorySettings _directories;
	private readonly Dictionary<string, CFxEffect?> _effects = new(System.StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<(string File, string Technique, int Pass, EShaderTarget Target, string? Drawn, string States, int StencilLayer), (Shader? Shader, CGodotShader? Translation)> _shaders = new();

	/// <summary>Each shader made, by the translation it was made from - for a user holding the shader alone.</summary>
	private readonly Dictionary<Shader, CGodotShader> _translations = new();

	/// <summary>The translation a shader made here was made from, or null for one made elsewhere.</summary>
	public CGodotShader? TranslationOf(Shader shader) => _translations.GetValueOrDefault(shader);

	public CEffectShaders(CDirectorySettings directories)
	{
		_directories = directories;
	}

	private HashSet<string> _defines = new(System.StringComparer.Ordinal);

	/// <summary>The names defined before every file's first line (<see cref="Content.Shaders.CEngineDefines"/>).</summary>
	public IReadOnlyCollection<string> Defines => _defines;

	/// <summary>How many times the names have changed: a user of the shaders made under other names makes them again.</summary>
	public int DefinesVersion { get; private set; }

	/// <summary>Told once the names have changed, every file to be read again under them.</summary>
	public event System.Action? DefinesChanged;

	/// <summary>
	/// The names defined, every file read and translated again under them from the next asking where they differ from
	/// those before. What was made before keeps drawing until its user asks again.
	/// </summary>
	public void SetDefines(IEnumerable<string> names)
	{
		var next = new HashSet<string>(names, System.StringComparer.Ordinal);
		if (next.SetEquals(_defines))
		{
			return;
		}
		_defines = next;
		_effects.Clear();
		_shaders.Clear();
		DefinesVersion++;
		DefinesChanged?.Invoke();
	}

	/// <summary>
	/// An effect file as read, or null where no layer has it - reported once, at <paramref name="namedIn"/> and
	/// <paramref name="line"/> where the first asker knows where the file is named (<c>docs/mechanics/logs.md</c>, section 4).
	/// </summary>
	public CFxEffect? Effect(string file, string namedIn = "", int line = 0)
	{
		if (!_effects.TryGetValue(file, out CFxEffect? effect))
		{
			effect = CFxEffectReader.Read(_directories, file, _defines);
			_effects[file] = effect;
			if (effect is null)
			{
				Content.CDiagnostics.Problem(namedIn, line, $"shaders: no layer has gfx/FX/{file}");
			}
			else
			{
				foreach (string problem in effect.Problems)
				{
					Content.CDiagnostics.Warn($"shaders: {file}: {problem}");
				}
			}
		}
		return effect;
	}

	/// <summary>
	/// A pass of a technique of an effect file as a Godot shader, with its translation - what the engine is to set on it -
	/// or nulls where there is no such technique. <paramref name="device"/> is the device's render states around the draw,
	/// which the pass's own override (<c>shaders.md</c>, section 3.7), and <paramref name="shared"/> the parameters made
	/// Godot's global uniforms and their names, which the caller registers first (section 3.11), and
	/// <paramref name="stencilLayer"/> how many times the engine has cleared the stencil before the draw (section 3.7).
	/// <paramref name="namedIn"/> and <paramref name="line"/> are where the content names the file, where it does: a fault
	/// is reported there.
	/// </summary>
	public (Shader? Shader, CGodotShader? Translation) Get(string file, string technique, EShaderTarget target,
		string? drawnTexture = null, int pass = 0, IReadOnlyDictionary<string, string>? device = null,
		IReadOnlyDictionary<string, string>? shared = null, int stencilLayer = 0, string namedIn = "", int line = 0)
	{
		string states = device is null ? "" : string.Join(";", System.Linq.Enumerable.Select(
			System.Linq.Enumerable.OrderBy(device, s => s.Key, System.StringComparer.Ordinal), s => s.Key + "=" + s.Value));
		states += "|" + (shared is null ? "" : string.Join(";", System.Linq.Enumerable.Select(
			System.Linq.Enumerable.OrderBy(shared, s => s.Key, System.StringComparer.Ordinal), s => s.Key + "=" + s.Value)));
		var key = (file, technique, pass, target, drawnTexture, states, stencilLayer);
		if (_shaders.TryGetValue(key, out var made))
		{
			return made;
		}
		made = (null, null);
		if (Effect(file, namedIn, line) is { } effect && effect.Technique(technique) is { } found && pass < found.Passes.Count)
		{
			CGodotShader translation = CGodotShaderWriter.Write(effect, found, found.Passes[pass], target, drawnTexture, device, shared, stencilLayer);
			foreach (string problem in translation.Problems)
			{
				Content.CDiagnostics.Warn($"shaders: {file} {technique}.{found.Passes[pass].Name}: {problem}");
			}
			made = (new Shader { Code = translation.Code }, translation);
			_translations[made.Shader] = translation;
		}
		else if (Effect(file) is not null)
		{
			Content.CDiagnostics.Problem(namedIn, line, $"shaders: gfx/FX/{file} has no technique '{technique}'");
		}
		_shaders[key] = made;
		return made;
	}
}
