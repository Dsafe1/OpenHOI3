using Godot;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Gfx;

namespace OpenHOI3.Gui;

/// <summary>
/// What a mod's look adds to a button (<c>docs/mechanics/frontendlook.md</c>, section 6): glass behind its picture, shaped
/// by it - or by the picture for the mouse, and faded in with it; the picture for the mouse over it, faded in and out; its words' colours, from rest to over with it; and its
/// picture laid over itself again, added, as the front end's lightning flashes. The button keeps its own picture, drawn
/// through its effect as ever, and its parts are the button's children, made and taken away by it.
/// </summary>
public sealed class CButtonLookParts
{
	/// <summary>The shader parameters this file sets, each name made once: a name given as text is a new tracked
	/// StringName at every call, and set every frame they kept the collector busy (frontendlook.md, section 10).</summary>
	private static class ShaderNamesButtonLookParts
	{
		public static readonly Godot.StringName N_blur = "blur";
		public static readonly Godot.StringName N_darken = "darken";
		public static readonly Godot.StringName N_frame = "frame";
		public static readonly Godot.StringName N_grain = "grain";
		public static readonly Godot.StringName N_shape = "shape";
		public static readonly Godot.StringName N_shaped = "shaped";
		public static readonly Godot.StringName N_tint = "tint";
	}

	private const string GlassShaderPath = "res://src/Gui/Glass.gdshader";

	/// <summary>How far about a glass the screen is copied for it, for its blur to read.</summary>
	private const float GlassReach = 48f;
	private static Shader? _glassShader;

	private readonly CButtonLook _look;
	private readonly ColorRect? _glass;
	private readonly TextureRect? _over;
	private readonly TextureRect? _lit;
	private readonly TextureRect? _chosen;
	private readonly ShaderMaterial? _glassMaterial;
	private readonly Color _restText;
	private readonly Color _overText;
	private readonly Color _chosenText;
	private float _share;
	private bool _isChosen;

	private CButtonLookParts(CButtonLook look, ColorRect? glass, TextureRect? over, TextureRect? lit, TextureRect? chosen,
		Color restText, Color overText, Color chosenText)
	{
		_look = look;
		_glass = glass;
		_over = over;
		_lit = lit;
		_chosen = chosen;
		_glassMaterial = glass?.Material as ShaderMaterial;
		_restText = restText;
		_overText = overText;
		_chosenText = chosenText;
	}

	/// <summary>Whether the parts do anything after they are made: an icon's glass alone needs nothing each frame.</summary>
	public bool Moves => _over is not null || _lit is not null || _look.OverTextColour is not null;

