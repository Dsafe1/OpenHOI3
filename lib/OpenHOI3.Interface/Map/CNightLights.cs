using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): the lights of the land at night,
/// a byte a texel at a quarter of the map's size - each place a glow as strong as it is given, with a few smaller lights
/// scattered about it, the same for the same place every time.
/// </summary>
public static class CNightLights
{
	/// <summary>How many map pixels a texel of the lights is across.</summary>
	public const int Step = 4;

	/// <param name="places">Each place in map pixels, in the texture's rows, its strength from 0 to 1, and a number to scatter by.</param>
	public static byte[] Make(int mapWidth, int mapHeight, IEnumerable<(Vector2 Place, float Strength, int Seed)> places,
		out int width, out int height)
	{
		int w = width = mapWidth / Step;
		int h = height = mapHeight / Step;
		var light = new float[w * h];
		foreach ((Vector2 place, float strength, int seed) in places)
		{
			if (strength <= 0f)
			{
				continue;
			}
			var middle = place / Step;
			Glow(light, w, h, middle, 0.45f + 0.8f * strength, strength);
			var random = new Random(seed);
			int around = 2 + (int)(6f * strength);
			for (int i = 0; i < around; i++)
			{
				float angle = (float)random.NextDouble() * MathF.Tau;
				float reach = 1.5f + (float)random.NextDouble() * (2.5f + 3f * strength);
				var at = middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * reach;
				Glow(light, w, h, at, 0.4f, strength * (0.3f + 0.4f * (float)random.NextDouble()));
			}
		}
		var bytes = new byte[w * h];
		for (int i = 0; i < bytes.Length; i++)
		{
			bytes[i] = (byte)Math.Clamp((int)(255f * (1f - MathF.Exp(-light[i] * 1.3f))), 0, 255);
		}
		return bytes;
	}

	/// <summary>A round glow added about a point, of a radius in texels and a strength at its middle.</summary>
	private static void Glow(float[] light, int w, int h, Vector2 middle, float radius, float strength)
	{
		int reach = (int)MathF.Ceiling(radius * 3f);
		int cx = (int)MathF.Round(middle.X);
		int cy = (int)MathF.Round(middle.Y);
		for (int y = Math.Max(0, cy - reach); y <= Math.Min(h - 1, cy + reach); y++)
		{
			for (int dx = -reach; dx <= reach; dx++)
			{
				int x = ((cx + dx) % w + w) % w;
				float d2 = (cx + dx - middle.X) * (cx + dx - middle.X) + (y - middle.Y) * (y - middle.Y);
				light[y * w + x] += strength * MathF.Exp(-d2 / (2f * radius * radius));
			}
		}
	}
}
