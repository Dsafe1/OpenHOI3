using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Gui;

/// <summary>
/// A typeface file's metrics, as <see cref="COpenTypeReader"/> reads them from a <c>.ttf</c> or <c>.otf</c>: the units of
/// its em, its ascender and descender, each glyph's advance, which glyph stands for each character, and its kerning - what
/// the interface language's check measures text by without an engine (<c>docs/mechanics/uilanguage.md</c>, section 20.2).
/// No shaping: one character is one glyph, and ligatures, marks and the features that swap glyphs are not applied. A
/// variable typeface is read at its default instance.
/// </summary>
public sealed class COpenTypeFace
{
	internal COpenTypeFace(int unitsPerEm, int ascender, int descender, int lineGap, int capHeight, int[] advances,
		Dictionary<int, int> glyphs)
	{
		UnitsPerEm = unitsPerEm;
		Ascender = ascender;
		Descender = descender;
		LineGap = lineGap;
		CapHeight = capHeight;
		_advances = advances;
		_glyphs = glyphs;
	}

	private readonly int[] _advances;
	private readonly Dictionary<int, int> _glyphs;

	/// <summary>
	/// The kerning's lookups in the order they apply, each its tables in their order: under <c>GPOS</c> the <c>kern</c>
	/// feature's pair adjustments; under the old <c>kern</c> table one lookup of every horizontal pair table.
	/// </summary>
	public List<List<IOpenTypePairs>> Lookups { get; } = new();

	/// <summary>How many units make an em: what a size is divided by.</summary>
	public int UnitsPerEm { get; }

	/// <summary>The line's top above the baseline, in units: <c>hhea</c>'s, else <c>OS/2</c>'s, as FreeType takes it.</summary>
	public int Ascender { get; }

	/// <summary>The line's foot, below the baseline and so negative, in units.</summary>
	public int Descender { get; }

	public int LineGap { get; }

	/// <summary>The capital's height in units, from <c>OS/2</c>; nought where the file does not say.</summary>
	public int CapHeight { get; }

	public int GlyphCount => _advances.Length;

	/// <summary>Where the kerning came from.</summary>
	public EOpenTypeKerning Kerning { get; internal set; }

	/// <summary>The number of characters the file maps to a glyph.</summary>
	public int Characters => _glyphs.Count;

	/// <summary>A line's height over the size: the ascender less the descender over the em, as Godot's font height is.</summary>
	public double LineHeight => (Ascender - (double)Descender) / UnitsPerEm;

	/// <summary>The glyph a character is drawn with, or nought - the missing glyph - for one the file has none of.</summary>
	public int Glyph(int character) => _glyphs.GetValueOrDefault(character);

	/// <summary>Whether the file has a glyph for a character.</summary>
	public bool Has(int character) => _glyphs.ContainsKey(character);

	/// <summary>A glyph's advance in units; a glyph past the table takes the last, as <c>hmtx</c> says.</summary>
	public int Advance(int glyph) =>
		_advances.Length == 0 ? 0 : _advances[Math.Clamp(glyph, 0, _advances.Length - 1)];

	/// <summary>A character's advance in units.</summary>
	public int AdvanceOf(int character) => Advance(Glyph(character));

	/// <summary>
	/// How much more the pen moves between two glyphs than the first's advance, in units: under <c>GPOS</c>, the sum over
	/// the <c>kern</c> feature's lookups, in their order, of the first of each lookup's pair adjustments that applies - the
	/// first glyph's advance and the second's; under <c>kern</c>, the pair's value.
	/// </summary>
	public int Pair(int first, int second)
	{
		int sum = 0;
		foreach (List<IOpenTypePairs> lookup in Lookups)
		{
			foreach (IOpenTypePairs table in lookup)
			{
				if (table.Of(first, second) is { } found)
				{
					sum += found;
					break;
				}
			}
		}
		return sum;
	}

	/// <summary>How wide a run of characters is at a size, in the size's units: advances and kerning, nothing shaped.</summary>
	public double Width(string text, double size)
	{
		long units = 0;
		int previous = -1;
		foreach (char character in text)
		{
			int glyph = Glyph(character);
			units += Advance(glyph);
			if (previous >= 0)
			{
				units += Pair(previous, glyph);
			}
			previous = glyph;
		}
		return units * size / UnitsPerEm;
	}
}
