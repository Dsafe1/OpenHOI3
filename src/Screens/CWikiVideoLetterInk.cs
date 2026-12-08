using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Screens;

/// <summary>
/// The armies' men lettered onto their land in a video of the war (<c>docs/mechanics/video.md</c>, section 4,
/// <i>Lettered</i>), drawn over the land and under the front, the counters and the titles: Liberation Sans Bold as a
/// distance field, so that a line of any size and angle is sharp and changes size smoothly, each letter laid along the
/// line in turn with the line's spacing, and <b>printed into the land</b> - the land under it multiplied by a darker shade
/// of its own colour, <see cref="Opacity"/> of the way, so that the terrain shows through the letters.
/// </summary>
public sealed partial class CWikiVideoLetterInk : Node2D
{
	private const string FontPath = "res://fonts/LiberationSans-Bold.ttf";

	/// <summary>The size the letters are laid out at, scaled to each line's.</summary>
	private const int BaseSize = 100;

	/// <summary>How far the land under a letter is darkened toward the ink: its ink's strength.</summary>
	public const float Opacity = 0.62f;

	/// <summary>
	/// The land multiplied by the ink where a letter covers it, as far as it covers it, and left as it is elsewhere: a print,
	/// not a paint.
	/// </summary>
	private const string Multiply = """
		shader_type canvas_item;
		render_mode blend_mul;

		void fragment() {
			COLOR = vec4(mix(vec3(1.0), COLOR.rgb, COLOR.a), 1.0);
		}
		""";

	private readonly List<CWikiVideoLettering> _letters = new();
	private Rect2 _visible;
	private Vector2 _size;
	private Font? _font;

	public override void _Ready()
	{
		Name = "Letters";
		Material = new ShaderMaterial { Shader = new Shader { Code = Multiply } };
	}

	/// <summary>The frame's lines, in a picture <paramref name="size"/> large showing <paramref name="visible"/> of the view's texels.</summary>
	public void Show(IReadOnlyList<CWikiVideoLettering> letters, Rect2 visible, Vector2 size)
	{
		_letters.Clear();
		_letters.AddRange(letters);
		_visible = visible;
		_size = size;
		QueueRedraw();
	}

	/// <summary>Liberation Sans Bold as a multichannel distance field, from the imported font's own file.</summary>
	private static Font Make()
	{
		var imported = GD.Load<FontFile>(FontPath);
		if (imported.Data is not { Length: > 0 } data)
		{
			return imported;
		}
		return new FontFile
		{
			Data = data,
			MultichannelSignedDistanceField = true,
			MsdfPixelRange = 16,
			MsdfSize = 64,
			AllowSystemFallback = false,
		};
	}

	public override void _Draw()
	{
		if (_letters.Count == 0 || _visible.Size.X <= 0 || _visible.Size.Y <= 0)
		{
			return;
		}
		_font ??= Make();
		var per = new Vector2(_size.X / _visible.Size.X, _size.Y / _visible.Size.Y);
		foreach (CWikiVideoLettering letter in _letters)
		{
			var centre = (new Vector2((float)letter.X, (float)letter.Y) - _visible.Position) * per;
			float capitals = (float)letter.Height * per.Y;
			float scale = capitals / (float)CWikiVideoLetterFitter.CapitalShare / BaseSize;
			float tracking = (float)CWikiVideoLettering.Tracking(capitals * 1080f / _size.Y) * BaseSize;
			string text = letter.Text;
			var widths = new float[text.Length];
			float length = 0;
			for (int i = 0; i < text.Length; i++)
			{
				widths[i] = _font.GetCharSize(text[i], BaseSize).X;
				length += widths[i] + (i > 0 ? tracking : 0);
			}
			(byte r, byte g, byte b) = letter.Ink;
			var ink = new Color(r / 255f, g / 255f, b / 255f, Opacity * (float)letter.Alpha);
			float turn = -Mathf.DegToRad((float)letter.Angle);
			var along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
			// The baseline half the capitals under the line's middle, so that the capitals stand centred on it.
			float baseline = BaseSize * (float)CWikiVideoLetterFitter.CapitalShare / 2;
			float pen = -length / 2;
			for (int i = 0; i < text.Length; i++)
			{
				// Each letter placed by its middle's distance along the line: a line laid along a curve would turn each here.
				Vector2 at = centre + along * ((pen + widths[i] / 2) * scale);
				DrawSetTransform(at, turn, new Vector2(scale, scale));
				DrawChar(_font, new Vector2(-widths[i] / 2, baseline), text[i].ToString(), BaseSize, ink);
				pen += widths[i] + tracking;
			}
		}
		DrawSetTransform(Vector2.Zero, 0, Vector2.One);
	}
}
