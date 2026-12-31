using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): how far each point of the land is
/// from a front - a border between two provinces whose controllers are at war with each other - at half the map's size,
/// for an effect to make the fronts glow. A byte a texel: the distance in map pixels as <see cref="Reach"/> times the
/// byte over 255, squared; rows as the map's raster.
/// <para>Held in squares (<see cref="CMapTiles"/>), and only those within reach of a front are worked out: nothing as large
/// as the map is made for it (<c>docs/performance.md</c>, section 49).</para>
/// </summary>
public sealed class CMapFronts
{
	/// <summary>How many map pixels a texel is across.</summary>
	public const int Step = 2;

	/// <summary>How far, in map pixels, the distance reaches.</summary>
	public const float Reach = 64f;

	/// <summary>How many texels about a square the fronts count that its distances are worked out from.</summary>
	private const int About = (int)Reach / Step + 2;

	private readonly int _mapWidth;
	private readonly int _width;
	private readonly int _height;
	private readonly ReadOnlyMemory<ushort> _raster;

	/// <summary>Every two provinces with texels side by side, the lesser first, in the upper half; and the rectangle each one's texels lie in.</summary>
	private readonly long[] _touching;
	private readonly Dictionary<int, (int Left, int Top, int Right, int Bottom)> _box = new();

	private readonly CMapTiles _distances;

	public int Width => _width;
	public int Height => _height;

	/// <param name="raster">The map's province of each pixel, its rows. Held, not copied: it must not change.</param>
	public CMapFronts(int mapWidth, int mapHeight, ReadOnlyMemory<ushort> raster)
	{
		_mapWidth = mapWidth;
		_width = mapWidth / Step;
		_height = mapHeight / Step;
		_raster = raster;
		_distances = new CMapTiles(_width, _height, 255);
		var touching = new HashSet<long>();
		ReadOnlySpan<ushort> all = raster.Span;
		for (int y = 0; y < _height; y++)
		{
			for (int x = 0; x < _width; x++)
			{
				int id = Province(all, x, y);
				if (x == 0 || Province(all, x - 1, y) != id)
				{
					// a run of the province's begins: the rectangle takes in where it ends too
					int end = x;
					while (end + 1 < _width && Province(all, end + 1, y) == id)
					{
						end++;
					}
					_box[id] = _box.TryGetValue(id, out var box)
						? (Math.Min(box.Left, x), box.Top, Math.Max(box.Right, end), y) : (x, y, end, y);
				}
				if (x + 1 < _width && Province(all, x + 1, y) is var beside && beside != id)
				{
					touching.Add(Pair(id, beside));
				}
				if (y + 1 < _height && Province(all, x, y + 1) is var under && under != id)
				{
					touching.Add(Pair(id, under));
				}
			}
		}
		_touching = touching.ToArray();
	}

	private static long Pair(int a, int b) => a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a;

	private int Province(ReadOnlySpan<ushort> raster, int x, int y) => raster[y * Step * _mapWidth + x * Step];

	/// <summary>
	/// The fronts' distances made for each province's controller (an index, below nought for none - the sea, land nobody
	/// holds) and which controllers are at war, <paramref name="enemies"/>[a * count + b]: every texel far where there is no
	/// front. Written where they are wanted by <see cref="Write"/>. Not to be run beside itself.
	/// </summary>
	public void Make(int[] controllerOf, bool[] enemies, int count)
	{
		const int Side = CMapTiles.Side;
		int Controller(int id) => id < controllerOf.Length ? controllerOf[id] : -1;
		bool Enemies(int a, int b) => a >= 0 && b >= 0 && a != b && a < count && b < count && enemies[a * count + b];
		_distances.Clear(255);
		var marks = new bool[_distances.Across * _distances.Down];
		foreach (long pair in _touching)
		{
			int a = (int)(pair >> 32), b = (int)(uint)pair;
			if (Enemies(Controller(a), Controller(b)))
			{
				_distances.Mark(marks, _box[a], About);
				_distances.Mark(marks, _box[b], About);
			}
		}
		Parallel.ForEach(_distances.Strips(marks, 1), strip =>
		{
			int left = Math.Max(0, strip.From * Side - About), right = Math.Min(_width, strip.To * Side + About);
			int top = Math.Max(0, strip.Top * Side - About), bottom = Math.Min(_height, (strip.Top + 1) * Side + About);
			int w = right - left, h = bottom - top;
			ReadOnlySpan<ushort> raster = _raster.Span;
			var distance = new float[w * h];
			Array.Fill(distance, Far);
			for (int y = 0; y < h; y++)
			{
				for (int x = 0; x < w; x++)
				{
					int a = Controller(Province(raster, left + x, top + y));
					if (a < 0)
					{
						continue;
					}
					if (x + 1 < w && Enemies(a, Controller(Province(raster, left + x + 1, top + y))))
					{
						distance[y * w + x] = distance[y * w + x + 1] = 0f;
					}
					if (y + 1 < h && Enemies(a, Controller(Province(raster, left + x, top + y + 1))))
					{
						distance[y * w + x] = distance[(y + 1) * w + x] = 0f;
					}
				}
			}
			Spread(distance, w, h);
			Span<byte> square = stackalloc byte[Side * Side];
			for (int across = strip.From; across < strip.To; across++)
			{
				int wide = Math.Min(Side, _width - across * Side), high = Math.Min(Side, _height - strip.Top * Side);
				for (int y = 0; y < high; y++)
				{
					int from = (strip.Top * Side + y - top) * w + across * Side - left;
					for (int x = 0; x < wide; x++)
					{
						float share = Math.Clamp(distance[from + x] * Step / Reach, 0f, 1f);
						square[y * Side + x] = (byte)MathF.Round(MathF.Sqrt(share) * 255f);
					}
				}
				_distances.Set(across, strip.Top, square);
			}
		});
	}

	/// <summary>Some rows' bytes, from <paramref name="top"/>, as many as there is room for.</summary>
	public void Write(int top, Span<byte> into)
	{
		for (int y = top, start = 0; start < into.Length; y++, start += _width)
		{
			_distances.Row(y, _width, into.Slice(start, _width), 0, 1);
		}
	}

	private const float Far = 1e6f;

	/// <summary>A chamfer distance, in texels, to the nearest marked texel, nought on one: two sweeps, near enough for a glow.</summary>
	private static void Spread(float[] d, int w, int h)
	{
		const float Side = 1f;
		const float Corner = 1.41421f;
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
	}
}
