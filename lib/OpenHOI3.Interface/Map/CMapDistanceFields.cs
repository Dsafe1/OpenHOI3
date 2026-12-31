using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): how far each pixel of the map is
/// from the nearest border between two colours of the map, between two provinces and between land and sea, so that a
/// land or water effect can draw those borders as smooth lines of any width and tint along them, where the original
/// draws them from its border pictures pixel by pixel. Four bytes a pixel, the map's own rows and columns:
/// <list type="bullet">
/// <item>red: the distance to a border between two land colours - two countries in the political mode - as
/// <see cref="Reach"/> times the byte over 255, squared (fine near the border, coarse far from it);</item>
/// <item>green: the distance to a border between two land provinces, in 32nds of a pixel, up to about 8;</item>
/// <item>blue: the distance to the coast, more than nought on land and less at sea (<see cref="CoastSmoothing"/> may
/// smooth it, so that the coast's steps run as curves): 127.5 and a half of 127.5 times the square root of the distance's share of
/// <see cref="Reach"/>, signed (<see cref="EncodeSigned"/>);</item>
/// <item>alpha: a class of the pixel's colour in its upper four bits and of its province in its lower four, each 1 to 15
/// and differing from every neighbour's where that can be, nought at sea - so that an effect can tell on which side of
/// a border each of four pixels lies, and draw the border between them smoothly.</item>
/// </list>
/// A distance is from the pixel's middle to the nearest pixel on a border, plus half a pixel: a pixel beside a border
/// is half a pixel from it. Nothing here is the game's: it is made from the map and the colours being drawn.
/// <para>**Nothing as large as the map is held or made for it** (<c>docs/performance.md</c>, section 49). Each channel is held in
/// squares (<see cref="CMapTiles"/>), the alpha as a class a province; where provinces change colour only the squares within
/// reach of them are worked out again, a strip at a time in a buffer of a megabyte or two; and the four bytes a pixel a
/// texture wants are written where they are wanted (<see cref="Write"/>).</para>
/// </summary>
public sealed class CMapDistanceFields
{
	/// <summary>How far, in map pixels, the red and blue channels reach.</summary>
	public const float Reach = 48f;

	/// <summary>The green channel's steps in a pixel.</summary>
	public const float ProvinceSteps = 32f;

	private const int Classes = 15;

	/// <summary>
	/// How far about a square the marks count that its distances are worked out from: as far as red and blue reach, and as much
	/// again as smoothing the coast looks about.
	/// </summary>
	private const int About = 56;

	/// <summary>How many rows of squares a strip has, where many are worked out: the buffers stay under the large blocks' size.</summary>
	private const int StripRows = 3;

	private readonly int _width;
	private readonly int _height;
	private readonly ReadOnlyMemory<ushort> _raster;
	private readonly bool[] _land;

	/// <summary>Each province's class, and its colour's now, as they stand in the alpha.</summary>
	private readonly byte[] _provinceClass;
	private readonly byte[] _colourClass;

	/// <summary>Every two land provinces that touch, the lesser first, in the upper half.</summary>
	private readonly long[] _touching;

	/// <summary>Each province's first pixel, row by row, and the rectangle its pixels lie in; none for one the map has not.</summary>
	private readonly int[] _first;
	private readonly (int Left, int Top, int Right, int Bottom)[] _box;

	private readonly CMapTiles _toProvince;
	private readonly CMapTiles _toCoast;
	private CMapTiles _toColour;

	/// <summary>Each province's colour the red now stands for, nought for one that draws no border; null before the first.</summary>
	private uint[]? _colours;

	public int Width => _width;
	public int Height => _height;

	/// <param name="raster">The map's province of each pixel, row by row. Held, not copied: it must not change.</param>
	/// <param name="isLand">Whether a province is land; nought and any id past the provinces is neither.</param>
	public CMapDistanceFields(int width, int height, ReadOnlyMemory<ushort> raster, int provinceCount, Func<int, bool> isLand)
	{
		if (raster.Length != width * height)
		{
			throw new ArgumentException("The raster is not the map's size.", nameof(raster));
		}
		_width = width;
		_height = height;
		_raster = raster;
		_land = new bool[Math.Max(provinceCount, 1)];
		for (int id = 1; id < _land.Length; id++)
		{
			_land[id] = isLand(id);
		}
		_first = new int[_land.Length];
		_box = new (int, int, int, int)[_land.Length];
		_touching = Survey();
		_provinceClass = Coloured(_land.Length, _touching);
		for (int id = 0; id < _land.Length; id++)
		{
			_provinceClass[id] = _land[id] && _first[id] >= 0 ? _provinceClass[id] : (byte)0;
		}
		_colourClass = new byte[_land.Length];
		_toColour = new CMapTiles(width, height, 0);
		_toProvince = new CMapTiles(width, height, 255);
		_toCoast = new CMapTiles(width, height, 0);
		var kinds = new int[_land.Length];
		for (int id = 0; id < kinds.Length; id++)
		{
			kinds[id] = _land[id] ? id : -1;
		}
		Work(_toProvince, _toProvince.All(), kinds, coast: false, d => (byte)Math.Min(255, (int)MathF.Round(d * ProvinceSteps)));
		MakeCoast();
	}

