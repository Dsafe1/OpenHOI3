using System;
using System.Collections.Generic;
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
/// </summary>
public sealed class CMapDistanceFields
{
	/// <summary>How far, in map pixels, the red and blue channels reach.</summary>
	public const float Reach = 48f;

	/// <summary>The green channel's steps in a pixel.</summary>
	public const float ProvinceSteps = 32f;

	private const int Classes = 15;

	private readonly int _width;
	private readonly int _height;
	private readonly ushort[] _raster;
	private readonly bool[] _land;
	private readonly float[] _scratch;

	/// <summary>The fields, four bytes a pixel, row by row from the map's first.</summary>
	public byte[] Bytes { get; }

	public int Width => _width;
	public int Height => _height;

	/// <param name="raster">The map's province of each pixel, row by row.</param>
	/// <param name="isLand">Whether a province is land; nought and any id past the provinces is neither.</param>
	public CMapDistanceFields(int width, int height, ReadOnlySpan<ushort> raster, int provinceCount, Func<int, bool> isLand)
	{
		if (raster.Length != width * height)
		{
			throw new ArgumentException("The raster is not the map's size.", nameof(raster));
		}
		_width = width;
		_height = height;
		_raster = raster.ToArray();
		_land = new bool[Math.Max(provinceCount, 1)];
		for (int id = 1; id < _land.Length; id++)
		{
			_land[id] = isLand(id);
		}
		_scratch = new float[width * height];
		Bytes = new byte[width * height * 4];
		MakeProvincesAndCoast();
	}

	private bool Land(int id) => id > 0 && id < _land.Length && _land[id];

	/// <summary>
	/// The colour fields made again for each province's colour (0 for none: a province with none draws no border), the
	/// colour's own bits compared, nothing else. Answers nothing; <see cref="Bytes"/> holds the result. Not to be run
	/// beside itself.
	/// </summary>
	public void SetColours(IReadOnlyList<uint> colourOf)
	{
		uint Colour(int id) => Land(id) && id < colourOf.Count ? colourOf[id] : 0;
		// The colours' classes: every colour a number, every two colours that meet a pair, greedily told apart.
		var number = new Dictionary<uint, int>();
		var byPixel = new int[_raster.Length];
		for (int at = 0; at < _raster.Length; at++)
		{
			uint colour = Colour(_raster[at]);
			if (colour == 0)
			{
				byPixel[at] = -1;
				continue;
			}
			if (!number.TryGetValue(colour, out int n))
			{
				n = number.Count;
				number[colour] = n;
			}
			byPixel[at] = n;
		}
		var meets = new HashSet<long>();
		var seeds = new bool[_raster.Length];
		Neighbours(byPixel, seeds, meets, a => a >= 0);
		byte[] classes = Coloured(number.Count, meets);
		Transform(seeds, _scratch);
		byte[] bytes = Bytes;
		Parallel.For(0, _height, y =>
		{
			for (int at = y * _width, end = at + _width; at < end; at++)
			{
				bytes[at * 4] = Encode(_scratch[at]);
				int n = byPixel[at];
				byte own = n >= 0 ? classes[n] : (byte)0;
				bytes[at * 4 + 3] = (byte)((bytes[at * 4 + 3] & 0x0F) | own << 4);
			}
		});
	}

	/// <summary>The colours' part of the fields as they now stand - red, and alpha's upper bits - to be put back later.</summary>
	public byte[] KeepColours()
	{
		var kept = new byte[_raster.Length * 2];
		byte[] bytes = Bytes;
		Parallel.For(0, _height, y =>
		{
			for (int at = y * _width, end = at + _width; at < end; at++)
			{
				kept[at * 2] = bytes[at * 4];
				kept[at * 2 + 1] = (byte)(bytes[at * 4 + 3] & 0xF0);
			}
		});
		return kept;
	}

