using System;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;

namespace OpenHOI3.Gfx;

/// <summary>
/// One <c>bitmapfont</c> entry from a <c>.gfx</c> file, ready to draw with. The logical
/// name is what the GUI asks for; the font name selects a descriptor in
/// <c>gfx/fonts</c>, and the colour tints it - several logical fonts differ only by
/// colour.
///
/// A small font's glyph texture is not what is drawn. The typeface the descriptor names
/// is, as outlines, at the size that makes text as wide as the original's glyphs made
/// it - so it fits the boxes the interface files give it and stays sharp on any screen.
/// A large font is drawn from its own glyphs, made into distance fields
/// (<c>docs/mechanics/interface.md</c>, section 6).
/// </summary>
public sealed class CGuiFont
{
	public string Name { get; init; } = "";
	public string FontName { get; init; } = "";

	/// <summary>
	/// Where a <c>bitmapfont</c> entry names its <c>fontname</c> - the <c>.gfx</c> file and the line - for a report of a
	/// fault in it (<c>docs/mechanics/logs.md</c>, section 4); empty and nought for a font not declared so.
	/// </summary>
	public string File { get; init; } = "";
	public int Line { get; init; }

	/// <summary>
	/// The entry's <c>effect</c>: on unless it says <c>effect = no</c>, as the original's default. An edit box in a font
	/// with it on refuses seven characters (<c>docs/mechanics/interface.md</c>, section 8).
	/// </summary>
	public bool Effect { get; init; } = true;

	/// <summary>
	/// Whether it is made from a <c>font = { }</c> entry - an installed typeface the original draws with Direct3D's text
	/// drawing at the entry's <c>height</c> - and not from a <c>bitmapfont</c>. Such a font's glyphs are not moved the unit
	/// right and up a bitmap font's are, that being the bitmap font's own half pixel (<c>interface.md</c>, section 6).
	/// </summary>
	public bool TrueType { get; init; }
	/// <summary>
	/// The colour to draw it in: the one its declaration gives, times the colour the
	/// original's glyphs were painted in. Some of those are white and take their colour
	/// from the declaration, and some carry it themselves.
	/// </summary>
	public Color Color { get; set; } = Colors.White;

	/// <summary>Its entry's <c>color_override</c>: what an escape letter stands for in this font before the shared table.</summary>
	public CFontColourTable? OwnColours { get; init; }

	/// <summary>The table every font's <c>colorcodes</c> fills, set as the font is handed out.</summary>
	public CFontColourTable? SharedColours { get; set; }

	/// <summary>
	/// The colour of a run of text after the escape letter given: <paramref name="plain"/> before any escape and after
	/// <c>§!</c>, the letter's where this font or the shared table has it, and <paramref name="current"/> - the colour in
	/// force - where neither does (<see cref="CTextColours"/>).
	/// </summary>
	public Color RunColour(char letter, Color current, Color plain)
	{
		if (CTextColours.IsPlain(letter))
		{
			return plain;
		}
		return CTextColours.TryGet(letter, OwnColours, SharedColours, out CColor colour) ? colour.ToGodot() : current;
	}

	/// <summary>Whether an escape letter changes the colour in this font: <c>§!</c>, or a letter one of its tables has.</summary>
	public bool ChangesColour(char letter)
	{
		return CTextColours.IsPlain(letter) || CTextColours.TryGet(letter, OwnColours, SharedColours, out _);
	}

	/// <summary>The typeface. Null until the font is first asked for, and after that only when it could not be made.</summary>
	public Font? Font { get; set; }

	/// <summary>The size to draw it at, in units of the reference canvas.</summary>
	public int Size { get; set; }

	/// <summary>From the top of a line down to the line its letters stand on, in the same units.</summary>
	public float Ascent { get; set; }

	/// <summary>From the top of one line to the top of the next.</summary>
	public float LineHeight { get; set; }

	/// <summary>
	/// How much of its own width the typeface is drawn at. One for the typeface the
	/// original used; less for a stand-in whose letters are wider, so that text still
	/// fits where the interface files put it.
	/// </summary>
	public float Narrowing { get; set; } = 1f;

	/// <summary>
	/// The advance every character of the original's font shared, or nought: such a font is drawn a character to a cell
	/// of that width, each letter in the middle of its own, so that the date widget's figures stand in the boxes of the
	/// picture behind them (<c>docs/mechanics/interface.md</c>, section 6).
	/// </summary>
	public int FixedAdvance { get; set; }

