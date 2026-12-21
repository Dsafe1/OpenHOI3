using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A typeface file written byte by byte for the reader's tests (<c>COpenTypeReader</c>), from the OpenType specification
/// and nothing else: four glyphs - nothing, A, V, o - an em of 1000, three advances in <c>hmtx</c> for four glyphs, a
/// <c>cmap</c> of format 4 with one character found by its delta and one by its range offset, and either the old
/// <c>kern</c> table alone or a <c>GPOS</c> beside it: a pair by glyphs (format 1) and, inside an extension, a pair by
/// classes (format 2).
/// </summary>
internal static class COpenTypeFixture
{
	public const int Notdef = 0, A = 1, V = 2, O = 3;

	/// <summary>The file, with the <c>kern</c> table's A-V of -80 and, where <paramref name="gpos"/>, a GPOS whose A-V is -50 and V-o -30.</summary>
	public static byte[] Font(bool gpos)
	{
		var tables = new SortedDictionary<string, byte[]>(System.StringComparer.Ordinal)
		{
			["head"] = Head(),
			["hhea"] = Hhea(),
			["maxp"] = Bytes(w => { w.U32(0x00005000); w.U16(4); }),
			["hmtx"] = Bytes(w => { w.U16(500); w.U16(0); w.U16(600); w.U16(0); w.U16(700); w.U16(0); }),
			["cmap"] = Cmap(),
			["kern"] = Kern(),
		};
		if (gpos)
		{
			tables["GPOS"] = Gpos();
		}
		var file = new Writer();
		file.U32(0x00010000);
		file.U16(tables.Count);
		file.U16(0);
		file.U16(0);
		file.U16(0);
		int offset = 12 + 16 * tables.Count;
		var body = new Writer();
		foreach ((string tag, byte[] data) in tables)
		{
			file.Tag(tag);
			file.U32(0);
			file.U32((uint)(offset + body.Count));
			file.U32((uint)data.Length);
			body.Raw(data);
			while (body.Count % 4 != 0)
			{
				body.U8(0);
			}
		}
		file.Raw(body.ToArray());
		return file.ToArray();
	}

	private static byte[] Head() => Bytes(w =>
	{
		w.U32(0x00010000);
		w.U32(0);
		w.U32(0);
		w.U32(0x5F0F3CF5);
		w.U16(0);
		w.U16(1000);                // unitsPerEm, at 18
		w.Zeros(54 - 20);
	});

	private static byte[] Hhea() => Bytes(w =>
	{
		w.U32(0x00010000);
		w.I16(800);                 // ascender
		w.I16(-200);                // descender
		w.I16(90);                  // lineGap
		w.Zeros(34 - 10);
		w.U16(3);                   // numberOfHMetrics: the fourth glyph takes the third's advance
	});

	/// <summary>Format 4: A and V by their deltas, o by a range offset into the glyph array, and the closing segment.</summary>
	private static byte[] Cmap() => Bytes(w =>
	{
		w.U16(0);
		w.U16(1);
		w.U16(3);
		w.U16(1);
		w.U32(12);
		var segments = new (int Start, int End, int Delta, bool ByArray)[]
		{
			('A', 'A', A - 'A', false), ('V', 'V', V - 'V', false), ('o', 'o', 0, true), (0xFFFF, 0xFFFF, 1, false),
		};
		int count = segments.Length;
		w.U16(4);
		w.U16(16 + 8 * count + 2);
		w.U16(0);
		w.U16(2 * count);
		w.U16(0);
		w.U16(0);
		w.U16(0);
		foreach (var segment in segments)
		{
			w.U16(segment.End);
		}
		w.U16(0);
		foreach (var segment in segments)
		{
			w.U16(segment.Start);
		}
		foreach (var segment in segments)
		{
			w.I16((short)segment.Delta);
		}
		for (int i = 0; i < count; i++)
		{
			// From this word to the glyph array, which follows the last range offset.
			w.U16(segments[i].ByArray ? 2 * (count - i) : 0);
		}
		w.U16(O);
	});

	private static byte[] Kern() => Bytes(w =>
	{
		w.U16(0);
		w.U16(1);
		w.U16(0);
		w.U16(6 + 8 + 6);
		w.U16(0x0001);              // format 0, horizontal
		w.U16(1);
		w.U16(0);
		w.U16(0);
		w.U16(0);
		w.U16(A);
		w.U16(V);
		w.I16(-80);
	});