	/// <summary>The colours' part put back as <see cref="KeepColours"/> kept it.</summary>
	public void PutBackColours(byte[] kept)
	{
		byte[] bytes = Bytes;
		Parallel.For(0, _height, y =>
		{
			for (int at = y * _width, end = at + _width; at < end; at++)
			{
				bytes[at * 4] = kept[at * 2];
				bytes[at * 4 + 3] = (byte)((bytes[at * 4 + 3] & 0x0F) | kept[at * 2 + 1]);
			}
		});
	}

	/// <summary>The province and coast fields, and the provinces' classes, which the map's colours never change.</summary>
	private void MakeProvincesAndCoast()
	{
		var byPixel = new int[_raster.Length];
		for (int at = 0; at < _raster.Length; at++)
		{
			int id = _raster[at];
			byPixel[at] = Land(id) ? id : -1;
		}
		var meets = new HashSet<long>();
		var seeds = new bool[_raster.Length];
		Neighbours(byPixel, seeds, meets, a => a >= 0);
		byte[] classes = Coloured(_land.Length, meets);
		Transform(seeds, _scratch);
		byte[] bytes = Bytes;
		for (int at = 0; at < _raster.Length; at++)
		{
			float d = _scratch[at];
			bytes[at * 4 + 1] = (byte)Math.Min(255, (int)MathF.Round(d * ProvinceSteps));
			int id = byPixel[at];
			bytes[at * 4 + 3] = id >= 0 ? classes[id] : (byte)0;
		}
		// The coast: a pixel of land beside the sea or of sea beside land.
		Array.Clear(seeds);
		for (int y = 0; y < _height; y++)
		{
			for (int x = 0; x < _width; x++)
			{
				int at = y * _width + x;
				bool land = byPixel[at] >= 0;
				if (x + 1 < _width && byPixel[at + 1] >= 0 != land)
				{
					seeds[at] = true;
					seeds[at + 1] = true;
				}
				if (y + 1 < _height && byPixel[at + _width] >= 0 != land)
				{
					seeds[at] = true;
					seeds[at + _width] = true;
				}
			}
		}
		Transform(seeds, _scratch);
		for (int at = 0; at < _raster.Length; at++)
		{
			if (byPixel[at] < 0)
			{
				_scratch[at] = -_scratch[at];
			}
		}
		if (CoastSmoothing <= 0f)
		{
			for (int at = 0; at < _raster.Length; at++)
			{
				bytes[at * 4 + 2] = EncodeSigned(_scratch[at]);
			}
			return;
		}
		float[] raw = (float[])_scratch.Clone();
		Smooth(_scratch, CoastSmoothing);
		for (int at = 0; at < _raster.Length; at++)
		{
			// Where smoothing takes much land away - an island or a cape a pixel or two across - the land's own shape is
			// kept, a little more than the cut an effect makes along the coast in hand, rather than the island lost.
			float lost = raw[at] - _scratch[at];
			float keep = SmoothStep(IslandFrom, IslandTo, lost);
			bytes[at * 4 + 2] = EncodeSigned(_scratch[at] + (raw[at] + IslandMargin - _scratch[at]) * keep);
		}
	}

	/// <summary>
	/// Every pixel that a pixel to its right or below it of another kind - both counted by <paramref name="counts"/> -
	/// marked, and each such pair of kinds noted.
	/// </summary>
	private void Neighbours(int[] kind, bool[] seeds, HashSet<long> meets, Func<int, bool> counts)
	{
		for (int y = 0; y < _height; y++)
		{
			for (int x = 0; x < _width; x++)
			{
				int at = y * _width + x;
				int a = kind[at];
				if (!counts(a))
				{
					continue;
				}
				if (x + 1 < _width)
				{
					Meet(at, at + 1);
				}
				if (y + 1 < _height)
				{
					Meet(at, at + _width);
				}
			}
		}

		void Meet(int at, int other)
		{
			int a = kind[at];
			int b = kind[other];
			if (b == a || !counts(b))
			{
				return;
			}
			seeds[at] = true;
			seeds[other] = true;
			meets.Add(a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a);
		}
	}

