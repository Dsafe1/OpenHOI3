using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Screens;

/// <summary>
/// What a video of the war writes over all (<c>docs/mechanics/video.md</c>, section 6): the date in the top left corner,
/// large; the caption at the bottom's middle on a dark band, the day it tells of over it; the legend in the bottom
/// left corner, a swatch and a name for each side; and the credit, small, in the bottom right; under them, the bands of a
/// letterboxed film. Sized to the picture, 1080 rows a unit.
/// </summary>
public sealed partial class CWikiVideoTitles : Node2D
{
	private const string BoldPath = "res://fonts/LiberationSans-Bold.ttf", RegularPath = "res://fonts/LiberationSans-Regular.ttf";

	private static readonly Color Ink = new(0.04f, 0.04f, 0.05f, 0.95f);

	/// <summary>A letterboxed film's bands: nearly black.</summary>
	private static readonly Color BandColour = new(0.07f, 0.07f, 0.075f);

	/// <summary>The bands the film is letterboxed with (<see cref="CWikiVideoArea.Bands"/>); none, by default.</summary>
	public CWikiVideoBands Bands { get; set; }

	private Font? _bold, _regular;
	private CWikiVideoFrame? _frame;
	private List<(CWikiMapShade Shade, string Label)> _legend = new();
	private Vector2 _size;

	public CWikiVideoTitles()
	{
		Name = "Titles";
	}

	public void Show(CWikiVideoFrame frame, IEnumerable<(CWikiMapShade Shade, string Label)> legend, Vector2 size)
	{
		// Names held as their bytes drawn as the game draws them: "Ustaška", not a missing glyph - and in a Chinese game a
		// GBK pair as its character, which the typeface's Chinese fallback draws (interface.md, section 6).
		static string Shown(string text) => CImGuiText.Chinese ? Content.Charsets.CGbkText.Decode(text) : Interface.Text.CWindows1252.ToDisplay(text);
		_frame = frame with { Date = Shown(frame.Date), Caption = Shown(frame.Caption), CaptionDate = Shown(frame.CaptionDate) };
		_legend = new List<(CWikiMapShade, string)>();
		foreach ((CWikiMapShade shade, string label) in legend)
		{
			_legend.Add((shade, Shown(label)));
		}
		_size = size;
		QueueRedraw();
	}

	public override void _Draw()
	{
		if (_frame is null)
		{
			return;
		}
		_bold ??= GD.Load<FontFile>(BoldPath);
		_regular ??= GD.Load<FontFile>(RegularPath);
		float s = _size.Y / 1080f;

		// A letterboxed film's bands, under all the rest: the date and the caption stand in the top one, the legend and the
		// credit in the foot's, where they are tall enough - the world's are some 234 rows of 1080 each.
		if (Bands.Top > 0)
		{
			DrawRect(new Rect2(0, 0, _size.X, MathF.Round((float)Bands.Top * _size.Y)), BandColour);
		}
		if (Bands.Bottom > 0)
		{
			float foot = MathF.Round((float)Bands.Bottom * _size.Y);
			DrawRect(new Rect2(0, _size.Y - foot, _size.X, foot), BandColour);
		}

		// The date, top left.
		int dateSize = (int)Math.Round(58 * s);
		Outlined(_bold, new Vector2(44 * s, 44 * s + dateSize * 0.8f), _frame.Date, dateSize, Colors.White);
		float dateRight = 44 * s + _bold.GetStringSize(_frame.Date, HorizontalAlignment.Left, -1, dateSize).X;

		// The caption, on a band at the top's middle - clear of the date, and of the land the armies stand on - its day over it.
		if (_frame.Caption.Length > 0)
		{
			int captionSize = (int)Math.Round(38 * s), daySize = (int)Math.Round(22 * s);
			Vector2 wide = _bold.GetStringSize(_frame.Caption, HorizontalAlignment.Left, -1, captionSize);
			float padX = 26 * s, padY = 14 * s;
			float bandW = wide.X + 2 * padX, bandH = captionSize * 1.15f + daySize * 1.3f + 2 * padY;
			float x = Math.Max((_size.X - bandW) / 2, dateRight + 48 * s);
			x = Math.Max(0, Math.Min(x, _size.X - 40 * s - bandW));
			var band = new Rect2(x, 34 * s, bandW, bandH);
			DrawRect(band, new Color(0.05f, 0.05f, 0.07f, 0.72f));
			DrawRect(new Rect2(band.Position, new Vector2(4 * s, band.Size.Y)), new Color(0.85f, 0.75f, 0.45f, 0.95f));
			DrawString(_regular, new Vector2(band.Position.X + padX, band.Position.Y + padY + daySize * 0.85f), _frame.CaptionDate,
				HorizontalAlignment.Left, -1, daySize, new Color(0.82f, 0.82f, 0.8f));
			DrawString(_bold, new Vector2(band.Position.X + padX, band.Position.Y + padY + daySize * 1.3f + captionSize * 0.85f), _frame.Caption,
				HorizontalAlignment.Left, -1, captionSize, Colors.White);
		}

		// The legend, bottom left.
		int legendSize = (int)Math.Round(22 * s);
		float swatch = 22 * s, line = 32 * s;
		float y = _size.Y - 44 * s - line * _legend.Count;
		foreach ((CWikiMapShade shade, string label) in _legend)
		{
			(byte r, byte g, byte b) = CWikiMapPainter.Colour(shade);
			var box = new Rect2(44 * s, y, swatch, swatch);
			DrawRect(box.Grow(1.5f * s), Ink);
			DrawRect(box, Color.Color8(r, g, b));
			Outlined(_bold, new Vector2(44 * s + swatch + 12 * s, y + swatch * 0.82f), label, legendSize, Colors.White);
			y += line;
		}

		// The credit, bottom right: small, light and half seen through, on a soft dark edge.
		if (Credit.Length > 0)
		{
			int creditSize = Math.Max(8, (int)Math.Round(CWikiVideoCredit.Size * s));
			float margin = CWikiVideoCredit.Margin * s;
			float wide = _regular.GetStringSize(Credit, HorizontalAlignment.Left, -1, creditSize).X;
			var at = new Vector2(_size.X - margin - wide, _size.Y - margin - _regular.GetDescent(creditSize));
			int edge = Math.Max(2, (int)Math.Round(creditSize * 0.25f));
			DrawStringOutline(_regular, at + new Vector2(0, 1), Credit, HorizontalAlignment.Left, -1, creditSize, edge + 2, new Color(0, 0, 0, 0.22f));
			DrawStringOutline(_regular, at, Credit, HorizontalAlignment.Left, -1, creditSize, edge, new Color(Ink, 0.62f));
			DrawString(_regular, at, Credit, HorizontalAlignment.Left, -1, creditSize, new Color(1, 1, 1, 0.86f));
		}
	}

	private void Outlined(Font font, Vector2 at, string text, int size, Color colour)
	{
		int edge = Math.Max(2, (int)Math.Round(size * 0.14f));
		DrawStringOutline(font, at + new Vector2(1, 2), text, HorizontalAlignment.Left, -1, size, edge + 2, new Color(0, 0, 0, 0.35f));
		DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, edge, Ink);
		DrawString(font, at, text, HorizontalAlignment.Left, -1, size, colour);
	}

	/// <summary>What made the film, written small in the bottom right corner (<see cref="CWikiVideoCredit"/>); empty, nothing.</summary>
	public string Credit { get; set; } = "";
}