	private bool Land(int id) => id < _land.Length && _land[id];

	/// <summary>Each province's first pixel and rectangle noted, and every two that touch answered.</summary>
	private long[] Survey()
	{
		Array.Fill(_first, -1);
		var touching = new HashSet<long>();
		ReadOnlySpan<ushort> raster = _raster.Span;
		for (int y = 0; y < _height; y++)
		{
			for (int x = 0; x < _width; x++)
			{
				int at = y * _width + x;
				int id = raster[at];
				if (!Land(id))
				{
					continue;
				}
				if (_first[id] < 0)
				{
					_first[id] = at;
					_box[id] = (x, y, x, y);
				}
				else
				{
					(int left, int top, int right, _) = _box[id];
					_box[id] = (Math.Min(left, x), top, Math.Max(right, x), y);
				}
				if (x + 1 < _width && raster[at + 1] is var beside && beside != id && Land(beside))
				{
					touching.Add(Pair(id, beside));
				}
				if (y + 1 < _height && raster[at + _width] is var under && under != id && Land(under))
				{
					touching.Add(Pair(id, under));
				}
			}
		}
		return touching.ToArray();
	}

	private static long Pair(int a, int b) => a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a;

	/// <summary>
	/// The colour fields made again for each province's colour (0 for none: a province with none draws no border), the
	/// colour's own bits compared, nothing else: only the squares within reach of a province whose colour is another. Not to be
	/// run beside itself, nor beside <see cref="Write"/>.
	/// </summary>
	public void SetColours(IReadOnlyList<uint> colourOf)
	{
		var colours = new uint[_land.Length];
		for (int id = 1; id < colours.Length; id++)
		{
			colours[id] = _land[id] && id < colourOf.Count ? colourOf[id] : 0;
		}
		// The colours' classes: every colour a number, in the order the map comes to them, every two that meet a pair, greedily
		// told apart.
		var number = new Dictionary<uint, int>();
		foreach (int id in Enumerable.Range(0, colours.Length).Where(id => colours[id] != 0 && _first[id] >= 0).OrderBy(id => _first[id]))
		{
			number.TryAdd(colours[id], number.Count);
		}
		var kinds = new int[colours.Length];
		for (int id = 0; id < kinds.Length; id++)
		{
			kinds[id] = colours[id] != 0 && number.TryGetValue(colours[id], out int n) ? n : -1;
		}
		var meets = new HashSet<long>();
		foreach (long pair in _touching)
		{
			int a = kinds[(int)(pair >> 32)], b = kinds[(int)(uint)pair];
			if (a >= 0 && b >= 0 && a != b)
			{
				meets.Add(Pair(a, b));
			}
		}
		byte[] classes = Coloured(number.Count, meets);
		bool[] again = _colours is { } before ? Within(id => colours[id] != before[id]) : _toColour.All();
		Work(_toColour, again, kinds, coast: false, Encode);
		for (int id = 0; id < kinds.Length; id++)
		{
			_colourClass[id] = kinds[id] >= 0 ? classes[kinds[id]] : (byte)0;
		}
		_colours = colours;
	}

	/// <summary>The colours' part of the fields as they now stand - red, and alpha's upper bits - to be put back later.</summary>
	public CMapKeptColours KeepColours() => new(_toColour.Copy(), (byte[])_colourClass.Clone(), _colours);

	/// <summary>The colours' part put back as <see cref="KeepColours"/> kept it.</summary>
	public void PutBackColours(CMapKeptColours kept)
	{
		_toColour = kept.Distances.Copy();
		kept.Classes.CopyTo(_colourClass, 0);
		_colours = kept.Colours;
	}