	/// <summary>
	/// A script list whose <c>latn</c> asks the feature <c>kern</c>, which names two lookups: by glyphs, A-V -50 in the
	/// first glyph's advance; inside an extension, by classes, V against o's class -30, split as -20 on the first glyph
	/// and -10 on the second.
	/// </summary>
	private static byte[] Gpos()
	{
		var w = new Writer();
		w.U32(0x00010000);
		w.U16(10);                  // script list
		w.U16(30);                  // feature list
		w.U16(46);                  // lookup list
		// Script list at 10: one record, latn, its table at 8 from the list.
		w.U16(1);
		w.Tag("latn");
		w.U16(8);
		// Script table at 18: its default language at 4 from it, no others.
		w.U16(4);
		w.U16(0);
		// Language at 22: no order, no required feature, one feature: 0.
		w.U16(0);
		w.U16(0xFFFF);
		w.U16(1);
		w.U16(0);
		// Feature list at 30: one record, kern, its table at 8 from the list.
		w.U16(1);
		w.Tag("kern");
		w.U16(8);
		// Feature at 38: two lookups.
		w.U16(0);
		w.U16(2);
		w.U16(0);
		w.U16(1);
		// Lookup list at 46.
		byte[] byGlyphs = PairByGlyphs();
		byte[] byClasses = PairByClasses();
		w.U16(2);
		w.U16(6);                   // the first lookup at 6 from the list
		w.U16((ushort)(6 + 8 + byGlyphs.Length));
		// Lookup 0: type 2, one subtable at 8 from it.
		w.U16(2);
		w.U16(0);
		w.U16(1);
		w.U16(8);
		w.Raw(byGlyphs);
		// Lookup 1: type 9, one extension at 8 from it, which points 8 on to a pair of type 2.
		w.U16(9);
		w.U16(0);
		w.U16(1);
		w.U16(8);
		w.U16(1);
		w.U16(2);
		w.U32(8);
		w.Raw(byClasses);
		return w.ToArray();
	}

	private static byte[] PairByGlyphs() => Bytes(w =>
	{
		w.U16(1);
		w.U16(12);                  // coverage
		w.U16(0x0004);              // the first glyph's advance
		w.U16(0);
		w.U16(1);
		w.U16(18);                  // the pair set
		// Coverage at 12: format 1, A.
		w.U16(1);
		w.U16(1);
		w.U16(A);
		// Pair set at 18: one pair, V, -50.
		w.U16(1);
		w.U16(V);
		w.I16(-50);
	});

	private static byte[] PairByClasses() => Bytes(w =>
	{
		w.U16(2);
		w.U16(32);                  // coverage, after the 16 bytes of the head and the 16 of the matrix
		w.U16(0x0004);
		w.U16(0x0004);              // the second glyph's advance too
		w.U16(38);                  // first classes
		w.U16(46);                  // second classes
		w.U16(2);
		w.U16(2);
		// Two by two, each a pair of values: only class 1 against class 1 moves.
		w.Zeros(4 * 3);
		w.I16(-20);
		w.I16(-10);
		// Coverage at 32: format 1, V.
		w.U16(1);
		w.U16(1);
		w.U16(V);
		// First classes at 38, format 1: from V, one glyph, class 1.
		w.U16(1);
		w.U16(V);
		w.U16(1);
		w.U16(1);
		// Second classes at 46, format 2: one range o..o, class 1.
		w.U16(2);
		w.U16(1);
		w.U16(O);
		w.U16(O);
		w.U16(1);
	});

	private static byte[] Bytes(System.Action<Writer> write)
	{
		var w = new Writer();
		write(w);
		return w.ToArray();
	}

	private sealed class Writer
	{
		private readonly List<byte> _bytes = new();

		public int Count => _bytes.Count;

		public void U8(byte value) => _bytes.Add(value);

		public void U16(int value)
		{
			_bytes.Add((byte)(value >> 8));
			_bytes.Add((byte)value);
		}

		public void I16(short value) => U16((ushort)value);

		public void U32(uint value)
		{
			U16((int)(value >> 16));
			U16((int)(value & 0xFFFF));
		}

		public void Tag(string tag) => _bytes.AddRange(tag.Select(c => (byte)c));

		public void Zeros(int count) => _bytes.AddRange(new byte[count]);

		public void Raw(byte[] bytes) => _bytes.AddRange(bytes);

		public byte[] ToArray() => _bytes.ToArray();
	}
}
