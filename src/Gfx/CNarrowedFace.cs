using System.Collections.Generic;
using Godot;

namespace OpenHOI3.Gfx;

/// <summary>
/// A typeface drawn narrower than itself, for a stand-in whose letters are wider than the original's: its outlines are
/// narrowed before they are made into pixels, and each letter is set where the narrowed line puts it. Narrowing the
/// drawn letters instead, by a transform of the canvas, squeezed glyphs already made into pixels - soft across - and set
/// each where its unnarrowed place had been rounded to (<c>docs/mechanics/interface.md</c>, section 6).
///
/// The letters are placed by the typeface's own shaping - its advances and kerning, as <see cref="CGuiFont.Width"/>
/// measures them - times the narrowing, so a line is exactly as wide as before.
/// </summary>
public sealed class CNarrowedFace
{
	/// <summary>How many lines a face keeps placed before it forgets them all.</summary>
	private const int MostKept = 2048;

	private readonly Font _face;
	private readonly int _size;
	private readonly float _narrowing;
	/// <summary>The narrowed typeface, kept so that its glyphs, drawn by its RID, stay made.</summary>
	private readonly FontVariation _variation;
	private readonly Rid _narrowed;
	private readonly Rid _shaped;
	/// <summary>The typefaces the face falls back on, narrowed as it is, by their RID; kept as <see cref="_variation"/> is.</summary>
	private readonly Dictionary<Rid, FontVariation> _fallbacks = new();
	private readonly Dictionary<string, Placed[]> _lines = new();

	public CNarrowedFace(Font face, int size, float narrowing)
	{
		_face = face;
		_size = size;
		_narrowing = narrowing;
		_variation = Narrowed(face, narrowing);
		_narrowed = _variation.GetRids()[0];
		_shaped = face.GetRids()[0];
	}

	/// <summary>
	/// The typeface with its outlines narrowed to the share of their width given: a letter drawn from it is that much
	/// narrower and made into pixels so, where it moves the pen as far as the face itself does. A face that is itself a
	/// variation - a weight of one file of every weight - keeps its weight.
	/// </summary>
	public static FontVariation Narrowed(Font face, float narrowing)
	{
		FontVariation variation = face is FontVariation weighted ? (FontVariation)weighted.Duplicate()
			: new FontVariation { BaseFont = face };
		variation.VariationTransform = new Transform2D(new Vector2(narrowing, 0f), new Vector2(0f, 1f), Vector2.Zero);
		return variation;
	}

	/// <summary>Draws a line, as Windows-1252 shows it, with its letters standing on the point given of the item.</summary>
	public void Draw(CanvasItem item, Vector2 baseline, string shown, Color colour)
	{
		if (!_lines.TryGetValue(shown, out Placed[]? placed))
		{
			if (_lines.Count >= MostKept)
			{
				_lines.Clear();
			}
			placed = Place(shown);
			_lines[shown] = placed;
		}
		TextServer server = TextServerManager.GetPrimaryInterface();
		Rid canvas = item.GetCanvasItem();
		foreach (Placed glyph in placed)
		{
			server.FontDrawGlyph(glyph.Font, canvas, _size, baseline + glyph.At, glyph.Index, colour);
		}
	}

	/// <summary>A fallback of the face narrowed as the face is; itself where the face has none of that RID.</summary>
	private Rid NarrowedFallback(Rid font)
	{
		if (_fallbacks.TryGetValue(font, out FontVariation? known))
		{
			return known.GetRids()[0];
		}
		// A weight of a file has the file's fallbacks and none of its own.
		Font holder = _face is FontVariation { BaseFont: { } file } && _face.Fallbacks.Count == 0 ? file : _face;
		foreach (Font fallback in holder.Fallbacks)
		{
			if (fallback.GetRids()[0] == font)
			{
				FontVariation narrowed = Narrowed(fallback, _narrowing);
				_fallbacks[font] = narrowed;
				return narrowed.GetRids()[0];
			}
		}
		return font;
	}

	/// <summary>Shapes a line in the face itself and narrows where each glyph stands.</summary>
	private Placed[] Place(string shown)
	{
		TextServer server = TextServerManager.GetPrimaryInterface();
		Rid line = server.CreateShapedText();
		server.ShapedTextAddString(line, shown, _face.GetRids(), _size);
		Godot.Collections.Array<Godot.Collections.Dictionary> glyphs = server.ShapedTextGetGlyphs(line);
		var placed = new List<Placed>(glyphs.Count);
		float pen = 0f;
		foreach (Godot.Collections.Dictionary glyph in glyphs)
		{
			int repeat = glyph["repeat"].AsInt32();
			float advance = glyph["advance"].AsSingle();
			Vector2 offset = glyph["offset"].AsVector2();
			long index = glyph["index"].AsInt64();
			Rid font = glyph["font_rid"].AsRid();
			// A glyph a fallback of the face gave - a Chinese character - is narrowed as the face's own are: the line sets it
			// as close to the next, and at its full width it would run into it.
			Rid drawn = font == _shaped ? _narrowed : NarrowedFallback(font);
			for (int time = 0; time < repeat; time++)
			{
				if (font.IsValid && index != 0)
				{
					placed.Add(new Placed(drawn, index, new Vector2((pen + offset.X) * _narrowing, offset.Y)));
				}
				pen += advance;
			}
		}
		server.FreeRid(line);
		return placed.ToArray();
	}

	/// <summary>A glyph to draw: from which font, which glyph of it, and where from the start of the line.</summary>
	private readonly record struct Placed(Rid Font, long Index, Vector2 At);
}