	/// <summary>The parts made on the button, around its picture's rectangle.</summary>
	public static CButtonLookParts Make(CButtonLook look, Control button, TextureRect sprite, Texture2D sheet, int frames,
		int frame, CTextureManager textures, CGuiFont? font)
	{
		Texture2D? overPicture = look.Over.Length > 0 ? textures.LoadFromGamePath(look.Over, CButtonLookReader.FileName) : null;
		ColorRect? glass = null;
		if (look.Glass is { } glassLook && (!glassLook.WithOver || overPicture is not null))
		{
			_glassShader ??= GD.Load<Shader>(GlassShaderPath);
			var material = new ShaderMaterial { Shader = _glassShader };
			frames = System.Math.Max(1, frames);
			frame = System.Math.Clamp(frame, 1, frames);
			// Shaped by the picture under the mouse, the whole of it, or by the frame of its own the button shows.
			material.SetShaderParameter(ShaderNamesButtonLookParts.N_shape, glassLook.WithOver ? overPicture : sheet);
			material.SetShaderParameter(ShaderNamesButtonLookParts.N_shaped, true);
			material.SetShaderParameter(ShaderNamesButtonLookParts.N_frame, glassLook.WithOver ? new Vector4(0f, 0f, 1f, 1f)
				: new Vector4((frame - 1) / (float)frames, 0f, frame / (float)frames, 1f));
			material.SetShaderParameter(ShaderNamesButtonLookParts.N_blur, glassLook.Blur);
			material.SetShaderParameter(ShaderNamesButtonLookParts.N_darken, glassLook.Darken);
			material.SetShaderParameter(ShaderNamesButtonLookParts.N_tint, new Vector3(glassLook.Tint.X, glassLook.Tint.Y, glassLook.Tint.Z));
			material.SetShaderParameter(ShaderNamesButtonLookParts.N_grain, glassLook.Grain);
			glass = new ColorRect { Name = "Glass", Color = Colors.White, Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
			glass.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
			button.AddChild(glass);
			button.MoveChild(glass, sprite.GetIndex());
			// The screen copied afresh under it just before it is drawn, its own rectangle and the blur's reach about it:
			// Godot copies the screen once a frame, for the first thing that reads it, and a glass drawn later blurred that
			// copy - without what was drawn in between, which it then covered (a mod's menu bar under the options).
			var copy = new BackBufferCopy { Name = "GlassCopy", CopyMode = BackBufferCopy.CopyModeEnum.Rect };
			void Fit() => copy.Rect = new Rect2(-GlassReach, -GlassReach, button.Size + new Vector2(2f * GlassReach, 2f * GlassReach));
			Fit();
			button.Resized += Fit;
			button.AddChild(copy);
			button.MoveChild(copy, glass.GetIndex());
		}
		TextureRect? over = null;
		if (overPicture is not null)
		{
			over = Layer("Over", overPicture);
			over.Modulate = new Color(1f, 1f, 1f, 0f);
			button.AddChild(over);
			button.MoveChild(over, sprite.GetIndex() + 1);
		}
		TextureRect? chosen = null;
		if (look.Chosen.Length > 0 && textures.LoadFromGamePath(look.Chosen, CButtonLookReader.FileName) is { } chosenPicture)
		{
			chosen = Layer("Chosen", chosenPicture);
			chosen.Visible = false;
			button.AddChild(chosen);
			button.MoveChild(chosen, sprite.GetIndex() + 1);
		}
		TextureRect? lit = null;
		if (look.Lightning > 0f && sprite.Texture is { } shown)
		{
			lit = Layer("Lit", shown);
			lit.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
			lit.Visible = false;
			button.AddChild(lit);
			button.MoveChild(lit, (over ?? sprite).GetIndex() + 1);
		}
		Color fontColour = font?.Color ?? Colors.White;
		Color rest = Relative(look.TextColour, fontColour, Colors.White);
		Color overText = Relative(look.OverTextColour, fontColour, rest);
		Color chosenText = Relative(look.ChosenTextColour, fontColour, overText);
		return new CButtonLookParts(look, glass, over, lit, chosen, rest, overText, chosenText);
	}

	private static TextureRect Layer(string name, Texture2D picture)
	{
		var layer = new TextureRect
		{
			Name = name,
			Texture = picture,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		layer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		return layer;
	}

	/// <summary>The modulation that draws a font of one colour in another, each channel by itself; the fallback where none is asked.</summary>
	private static Color Relative(System.Numerics.Vector3? wanted, Color font, Color fallback)
	{
		if (wanted is not { } colour)
		{
			return fallback;
		}
		static float By(float want, float own) => own > 0.001f ? want / own : 1f;
		return new Color(By(colour.X, font.R), By(colour.Y, font.G), By(colour.Z, font.B), 1f);
	}

	/// <summary>A frame on: the mouse's share eased towards over or rest, the words coloured by it, the lightning caught.</summary>
	public void Advance(double delta, bool over, Control? caption)
	{
		float target = over ? 1f : 0f;
		float time = target > _share ? _look.OverIn : _look.OverOut;
		_share = time <= 0f || !CInterfaceMotion.Animations ? target : Mathf.MoveToward(_share, target, (float)CInterfaceMotion.Step(delta) / time);
		float eased = _share * _share * (3f - 2f * _share);
		if (_over is not null)
		{
			_over.Modulate = new Color(1f, 1f, 1f, eased);
		}
		if (_glass is not null && _look.Glass is { WithOver: true })
		{
			_glass.Modulate = new Color(1f, 1f, 1f, eased);
			_glass.Visible = eased > 0.001f;
		}
		if (caption is not null)
		{
			caption.Modulate = _isChosen && _chosen is not null ? _chosenText : _restText.Lerp(_overText, eased);
		}
		if (_lit is not null)
		{
			float flash = FrontEnd.CMenuScene.CurrentFlash * _look.Lightning;
			_lit.Visible = flash > 0.002f;
			_lit.Modulate = new Color(flash, flash, flash, 1f);
		}
	}

	/// <summary>Whether the button is the chosen one of its kind, which a screen says: its picture for that shown, its words coloured.</summary>
	public void SetChosen(bool chosen, Control? caption)
	{
		_isChosen = chosen;
		if (_chosen is not null)
		{
			_chosen.Visible = chosen;
		}
		Advance(0d, false, caption);
	}

	/// <summary>Back to rest at once, as the button is hidden.</summary>
	public void Rest(Control? caption)
	{
		_share = 0f;
		Advance(0d, false, caption);
	}

	/// <summary>
	/// The button shows another frame of its sheet: the glass shaped by that frame (where it is shaped by the button's own
	/// picture) and the lightning laid over it.
	/// </summary>
	public void ShowFrame(Texture2D? shown, int frames, int frame)
	{
		if (_glassMaterial is not null && _look.Glass is { WithOver: false })
		{
			frames = System.Math.Max(1, frames);
			frame = System.Math.Clamp(frame, 1, frames);
			_glassMaterial.SetShaderParameter(ShaderNamesButtonLookParts.N_frame, new Vector4((frame - 1) / (float)frames, 0f, frame / (float)frames, 1f));
		}
		if (_lit is not null && shown is not null)
		{
			_lit.Texture = shown;
		}
	}

	/// <summary>The parts taken off the button, for a sprite of another kind.</summary>
	public void Remove()
	{
		_glass?.QueueFree();
		_over?.QueueFree();
		_lit?.QueueFree();
		_chosen?.QueueFree();
	}
}
