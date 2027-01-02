using System;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for an enhanced mod's map look with a <c>lamp</c> (<c>docs/mechanics/mapdraw.md</c>, section 9): how much light lies
/// on each province, and that light run out softly over the land about it, at a quarter of the map's size, for an effect to
/// draw the map by. The sea takes no light and gives none, so a coast is as bright as its land; the map is round. Reads the
/// game only in <see cref="On"/>; the rest is worked out from bytes, beside anything.
/// </summary>
public sealed class CMapLight
{
	/// <summary>How many map pixels a texel is across.</summary>
	public const int Step = 4;

	private readonly ushort[] _provinces;
	private readonly bool[] _land;
	private float[]? _landRun;
	private int _radius = -1;

	public int Width { get; }
	public int Height { get; }

	/// <param name="raster">The map's province of each pixel, its rows.</param>
	/// <param name="isLand">Whether a province is land.</param>
	public CMapLight(int mapWidth, int mapHeight, ReadOnlySpan<ushort> raster, Func<int, bool> isLand)
	{
		Width = mapWidth / Step;
		Height = mapHeight / Step;
		_provinces = new ushort[Width * Height];
		_land = new bool[Width * Height];
		for (int y = 0; y < Height; y++)
		{
			for (int x = 0; x < Width; x++)
			{
				int at = y * Width + x;
				_provinces[at] = raster[(y * Step + Step / 2) * mapWidth + x * Step + Step / 2];
				_land[at] = isLand(_provinces[at]);
			}
		}
	}

	/// <summary>
	/// The light on what a country holds, 0 to 1, for the one whose map it is: his own the whole, his friends' and what he
	/// sees by the look. Nobody's map lies in the look's <c>nobody</c>, the whole light where it says none.
	/// </summary>
	public static float On(CGameState state, CCountryTag? holder, CCountryTag? whose, bool seen, CMapLampLook lamp)
	{
		if (whose is not { } us)
		{
			return lamp.Nobody;
		}
		if (holder == us)
		{
			return 1f;
		}
		float light = seen ? lamp.Seen : 0f;
		return holder is { } them && Friends(state, us, them) ? Math.Max(light, lamp.Allies) : light;
	}

	private static bool Friends(CGameState state, CCountryTag one, CCountryTag other)
	{
		if (state.Country(one) is not { } us || state.Country(other) is not { } them)
		{
			return false;
		}
		return (us.Faction.Length > 0 && us.Faction == them.Faction) || them.Overlord == one || us.Overlord == other
			|| CCountryLists.HasAlliance(state, one, other);
	}

	/// <summary>
	/// The provinces' light, a byte each, run out over the land by about <paramref name="spread"/> map pixels: a byte a texel,
	/// rows as the map's raster. Each point the mean of the light on the land about it.
	/// </summary>
	public byte[] Soft(byte[] light, float spread)
	{
		// Three runs of a box, whose spread together is about its radius: near enough a bell.
		int radius = spread <= 0f ? 0 : Math.Max(1, (int)MathF.Round(spread / (2f * Step)));
		var lit = new float[_provinces.Length];
		for (int at = 0; at < lit.Length; at++)
		{
			lit[at] = _land[at] && _provinces[at] < light.Length ? light[_provinces[at]] : 0f;
		}
		if (_landRun is null || _radius != radius)
		{
			var land = new float[_provinces.Length];
			for (int at = 0; at < land.Length; at++)
			{
				land[at] = _land[at] ? 1f : 0f;
			}
			_landRun = Run(land, radius);
			_radius = radius;
		}
		lit = Run(lit, radius);
		var bytes = new byte[lit.Length];
		for (int at = 0; at < bytes.Length; at++)
		{
			// Out at sea, where no land is near, there is nothing to light.
			bytes[at] = _landRun[at] < 0.001f ? (byte)0 : (byte)Math.Clamp(MathF.Round(lit[at] / _landRun[at]), 0f, 255f);
		}
		return bytes;
	}

	private float[] Run(float[] of, int radius)
	{
		if (radius == 0)
		{
			return of;
		}
		int w = Width, h = Height;
		float share = 1f / (2 * radius + 1);
		var into = new float[of.Length];
		for (int pass = 0; pass < 3; pass++)
		{
			for (int y = 0; y < h; y++)
			{
				int row = y * w;
				float sum = 0f;
				for (int k = -radius; k <= radius; k++)
				{
					sum += of[row + ((k % w) + w) % w];
				}
				for (int x = 0; x < w; x++)
				{
					into[row + x] = sum * share;
					sum += of[row + (x + radius + 1) % w] - of[row + (((x - radius) % w) + w) % w];
				}
			}
			(of, into) = (into, of);
			for (int x = 0; x < w; x++)
			{
				float sum = 0f;
				for (int k = -radius; k <= radius; k++)
				{
					sum += of[Math.Clamp(k, 0, h - 1) * w + x];
				}
				for (int y = 0; y < h; y++)
				{
					into[y * w + x] = sum * share;
					sum += of[Math.Min(y + radius + 1, h - 1) * w + x] - of[Math.Max(y - radius, 0) * w + x];
				}
			}
			(of, into) = (into, of);
		}
		return of;
	}

	/// <summary>Two lights side by side, two bytes a texel, the first of each pair the light so far: what an easing goes between.</summary>
	/// <param name="pairs">The pairs last made; null where there is no light yet, and the new one is there at once.</param>
	/// <param name="share">How far the easing between those had come.</param>
	public static byte[] Pairs(byte[]? pairs, float share, byte[] to)
	{
		var made = new byte[to.Length * 2];
		for (int at = 0; at < to.Length; at++)
		{
			made[at * 2] = pairs is null ? to[at] : (byte)MathF.Round(pairs[at * 2] + (pairs[at * 2 + 1] - pairs[at * 2]) * share);
			made[at * 2 + 1] = to[at];
		}
		return made;
	}
}
