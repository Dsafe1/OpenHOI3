using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace OpenHOI3.Content.Gui;

/// <summary>
/// Reads a typeface file's metrics (<see cref="COpenTypeFace"/>) - a <c>.ttf</c> or an <c>.otf</c>, the first face of a
/// collection - for the interface language's check, which measures text with no engine (<c>docs/mechanics/uilanguage.md</c>,
/// section 20.2). What is read, of the OpenType specification's tables:
/// <list type="bullet">
/// <item><c>head</c>'s units per em; <c>hhea</c>'s ascender, descender and line gap, and <c>OS/2</c>'s where those are
/// nought, as FreeType takes them; <c>OS/2</c>'s capital height from its version 2;</item>
/// <item><c>hmtx</c>'s advances, the last standing for every glyph past the table;</item>
/// <item><c>cmap</c>: format 12 for Unicode's full range (platform 3 encoding 10, or platform 0), else format 4 (platform 3
/// encoding 1, or platform 0);</item>
/// <item>kerning, as a shaper applies it to Latin text: the <c>GPOS</c> table's pair adjustments (lookup type 2, formats 1
/// and 2, inside extensions of type 9) under the <c>kern</c> feature of the script <c>latn</c> - else <c>DFLT</c>, else the
/// first - and its default language, the first glyph's advance and the second's added; where the file has no <c>GPOS</c>
/// table, the old <c>kern</c> table's horizontal pairs of format 0, in its Microsoft and its Apple forms.</item>
/// </list>
/// Not read: placements and device tables, a lookup's flags (marks are not skipped), contextual and chained kerning, the
/// variations of a variable typeface (its default instance is read), WOFF.
/// </summary>
public static class COpenTypeReader
{
	/// <summary>The file at a path, or null with the reason given to <paramref name="problem"/>.</summary>
	public static COpenTypeFace? Load(string path, Action<string>? problem = null)
	{
		try
		{
			return Read(File.ReadAllBytes(path));
		}
		catch (Exception exception) when (exception is FormatException or IOException or UnauthorizedAccessException)
		{
			(problem ?? CDiagnostics.Problem)($"{path}: the typeface could not be read: {exception.Message}");
			return null;
		}
	}

	/// <summary>A typeface from its bytes; a <see cref="FormatException"/> with the reason where they are not one this reads.</summary>
	public static COpenTypeFace Read(byte[] bytes)
	{
		try
		{
			return Parse(bytes);
		}
		catch (Exception exception) when (exception is IndexOutOfRangeException or ArgumentOutOfRangeException or ArgumentException)
		{
			throw new FormatException("a table runs past the end of the file");
		}
	}

	private static COpenTypeFace Parse(byte[] b)
	{
		if (b.Length < 12)
		{
			throw new FormatException("too short to be a typeface");
		}
		int start = 0;
		string mark = Tag(b, 0);
		if (mark == "ttcf")
		{
			start = (int)U32(b, 12);
			mark = Tag(b, start);
		}
		if (mark is "wOFF" or "wOF2")
		{
			throw new FormatException("a WOFF file is not read; give the .ttf or .otf");
		}
		if (mark != "OTTO" && mark != "true" && U32(b, start) != 0x00010000)
		{
			throw new FormatException("not a TrueType or OpenType file");
		}
		var tables = new Dictionary<string, int>(StringComparer.Ordinal);
		int count = U16(b, start + 4);
		for (int i = 0; i < count; i++)
		{
			int record = start + 12 + 16 * i;
			tables[Tag(b, record)] = (int)U32(b, record + 8);
		}
		int Table(string tag) => tables.TryGetValue(tag, out int at) ? at : throw new FormatException($"it has no {tag} table");

		int head = Table("head"), hhea = Table("hhea"), maxp = Table("maxp"), hmtx = Table("hmtx");
		int unitsPerEm = U16(b, head + 18);
		if (unitsPerEm <= 0)
		{
			throw new FormatException("its em has no units");
		}
		int ascender = I16(b, hhea + 4), descender = I16(b, hhea + 6), lineGap = I16(b, hhea + 8);
		int metrics = U16(b, hhea + 34);
		int glyphCount = U16(b, maxp + 4);
		int capHeight = 0;
		if (tables.TryGetValue("OS/2", out int os2))
		{
			int version = U16(b, os2);
			if (ascender == 0 && descender == 0)
			{
				ascender = I16(b, os2 + 68);
				descender = I16(b, os2 + 70);
				lineGap = I16(b, os2 + 72);
				if (ascender == 0 && descender == 0)
				{
					ascender = U16(b, os2 + 74);
					descender = -U16(b, os2 + 76);
				}
			}
			if (version >= 2)
			{
				capHeight = I16(b, os2 + 88);
			}
		}
		var advances = new int[Math.Max(glyphCount, metrics)];
		int last = 0;
		for (int glyph = 0; glyph < advances.Length; glyph++)
		{
			if (glyph < metrics)
			{
				last = U16(b, hmtx + 4 * glyph);
			}
			advances[glyph] = last;
		}
		var face = new COpenTypeFace(unitsPerEm, ascender, descender, lineGap, capHeight, advances, CharacterMap(b, Table("cmap")));
		if (tables.TryGetValue("GPOS", out int gpos))
		{
			Positioning(b, gpos, face);
			face.Kerning = face.Lookups.Count > 0 ? EOpenTypeKerning.Gpos : EOpenTypeKerning.None;
		}
		else if (tables.TryGetValue("kern", out int kern))
		{
			var pairs = Kerning(b, kern);
			if (pairs.Count > 0)
			{
				face.Lookups.Add(new List<IOpenTypePairs>(pairs));
				face.Kerning = EOpenTypeKerning.Kern;
			}
		}
		return face;
	}