	/// <summary>
	/// A class from 1 to 15 for each of <paramref name="count"/> kinds, every two that meet told apart where 15 are
	/// enough: the kinds with the most neighbours first, each the lowest class no neighbour has yet.
	/// </summary>
	private static byte[] Coloured(int count, HashSet<long> meets)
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
	/// the map's pixel steps run as the beaches already round them in the terrain view, and the shape is kept (the user,
	/// 2026-12-17: "lighter, akin to what the province borders are"). The land itself is not cut to it: the coast drawn is
	/// the game's meshes', and only what an effect measures from the coast - BlackICE's band along it - is smoothed.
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

	/// <summary>A field blurred in place by a Gaussian of the given deviation, along the rows and then the columns, the edges held.</summary>
	private void Smooth(float[] field, float sigma)
	{
		int radius = (int)MathF.Ceiling(sigma * 3f);
		var kernel = new float[radius * 2 + 1];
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
		int w = _width;
		int h = _height;
		var copy = new float[field.Length];
		Parallel.For(0, h, y =>
		{
			int row = y * w;
			for (int x = 0; x < w; x++)
			{
				float total = 0;
				for (int k = -radius; k <= radius; k++)
				{
					total += kernel[k + radius] * field[row + Math.Clamp(x + k, 0, w - 1)];
				}
				copy[row + x] = total;
			}
		});
		Parallel.For(0, h, y =>
		{
			int row = y * w;
			for (int x = 0; x < w; x++)
			{
				float total = 0;
				for (int k = -radius; k <= radius; k++)
				{
					total += kernel[k + radius] * copy[Math.Clamp(y + k, 0, h - 1) * w + x];
				}
				field[row + x] = total;
			}
		});
	}

	/// <summary>A red or blue byte as the distance it stands for.</summary>
	public static float Decode(byte value)
	{
		float share = value / 255f;
		return share * share * Reach;
	}

	/// <summary>
	/// Each pixel's distance to the nearest marked pixel, plus half a pixel (Felzenszwalb and Huttenlocher's exact
	/// transform: a column's nearest by two sweeps, then each row's lower envelope of parabolas), none further than
	/// <see cref="Reach"/> worth working out.
	/// </summary>
	private void Transform(bool[] seeds, float[] result)
	{
		const float Far = 1e12f;
		int w = _width;
		int h = _height;
		// down each column, the distance to the nearest mark above and below, squared
		Parallel.For(0, (w + 63) / 64, block =>
		{
			int x0 = block * 64;
			int x1 = Math.Min(w, x0 + 64);
			Span<float> last = stackalloc float[64];
			last.Fill(-Far);
			for (int y = 0; y < h; y++)
			{
				for (int x = x0; x < x1; x++)
				{
					int at = y * w + x;
					if (seeds[at])
					{
						last[x - x0] = y;
					}
					result[at] = y - last[x - x0];
				}
			}
			last.Fill(Far);
			for (int y = h - 1; y >= 0; y--)
			{
				for (int x = x0; x < x1; x++)
				{
					int at = y * w + x;
					if (seeds[at])
					{
						last[x - x0] = y;
					}
					float d = MathF.Min(result[at], last[x - x0] - y);
					result[at] = d >= Reach * 2 ? Far : d * d;
				}
			}
		});
		// along each row, the lower envelope of the parabolas from the marked columns' figures
		Parallel.For(0, h, () => (new int[w], new double[w + 1], new float[w]), (y, _, buffers) =>
		{
			(int[] v, double[] z, float[] f) = buffers;
			int row = y * w;
			Array.Copy(result, row, f, 0, w);
			int k = -1;
			for (int q = 0; q < w; q++)
			{
				if (f[q] >= Far)
				{
					continue;
				}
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
				Array.Fill(result, Reach + 1, row, w);
				return buffers;
			}
			k = 0;
			for (int q = 0; q < w; q++)
			{
				while (z[k + 1] < q)
				{
					k++;
				}
				float dx = q - v[k];
				result[row + q] = MathF.Sqrt(dx * dx + f[v[k]]) + 0.5f;
			}
			return buffers;
		}, _ => { });
	}
}