	/// <summary>
	/// How wide the original's glyph of each character was, for a font of fixed width: a letter of the typeface wider
	/// than that is narrowed to it, so that an M keeps to its cell as the original's does (<c>interface.md</c>, section 6).
	/// </summary>
	public Func<char, int>? GlyphWidth { get; set; }

	/// <summary>
	/// How far the original's font moves the pen for a character, or nought where it has none: set for a Chinese font,
	/// whose text is then measured and placed a character at a time by it - a Chinese character a whole one, a figure
	/// or a Latin letter as narrow as the font's own - so that a line a translator broke by hand is as wide as it was
	/// made to be (<c>docs/mechanics/interface.md</c>, section 6). A letter of the typeface wider than its place is
	/// narrowed to it, a narrower one stands in its middle.
	/// </summary>
	public Func<char, int>? WrittenAdvance { get; set; }

	/// <summary>The typeface's own width of each character it was asked for, where <see cref="WrittenAdvance"/> places them.</summary>
	private readonly System.Collections.Generic.Dictionary<char, float> _own = new();

	private float OwnWidth(char shown)
	{
		if (!_own.TryGetValue(shown, out float width))
		{
			width = Font!.GetStringSize(shown.ToString(), HorizontalAlignment.Left, -1f, Size).X;
			_own[shown] = width;
		}
		return width;
	}

	/// <summary>A character's place across in a font placed by <see cref="WrittenAdvance"/>: the original's, else the typeface's own.</summary>
	private float PlaceOf(char held, char shown)
	{
		int written = WrittenAdvance!(held);
		return written > 0 ? written : OwnWidth(shown);
	}

	/// <summary>Whether a character is drawn with its neighbours in one go: a wide one whose place is the typeface's own em.</summary>
	private bool InRun(char held)
	{
		if (!Interface.Text.CWideText.IsWide(held))
		{
			return false;
		}
		int written = WrittenAdvance!(held);
		return (written == 0 || written == Size) && Mathf.Abs(OwnWidth(held) - Size) < 0.01f;
	}

	/// <summary>
	/// How a text held a character a byte is read to be drawn, or none: set on every font of a Chinese game, where two
	/// bytes that are a GBK pair are the one Chinese character (<c>CGuiFonts.ShownOnce</c>;
	/// <c>docs/mechanics/interface.md</c>, section 6). The game holds its texts as bytes, as the original does; a font is
	/// where they are read as characters, so that whatever reaches one - whichever screen wrote it - is measured and
	/// drawn as the characters it stands for. A text a widget already made its characters is left as it is.
	/// </summary>
	public Func<string, string>? Reads { get; set; }

	/// <summary>
	/// A text as this font's game draws it, for what lays a text out before it reaches the font - a text box, a caption,
	/// a tooltip: read whole and once, so that an escape is looked for among characters and a line broken between them
	/// (<c>CGuiFonts.Shown</c>). The text itself in any game but a Chinese one.
	/// </summary>
	public string Shown(string text) => Reads is null ? text : Content.Charsets.CGbkText.Decode(text);

	/// <summary>How wide a text comes out, in units of the reference canvas.</summary>
	public float Width(string text)
	{
		if (Reads is { } reads)
		{
			text = reads(text);
		}
		if (FixedAdvance > 0)
		{
			return text.Length * FixedAdvance;
		}
		if (WrittenAdvance is not null && Font is not null)
		{
			string display = Interface.Text.CWindows1252.ToDisplay(text);
			float width = 0f;
			for (int index = 0; index < text.Length; index++)
			{
				width += PlaceOf(text[index], display[index]);
			}
			return width;
		}
		return Font is null ? 0f
			: Font.GetStringSize(Interface.Text.CWindows1252.ToDisplay(text), HorizontalAlignment.Left, -1f, Size).X * Narrowing;
	}