	// ---- cmap ----------------------------------------------------------------------------------------------------------

	private static Dictionary<int, int> CharacterMap(byte[] b, int cmap)
	{
		int count = U16(b, cmap + 2);
		var subtables = new List<(int Platform, int Encoding, int Offset)>();
		for (int i = 0; i < count; i++)
		{
			int record = cmap + 4 + 8 * i;
			subtables.Add((U16(b, record), U16(b, record + 2), cmap + (int)U32(b, record + 4)));
		}
		int Rank((int Platform, int Encoding, int Offset) table)
		{
			int format = U16(b, table.Offset);
			bool unicode = table.Platform == 0 || (table.Platform == 3 && table.Encoding is 1 or 10);
			return !unicode ? -1 : format == 12 ? 2 : format == 4 ? 1 : -1;
		}
		var best = subtables.Where(table => Rank(table) >= 0).OrderByDescending(Rank).FirstOrDefault();
		if (best.Offset == 0)
		{
			throw new FormatException("its cmap has no Unicode table of format 4 or 12");
		}
		var map = new Dictionary<int, int>();
		int at = best.Offset;
		if (U16(b, at) == 12)
		{
			long groups = U32(b, at + 12);
			for (long i = 0; i < groups; i++)
			{
				int group = at + 16 + (int)(12 * i);
				long first = U32(b, group), end = U32(b, group + 4), glyph = U32(b, group + 8);
				for (long c = first; c <= end && c <= 0x10FFFF; c++)
				{
					map.TryAdd((int)c, (int)(glyph + c - first));
				}
			}
			return map;
		}
		int segments = U16(b, at + 6) / 2;
		int ends = at + 14, starts = ends + 2 * segments + 2, deltas = starts + 2 * segments, ranges = deltas + 2 * segments;
		for (int i = 0; i < segments; i++)
		{
			int end = U16(b, ends + 2 * i), first = U16(b, starts + 2 * i), delta = I16(b, deltas + 2 * i);
			int rangeAt = ranges + 2 * i, range = U16(b, rangeAt);
			for (int c = first; c <= end && c != 0xFFFF; c++)
			{
				int glyph;
				if (range == 0)
				{
					glyph = (c + delta) & 0xFFFF;
				}
				else
				{
					glyph = U16(b, rangeAt + range + 2 * (c - first));
					glyph = glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
				}
				if (glyph != 0)
				{
					map.TryAdd(c, glyph);
				}
			}
		}
		return map;
	}

	// ---- kern ----------------------------------------------------------------------------------------------------------

