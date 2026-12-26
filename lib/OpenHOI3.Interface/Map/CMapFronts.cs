using System;
using System.Threading.Tasks;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): how far each point of the land is
/// from a front - a border between two provinces whose controllers are at war with each other - at half the map's size,
/// for an effect to make the fronts glow. A byte a texel: the distance in map pixels as <see cref="Reach"/> times the
/// byte over 255, squared; rows as the map's raster.
/// </summary>
public sealed class CMapFronts
{
	/// <summary>How many map pixels a texel is across.</summary>
	public const int Step = 2;

	/// <summary>How far, in map pixels, the distance reaches.</summary>
	public const float Reach = 64f;

	private readonly int _width;
	private readonly int _height;
	private readonly ushort[] _provinces;

	public int Width => _width;
	public int Height => _height;

	/// <param name="raster">The map's province of each pixel, its rows.</param>
	public CMapFronts(int mapWidth, int mapHeight, ReadOnlySpan<ushort> raster)
	{
		_width = mapWidth / Step;
		_height = mapHeight / Step;
		_provinces = new ushort[_width * _height];
		for (int y = 0; y < _height; y++)
		{
			for (int x = 0; x < _width; x++)
			{
				_provinces[y * _width + x] = raster[y * Step * mapWidth + x * Step];
			}
		}
	}

	/// <summary>
	/// The fronts' distances for each province's controller (an index, below nought for none - the sea, land nobody
	/// holds) and which controllers are at war, <paramref name="enemies"/>[a * count + b]. All nought-free bytes - every
	/// texel far - where there is no front.
	/// </summary>
	public byte[] Make(int[] controllerOf, bool[] enemies, int count)
	{
		int w = _width;
		int h = _height;
		var seeds = new bool[w * h];
		bool any = false;
		int Controller(int at)
		{
			int id = _provinces[at];
			return id < controllerOf.Length ? controllerOf[id] : -1;
		}
		bool Enemies(int a, int b) => a >= 0 && b >= 0 && a != b && a < count && b < count && enemies[a * count + b];
		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				int at = y * w + x;
				int a = Controller(at);
				if (a < 0)
				{
					continue;
				}
				if (x + 1 < w && Enemies(a, Controller(at + 1)))
				{
					seeds[at] = seeds[at + 1] = any = true;
				}
				if (y + 1 < h && Enemies(a, Controller(at + w)))
				{
					seeds[at] = seeds[at + w] = any = true;
				}
			}
		}
		var bytes = new byte[w * h];
		if (!any)
		{
			Array.Fill(bytes, (byte)255);
			return bytes;
		}
		var distance = Distance(seeds, w, h);
		Parallel.For(0, h, y =>
		{
			for (int at = y * w, end = at + w; at < end; at++)
			{
				float share = Math.Clamp(distance[at] * Step / Reach, 0f, 1f);
				bytes[at] = (byte)MathF.Round(MathF.Sqrt(share) * 255f);
			}
		});
		return bytes;
	}

	/// <summary>A chamfer distance, in texels, to the nearest marked texel: two sweeps, near enough for a glow.</summary>
	private static float[] Distance(bool[] seeds, int w, int h)
	{
		const float Far = 1e6f;
		const float Side = 1f;
		const float Corner = 1.41421f;
		var d = new float[w * h];
		for (int at = 0; at < d.Length; at++)
		{
			d[at] = seeds[at] ? 0f : Far;
		}
		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				int at = y * w + x;
				float v = d[at];
				if (x > 0) v = MathF.Min(v, d[at - 1] + Side);
				if (y > 0)
				{
					v = MathF.Min(v, d[at - w] + Side);
					if (x > 0) v = MathF.Min(v, d[at - w - 1] + Corner);
					if (x + 1 < w) v = MathF.Min(v, d[at - w + 1] + Corner);
				}
				d[at] = v;
			}
		}
		for (int y = h - 1; y >= 0; y--)
		{
			for (int x = w - 1; x >= 0; x--)
			{
				int at = y * w + x;
				float v = d[at];
				if (x + 1 < w) v = MathF.Min(v, d[at + 1] + Side);
				if (y + 1 < h)
				{
					v = MathF.Min(v, d[at + w] + Side);
					if (x + 1 < w) v = MathF.Min(v, d[at + w + 1] + Corner);
					if (x > 0) v = MathF.Min(v, d[at + w - 1] + Corner);
				}
				d[at] = v;
			}
		}
		return d;
	}
}