	/// <summary>
	/// Draws a text on a canvas item with its letters standing on the point given -
	/// and then one unit right and one up of it, as the original draws every glyph of a bitmap font.
	///
	/// The point is moved to the nearest corner of the screen's pixels first, so that a line's letters are made into
	/// pixels where they are shown and not between two - which, on a canvas not shown at its own size, blurred every
	/// line by up to half a pixel each way (<c>docs/mechanics/interface.md</c>, section 6).
	/// </summary>
	public void Draw(CanvasItem item, Vector2 baseline, string text, Color colour)
	{
		if (Font is null)
		{
			return;
		}
		if (Reads is { } reads)
		{
			text = reads(text);
		}
		if (!TrueType)
		{
			baseline += new Vector2(CGuiLayout.GlyphShiftX, CGuiLayout.GlyphShiftY);
		}
		// The text is held as its Windows-1252 bytes; its curly quotes and dashes are drawn as themselves.
		string shown = Interface.Text.CWindows1252.ToDisplay(text);
		// The item's own transform, its canvas layer's and the canvas' stretch to the window - each once.
		Transform2D toScreen = item.GetViewport().GetFinalTransform() * item.GetGlobalTransformWithCanvas();
		if (FixedAdvance > 0)
		{
			for (int index = 0; index < text.Length; index++)
			{
				string letter = shown[index].ToString();
				float raw = Font.GetStringSize(letter, HorizontalAlignment.Left, -1f, Size).X;
				float narrowing = Narrowing;
				int glyph = GlyphWidth?.Invoke(text[index]) ?? 0;
				if (glyph > 0 && raw * narrowing > glyph)
				{
					narrowing = glyph / raw;
				}
				float width = raw * narrowing;
				float x = baseline.X + index * FixedAdvance + Mathf.Round((FixedAdvance - width) / 2f);
				Font face = narrowing < 1f ? NarrowedLetters(narrowing) : Font;
				item.DrawString(face, OnPixel(toScreen, new Vector2(x, baseline.Y)), letter, HorizontalAlignment.Left, -1f,
					Size, colour);
			}
			return;
		}
		if (WrittenAdvance is not null)
		{
			// A Chinese font: each character where the original's font puts it. Chinese characters that follow one
			// another, each a whole em in the font and in the typeface, are drawn in one go.
			float x = baseline.X;
			int index = 0;
			while (index < text.Length)
			{
				if (InRun(text[index]))
				{
					int end = index + 1;
					while (end < text.Length && InRun(text[end]))
					{
						end++;
					}
					item.DrawString(Font, OnPixel(toScreen, new Vector2(x, baseline.Y)), shown[index..end], HorizontalAlignment.Left,
						-1f, Size, colour);
					x += (end - index) * Size;
					index = end;
					continue;
				}
				float place = PlaceOf(text[index], shown[index]);
				if (shown[index] != ' ')
				{
					float own = OwnWidth(shown[index]);
					// Narrowed by steps of a fiftieth, so that a font's letters ask for few faces between them.
					float narrowing = own > place && place > 0f ? Mathf.Max(Mathf.Floor(place / own * 50f) / 50f, 0.5f) : 1f;
					Font face = narrowing < 1f ? NarrowedLetters(narrowing) : Font;
					float across = x + Mathf.Round((place - own * narrowing) / 2f);
					item.DrawString(face, OnPixel(toScreen, new Vector2(across, baseline.Y)), shown[index].ToString(),
						HorizontalAlignment.Left, -1f, Size, colour);
				}
				x += place;
				index++;
			}
			return;
		}
		baseline = OnPixel(toScreen, baseline);
		if (Narrowing < 1f)
		{
			_narrowed ??= new CNarrowedFace(Font, Size, Narrowing);
			_narrowed.Draw(item, baseline, shown, colour);
			return;
		}
		item.DrawString(Font, baseline, shown, HorizontalAlignment.Left, -1f, Size, colour);
	}

	/// <summary>The typeface narrowed as outlines, made the first time a narrowed line is drawn.</summary>
	private CNarrowedFace? _narrowed;

	/// <summary>A font of fixed width's typeface narrowed as outlines, by each narrowing a letter of it has asked for.</summary>
	private readonly System.Collections.Generic.Dictionary<float, Font> _narrowedLetters = new();

	private Font NarrowedLetters(float narrowing)
	{
		if (!_narrowedLetters.TryGetValue(narrowing, out Font? face))
		{
			face = CNarrowedFace.Narrowed(Font!, narrowing);
			_narrowedLetters[narrowing] = face;
		}
		return face;
	}

	/// <summary>
	/// The point of an item nearest to the one given that falls on a corner of the screen's pixels; the point itself where
	/// the item or one above it is scaled to nothing, which has no inverse.
	/// </summary>
	private static Vector2 OnPixel(Transform2D toScreen, Vector2 point)
	{
		if (Mathf.IsZeroApprox(toScreen.Determinant()))
		{
			return point;
		}
		Vector2 screen = toScreen * point;
		return toScreen.AffineInverse() * new Vector2(Mathf.Round(screen.X), Mathf.Round(screen.Y));
	}
}