	private static List<COpenTypeGlyphPairs> Kerning(byte[] b, int kern)
	{
		var found = new List<COpenTypeGlyphPairs>();
		if (U16(b, kern) == 0)
		{
			int count = U16(b, kern + 2), at = kern + 4;
			for (int i = 0; i < count; i++)
			{
				int length = U16(b, at + 2), coverage = U16(b, at + 4);
				// Format 0, horizontal, not minimum values, not across the stream.
				if (coverage >> 8 == 0 && (coverage & 0x7) == 0x1)
				{
					found.Add(Pairs(b, at + 6));
				}
				at += length;
			}
		}
		else if (U32(b, kern) == 0x00010000)
		{
			long count = U32(b, kern + 4);
			int at = kern + 8;
			for (long i = 0; i < count; i++)
			{
				int length = (int)U32(b, at), coverage = U16(b, at + 4);
				// Format 0, horizontal, not across the stream, no variation.
				if ((coverage & 0xFF) == 0 && (coverage & 0xE000) == 0)
				{
					found.Add(Pairs(b, at + 8));
				}
				at += length;
			}
		}
		return found;
	}

	private static COpenTypeGlyphPairs Pairs(byte[] b, int at)
	{
		var pairs = new COpenTypeGlyphPairs();
		int count = U16(b, at);
		for (int i = 0; i < count; i++)
		{
			int pair = at + 8 + 6 * i;
			pairs.Add(U16(b, pair), U16(b, pair + 2), I16(b, pair + 4));
		}
		return pairs;
	}

	// ---- GPOS ----------------------------------------------------------------------------------------------------------

	private static void Positioning(byte[] b, int gpos, COpenTypeFace face)
	{
		int scripts = gpos + U16(b, gpos + 4), features = gpos + U16(b, gpos + 6), lookups = gpos + U16(b, gpos + 8);
		var lookupIndices = new SortedSet<int>();
		foreach (int feature in LanguageFeatures(b, scripts))
		{
			int record = features + 2 + 6 * feature;
			if (feature >= U16(b, features) || Tag(b, record) != "kern")
			{
				continue;
			}
			int table = features + U16(b, record + 4);
			int count = U16(b, table + 2);
			for (int i = 0; i < count; i++)
			{
				lookupIndices.Add(U16(b, table + 4 + 2 * i));
			}
		}
		int lookupCount = U16(b, lookups);
		foreach (int index in lookupIndices.Where(index => index < lookupCount))
		{
			int lookup = lookups + U16(b, lookups + 2 + 2 * index);
			int type = U16(b, lookup), count = U16(b, lookup + 4);
			var tables = new List<IOpenTypePairs>();
			for (int i = 0; i < count; i++)
			{
				int sub = lookup + U16(b, lookup + 6 + 2 * i);
				int subType = type;
				if (type == 9)
				{
					subType = U16(b, sub + 2);
					sub += (int)U32(b, sub + 4);
				}
				if (subType == 2 && PairAdjustment(b, sub) is { } pairs)
				{
					tables.Add(pairs);
				}
			}
			if (tables.Count > 0)
			{
				face.Lookups.Add(tables);
			}
		}
	}