	/// <summary>
	/// The four bytes of each pixel of some rows of the map, from <paramref name="top"/>, as many as <paramref name="into"/> has
	/// room for: what a texture of the fields is made of. Rows may be written beside each other.
	/// </summary>
	public void Write(int top, Span<byte> into)
	{
		ReadOnlySpan<ushort> raster = _raster.Span;
		for (int y = top, start = 0; start < into.Length; y++, start += _width * 4)
		{
			Span<byte> row = into.Slice(start, _width * 4);
			_toColour.Row(y, _width, row, 0, 4);
			_toProvince.Row(y, _width, row, 1, 4);
			_toCoast.Row(y, _width, row, 2, 4);
			ReadOnlySpan<ushort> ids = raster.Slice(y * _width, _width);
			for (int x = 0; x < ids.Length; x++)
			{
				int id = ids[x];
				row[x * 4 + 3] = id < _colourClass.Length ? (byte)(_colourClass[id] << 4 | _provinceClass[id]) : (byte)0;
			}
		}
	}

	/// <summary>The squares within red's reach of the provinces picked.</summary>
	private bool[] Within(Func<int, bool> picked)
	{
		var marks = new bool[_toColour.Across * _toColour.Down];
		for (int id = 0; id < _box.Length; id++)
		{
			if (_first[id] >= 0 && picked(id))
			{
				_toColour.Mark(marks, _box[id], (int)Reach + 2);
			}
		}
		return marks;
	}

	/// <summary>
	/// The squares asked for worked out again: each pixel's distance to the nearest that a pixel beside it of another kind
	/// marks, as <paramref name="encode"/> has it. A strip of rows at a time, the strips beside each other where they are many.
	/// </summary>
	private void Work(CMapTiles into, bool[] which, int[] kinds, bool coast, Func<float, byte> encode)
	{
		const int Side = CMapTiles.Side;
		List<(int Top, int Rows, int From, int To)> strips = into.Strips(which, StripRows);
		void Strip((int Top, int Rows, int From, int To) strip)
		{
			int left = strip.From * Side, right = Math.Min(_width, strip.To * Side);
			int top = strip.Top * Side, bottom = Math.Min(_height, (strip.Top + strip.Rows) * Side);
			var made = new byte[strip.Rows * (strip.To - strip.From) * Side * Side];
			int across = strip.To - strip.From;
			Distances(left, top, right, bottom, kinds, coast, (y, x0, row) =>
			{
				int tileRow = (y - top) / Side * across, inTile = (y - top) % Side * Side;
				for (int i = 0; i < row.Length; i++)
				{
					int x = x0 - left + i;
					made[(tileRow + x / Side) * Side * Side + inTile + x % Side] = encode(row[i]);
				}
			});
			for (int r = 0; r < strip.Rows; r++)
			{
				for (int c = 0; c < across; c++)
				{
					if (which[(strip.Top + r) * into.Across + strip.From + c])
					{
						into.Set(strip.From + c, strip.Top + r, made.AsSpan((r * across + c) * Side * Side, Side * Side));
					}
				}
			}
		}
		if (strips.Count > 3)
		{
			Parallel.ForEach(strips, Strip);
		}
		else
		{
			strips.ForEach(Strip);
		}
	}

	/// <summary>What is done with a row of distances, from the pixel <paramref name="x"/>.</summary>
	private delegate void DRow(int y, int x, ReadOnlySpan<float> row);

