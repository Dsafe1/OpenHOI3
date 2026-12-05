using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Map;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Map;

/// <summary>
/// The messages written on the map (<c>docs/mechanics/messages.md</c>, section 6): each a text over its province's
/// middle, in the bitmapfont named <c>AnimatedMapText</c> and its type's colour - a colour escape in it colouring what
/// follows, as the font does - that rises towards the camera, fades over the last quarter of its rise while it grows to
/// twice its size, and is gone - its life counted in frames, the game's speed and one a frame, the clock running or not.
/// The camera looking straight down on a map of counters, and this map drawn flat (<c>docs/compatibility.md</c>, entry
/// 38), the rise moves nothing on screen. Several over one province overlap. Seen only below the far view. A child of
/// the map, so its coordinates are map pixels.
/// </summary>
public partial class CMapTexts : Node2D
{
	/// <summary>The map's world units in a map pixel: its world is counted in half pixels.</summary>
	private const float WorldUnit = 0.5f;

	/// <summary>The camera height the texts are seen under [exe].</summary>
	public const float SeenBelow = 500f;

	private sealed record Shown(Vector2 Place, List<CTextRun> Runs, float Start, CMapTextRise Rise, Color Ink);

	private readonly List<Shown> _texts = new();
	private CMap _map = null!;
	private CGuiFonts _fonts = null!;
	private CAnimatedMapTextTypes _types = null!;
	private (CGuiFont Font, CFontDescriptor Descriptor)? _font;
	private bool _fontLooked;

	/// <summary>The game's speed, nought to four: what a frame adds to every text's time, and one.</summary>
	public Func<int> GameSpeed { get; set; } = () => 0;

	/// <summary>Whether a text's life is counted in seconds and not in frames: an enhanced game's fix map_text_by_time.</summary>
	public Func<bool> ByTime { get; set; } = () => false;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CMap map, CGuiFonts fonts, CAnimatedMapTextTypes types)
	{
		_map = map;
		_fonts = fonts;
		_types = types;
	}

	/// <summary>
	/// A message's text put over a province's middle. Nothing where the files declare no <c>MessageMapText</c> - the
	/// original has no test for that and would fail there - or no font of the name; an empty text is still made.
	/// </summary>
	public void Add(Vector2 middle, string text)
	{
		if (_types.Find(CAnimatedMapTextType.Message) is not { } type || Font() is not { } font)
		{
			return;
		}
		// The text as it is drawn, before it is cut and its escapes looked for (CGuiFont.Shown).
		string cut = CMapTextLayout.Cut(font.Font.Shown(text));
		// Measured without its colour escapes, which the font swallows (interface.md, section 6).
		float widest = CMapTextLayout.WidestLine(cut, run => CTextIcons.Measure(CColouredText.Strip(run), font.Font.Width));
		// Its runs of one colour: an escape colours what follows by the font's tables, as the original's draw does.
		var runs = new List<CTextRun>();
		foreach (CTextRun run in CColouredText.Parse(CMapTextLayout.Row(cut)))
		{
			runs.Add(run with { Text = CWindows1252.ToDisplay(run.Text) });
		}
		_texts.Add(new Shown(middle, runs, CMapTextLayout.Start(widest), new CMapTextRise(type.Speed), type.Color.ToGodot()));
		QueueRedraw();
	}

	/// <summary>A frame: every text a step older, the finished taken away, and all hidden in the far view.</summary>
	public void SetView(float cameraHeight)
	{
		Visible = cameraHeight < SeenBelow;
		if (_texts.Count == 0)
		{
			return;
		}
		int speed = GameSpeed();
		// An enhanced game's fix map_text_by_time: the frame counts for its own length, a sixtieth of a second being one.
		float frames = ByTime() ? (float)GetProcessDeltaTime() * CMapTextRise.FramesASecond : 1f;
		foreach (Shown text in _texts)
		{
			text.Rise.Advance(speed, frames);
		}
		_texts.RemoveAll(text => text.Rise.Done);
		QueueRedraw();
	}

	private (CGuiFont Font, CFontDescriptor Descriptor)? Font()
	{
		if (!_fontLooked)
		{
			_fontLooked = true;
			if (_fonts.Find(CAnimatedMapTextType.FontName) is { Font: not null } font && _fonts.Descriptor(font.FontName) is { } descriptor)
			{
				_font = (font, descriptor);
			}
		}
		return _font;
	}

	public override void _Draw()
	{
		if (_texts.Count == 0 || Font() is not { } font)
		{
			return;
		}
		Vector2 view = GetViewport().GetCamera2D()?.GetScreenCenterPosition() ?? Vector2.Zero;
		foreach (Shown text in _texts)
		{
			// The copy of the map nearest the view.
			float copy = MathF.Round((view.X - text.Place.X) / _map.Width) * _map.Width;
			// The rise is towards a camera looking straight down: on the flat map it moves nothing (compatibility entry 38).
			var origin = new Vector2(text.Place.X + copy, text.Place.Y);
			float k = CMapTextLayout.FontPixel * text.Rise.Scale * WorldUnit;
			DrawSetTransform(origin, 0f, new Vector2(k * font.Font.Narrowing, k));
			// A line's top stands fifteen font pixels above the point; the letters hang from it by the font's base.
			var pen = new Vector2(text.Start / font.Font.Narrowing, font.Descriptor.Base - CMapTextLayout.LineTop);
			// The type's colour until an escape names another of the font's, and again after §!.
			Color ink = text.Ink;
			foreach (CTextRun run in text.Runs)
			{
				ink = font.Font.RunColour(run.Colour, ink, text.Ink);
				DrawString(font.Font.Font!, pen, run.Text, HorizontalAlignment.Left, -1f, font.Font.Size,
					ink with { A = ink.A * text.Rise.Alpha });
				pen.X += font.Font.Font!.GetStringSize(run.Text, HorizontalAlignment.Left, -1f, font.Font.Size).X;
			}
		}
		DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
	}
}