	/// <summary>The feature indices of the default language of <c>latn</c>, else <c>DFLT</c>, else the first script; its required feature with them.</summary>
	private static List<int> LanguageFeatures(byte[] b, int scripts)
	{
		int count = U16(b, scripts);
		var byTag = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int i = 0; i < count; i++)
		{
			byTag.TryAdd(Tag(b, scripts + 2 + 6 * i), scripts + U16(b, scripts + 2 + 6 * i + 4));
		}
		int script = byTag.TryGetValue("latn", out int latin) ? latin : byTag.TryGetValue("DFLT", out int other) ? other
			: count > 0 ? byTag.Values.First() : 0;
		var indices = new List<int>();
		if (script == 0)
		{
			return indices;
		}
		int language = U16(b, script);
		if (language == 0 && U16(b, script + 2) > 0)
		{
			language = U16(b, script + 4 + 4);
		}
		if (language == 0)
		{
			return indices;
		}
		int langSys = script + language;
		int required = U16(b, langSys + 2);
		if (required != 0xFFFF)
		{
			indices.Add(required);
		}
		int features = U16(b, langSys + 4);
		for (int i = 0; i < features; i++)
		{
			indices.Add(U16(b, langSys + 6 + 2 * i));
		}
		return indices;
	}

	private static IOpenTypePairs? PairAdjustment(byte[] b, int at)
	{
		int format = U16(b, at);
		int[] covered = Coverage(b, at + U16(b, at + 2));
		int first = U16(b, at + 4), second = U16(b, at + 6);
		int size1 = 2 * BitOperations.PopCount((uint)first), size2 = 2 * BitOperations.PopCount((uint)second);
		int Advance(int record) =>
			(first & 0x4) != 0 ? I16(b, record + 2 * BitOperations.PopCount((uint)(first & 0x3))) : 0;
		int SecondAdvance(int record) =>
			(second & 0x4) != 0 ? I16(b, record + size1 + 2 * BitOperations.PopCount((uint)(second & 0x3))) : 0;
		if (format == 1)
		{
			var pairs = new COpenTypeGlyphPairs();
			int sets = U16(b, at + 8);
			for (int i = 0; i < sets && i < covered.Length; i++)
			{
				int set = at + U16(b, at + 10 + 2 * i);
				int count = U16(b, set);
				for (int j = 0; j < count; j++)
				{
					int record = set + 2 + j * (2 + size1 + size2);
					pairs.Add(covered[i], U16(b, record), Advance(record + 2) + SecondAdvance(record + 2));
				}
			}
			return pairs;
		}
		if (format == 2)
		{
			Dictionary<int, int> classes1 = Classes(b, at + U16(b, at + 8)), classes2 = Classes(b, at + U16(b, at + 10));
			int count1 = U16(b, at + 12), count2 = U16(b, at + 14);
			var adjustments = new int[count1 * count2];
			for (int i = 0; i < adjustments.Length; i++)
			{
				int record = at + 16 + i * (size1 + size2);
				adjustments[i] = Advance(record) + SecondAdvance(record);
			}
			return new COpenTypeClassPairs(new HashSet<int>(covered), classes1, classes2, count2, adjustments);
		}
		return null;
	}

	/// <summary>The glyphs a coverage table lists, by their coverage index.</summary>
	private static int[] Coverage(byte[] b, int at)
	{
		int format = U16(b, at), count = U16(b, at + 2);
		if (format == 1)
		{
			return Enumerable.Range(0, count).Select(i => U16(b, at + 4 + 2 * i)).ToArray();
		}
		var glyphs = new List<(int Index, int Glyph)>();
		for (int i = 0; i < count; i++)
		{
			int range = at + 4 + 6 * i;
			int first = U16(b, range), end = U16(b, range + 2), index = U16(b, range + 4);
			for (int glyph = first; glyph <= end; glyph++)
			{
				glyphs.Add((index + glyph - first, glyph));
			}
		}
		return glyphs.OrderBy(entry => entry.Index).Select(entry => entry.Glyph).ToArray();
	}

	private static Dictionary<int, int> Classes(byte[] b, int at)
	{
		var classes = new Dictionary<int, int>();
		int format = U16(b, at);
		if (format == 1)
		{
			int first = U16(b, at + 2), count = U16(b, at + 4);
			for (int i = 0; i < count; i++)
			{
				classes[first + i] = U16(b, at + 6 + 2 * i);
			}
		}
		else if (format == 2)
		{
			int count = U16(b, at + 2);
			for (int i = 0; i < count; i++)
			{
				int range = at + 4 + 6 * i;
				int first = U16(b, range), end = U16(b, range + 2), value = U16(b, range + 4);
				for (int glyph = first; glyph <= end; glyph++)
				{
					classes[glyph] = value;
				}
			}
		}
		return classes;
	}

	// ---- bytes ---------------------------------------------------------------------------------------------------------

	private static int U16(byte[] b, int at) => (b[at] << 8) | b[at + 1];

	private static int I16(byte[] b, int at) => (short)U16(b, at);

	private static long U32(byte[] b, int at) => ((long)b[at] << 24) | ((long)b[at + 1] << 16) | ((long)b[at + 2] << 8) | b[at + 3];

	private static string Tag(byte[] b, int at) => new(new[] { (char)b[at], (char)b[at + 1], (char)b[at + 2], (char)b[at + 3] });
}