	/// <summary>
	/// The distances in a rectangle of the map, a row at a time from its first: each pixel's to the nearest marked pixel, plus
	/// half a pixel (Felzenszwalb and Huttenlocher's exact transform: a column's nearest by two sweeps, then each row's lower
	/// envelope of parabolas). Exact as far as <see cref="About"/>; a pixel further from every mark is told some distance
	/// further than <see cref="Reach"/>. A pixel is marked where one beside it is of another kind, both of a kind that counts
	/// - or, for the coast, where one of the two is and the other is not.
	/// </summary>
	private void Distances(int left, int top, int right, int bottom, int[] kinds, bool coast, DRow done)
	{
		const byte Far = 255;
		int x0 = Math.Max(0, left - About), x1 = Math.Min(_width, right + About);
		int y0 = Math.Max(0, top - About), y1 = Math.Min(_height, bottom + About);
		int w = x1 - x0, h = y1 - y0;
		ReadOnlySpan<ushort> raster = _raster.Span;
		// down each column, the distance to the nearest mark above and below: nought on one
		var column = new byte[w * h];
		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				column[y * w + x] = Marked(raster, (y0 + y) * _width + x0 + x, x0 + x, y0 + y, kinds, coast) ? (byte)0 : Far;
			}
		}
		for (int at = w; at < column.Length; at++)
		{
			byte above = column[at - w];
			if (above < Far && above + 1 < column[at])
			{
				column[at] = (byte)(above + 1);
			}
		}
		for (int at = column.Length - w - 1; at >= 0; at--)
		{
			byte below = column[at + w];
			if (below < Far && below + 1 < column[at])
			{
				column[at] = (byte)(below + 1);
			}
		}
		// along each row, the lower envelope of the parabolas from the columns' figures
		var v = new int[w];
		var z = new double[w + 1];
		var f = new float[w];
		var result = new float[right - left];
		for (int y = top; y < bottom; y++)
		{
			ReadOnlySpan<byte> row = column.AsSpan((y - y0) * w, w);
			int k = -1;
			for (int q = 0; q < w; q++)
			{
				if (row[q] == Far)
				{
					continue;
				}
				f[q] = (float)row[q] * row[q];
				if (k < 0)
				{
					k = 0;
					v[0] = q;
					z[0] = double.NegativeInfinity;
					z[1] = double.PositiveInfinity;
					continue;
				}
				double s;
				while (true)
				{
					int p = v[k];
					s = ((f[q] + (double)q * q) - (f[p] + (double)p * p)) / (2.0 * (q - p));
					if (s <= z[k])
					{
						k--;
						continue;
					}
					break;
				}
				k++;
				v[k] = q;
				z[k] = s;
				z[k + 1] = double.PositiveInfinity;
			}
			if (k < 0)
			{
				Array.Fill(result, Reach + 1);
			}
			else
			{
				k = 0;
				for (int x = 0; x < result.Length; x++)
				{
					int q = x + left - x0;
					while (z[k + 1] < q)
					{
						k++;
					}
					float dx = q - v[k];
					result[x] = MathF.Sqrt(dx * dx + f[v[k]]) + 0.5f;
				}
			}
			done(y, left, result);
		}
	}

	private bool Marked(ReadOnlySpan<ushort> raster, int at, int x, int y, int[] kinds, bool coast)
	{
		int Kind(int id) => id < kinds.Length ? kinds[id] : -1;
		int own = Kind(raster[at]);
		if (!coast && own < 0)
		{
			return false;
		}
		bool Parts(int id)
		{
			int other = Kind(id);
			return coast ? other >= 0 != own >= 0 : other >= 0 && other != own;
		}
		return x > 0 && Parts(raster[at - 1]) || x + 1 < _width && Parts(raster[at + 1])
			|| y > 0 && Parts(raster[at - _width]) || y + 1 < _height && Parts(raster[at + _width]);
	}

	/// <summary>The coast's distances, more than nought on land and less at sea, smoothed (<see cref="CoastSmoothing"/>).</summary>
	private void MakeCoast()
	{
		const int Side = CMapTiles.Side;
		int radius = CoastSmoothing <= 0f ? 0 : (int)MathF.Ceiling(CoastSmoothing * 3f);
		float[] kernel = Kernel(CoastSmoothing, radius);
		var kinds = new int[_land.Length];
		for (int id = 0; id < kinds.Length; id++)
		{
			kinds[id] = _land[id] ? 0 : -1;
		}
		Parallel.For(0, _toCoast.Down, down =>
		{
			int top = down * Side, bottom = Math.Min(_height, top + Side);
			int from = Math.Max(0, top - radius), to = Math.Min(_height, bottom + radius);
			int w = _width;
			var raw = new float[(to - from) * w];
			Distances(0, from, w, to, kinds, coast: true, (y, _, row) =>
			{
				ReadOnlySpan<ushort> ids = _raster.Span.Slice(y * w, w);
				for (int x = 0; x < w; x++)
				{
					raw[(y - from) * w + x] = Land(ids[x]) ? row[x] : -row[x];
				}
			});
			float[] smooth = raw;
			if (radius > 0)
			{
				// blurred along the rows and then the columns, the map's edges held
				var across = new float[raw.Length];
				for (int y = 0; y < to - from; y++)
				{
					for (int x = 0; x < w; x++)
					{
						float total = 0;
						for (int k = -radius; k <= radius; k++)
						{
							total += kernel[k + radius] * raw[y * w + Math.Clamp(x + k, 0, w - 1)];
						}
						across[y * w + x] = total;
					}
				}
				smooth = new float[raw.Length];
				for (int y = top; y < bottom; y++)
				{
					for (int x = 0; x < w; x++)
					{
						float total = 0;
						for (int k = -radius; k <= radius; k++)
						{
							total += kernel[k + radius] * across[(Math.Clamp(y + k, 0, _height - 1) - from) * w + x];
						}
						smooth[(y - from) * w + x] = total;
					}
				}
			}
			Span<byte> square = stackalloc byte[Side * Side];
			for (int tx = 0; tx < _toCoast.Across; tx++)
			{
				int wide = Math.Min(Side, w - tx * Side);
				for (int y = top; y < bottom; y++)
				{
					for (int x = 0; x < wide; x++)
					{
						int at = (y - from) * w + tx * Side + x;
						// Where smoothing takes much land away - an island or a cape a pixel or two across - the land's own shape is
						// kept, a little more than the cut an effect makes along the coast in hand, rather than the island lost.
						float keep = radius > 0 ? SmoothStep(IslandFrom, IslandTo, raw[at] - smooth[at]) : 0f;
						square[(y - top) * Side + x] = EncodeSigned(smooth[at] + (raw[at] + IslandMargin - smooth[at]) * keep);
					}
				}
				_toCoast.Set(tx, down, square);
			}
		});
	}

	private static float[] Kernel(float sigma, int radius)
	{
		var kernel = new float[radius * 2 + 1];
		if (radius == 0)
		{
			kernel[0] = 1f;
			return kernel;
		}
		float sum = 0;
		for (int k = -radius; k <= radius; k++)
		{
			kernel[k + radius] = MathF.Exp(-k * k / (2f * sigma * sigma));
			sum += kernel[k + radius];
		}
		for (int k = 0; k < kernel.Length; k++)
		{
			kernel[k] /= sum;
		}
		return kernel;
	}

	/// <summary>
	/// A class from 1 to 15 for each of <paramref name="count"/> kinds, every two that meet told apart where 15 are
	/// enough: the kinds with the most neighbours first, each the lowest class no neighbour has yet.
	/// </summary>
	private static byte[] Coloured(int count, IEnumerable<long> meets)
	{
		var neighbours = new List<int>?[count];
		foreach (long pair in meets)
		{
			int a = (int)(pair >> 32);
			int b = (int)(uint)pair;
			(neighbours[a] ??= new List<int>()).Add(b);
			(neighbours[b] ??= new List<int>()).Add(a);
		}
		var order = new int[count];
		for (int i = 0; i < count; i++)
		{
			order[i] = i;
		}
		Array.Sort(order, (a, b) =>
		{
			int byDegree = (neighbours[b]?.Count ?? 0).CompareTo(neighbours[a]?.Count ?? 0);
			return byDegree != 0 ? byDegree : a.CompareTo(b);
		});
		var classes = new byte[count];
		Span<bool> taken = stackalloc bool[Classes + 1];
		foreach (int kind in order)
		{
			taken.Clear();
			if (neighbours[kind] is { } list)
			{
				foreach (int other in list)
				{
					taken[classes[other]] = true;
				}
			}
			byte chosen = Classes;
			for (byte c = 1; c <= Classes; c++)
			{
				if (!taken[c])
				{
					chosen = c;
					break;
				}
			}
			classes[kind] = chosen;
		}
		return classes;
	}

	/// <summary>A distance in the red or blue channel's byte.</summary>
	public static byte Encode(float distance)
	{
		float share = Math.Clamp(distance / Reach, 0f, 1f);
		return (byte)MathF.Round(MathF.Sqrt(share) * 255f);
	}

	/// <summary>A signed distance in the blue channel's byte.</summary>
	public static byte EncodeSigned(float distance)
	{
		float share = Math.Clamp(MathF.Abs(distance) / Reach, 0f, 1f);
		return (byte)Math.Clamp(MathF.Round(127.5f + 127.5f * MathF.Sign(distance) * MathF.Sqrt(share)), 0f, 255f);
	}

	/// <summary>A blue byte as the signed distance it stands for.</summary>
	public static float DecodeSigned(byte value)
	{
		float s = value / 127.5f - 1f;
		return MathF.Sign(s) * s * s * Reach;
	}

	/// <summary>
	/// How far, in map pixels, the coast's distance is smoothed: the Gaussian's deviation. Lightly - about a pixel, so that
	/// the map's pixel steps run as the beaches already round them in the terrain view, and the shape is kept (the user:
	/// "lighter, akin to what the province borders are"); an effect may cut the land to it, as BlackICE's do.
	/// </summary>
	public const float CoastSmoothing = 1.0f;

	/// <summary>How much land, in map pixels, smoothing may take before the land's own shape is kept instead.</summary>
	private const float IslandFrom = 0.45f;
	private const float IslandTo = 1.0f;

	/// <summary>How far, in map pixels, a kept shape stands above the land's own line.</summary>
	private const float IslandMargin = 0.7f;

	private static float SmoothStep(float from, float to, float x)
	{
		float t = Math.Clamp((x - from) / (to - from), 0f, 1f);
		return t * t * (3f - 2f * t);
	}

	/// <summary>A red or blue byte as the distance it stands for.</summary>
	public static float Decode(byte value)
	{
		float share = value / 255f;
		return share * share * Reach;
	}
}
