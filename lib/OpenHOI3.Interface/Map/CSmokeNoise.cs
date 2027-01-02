using System;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The picture the battles' smoke, foam and flames are cut from (<c>docs/mechanics/mapbattles.md</c>, section 4): clouds in red and
/// ridges in green, two bytes a point, running on from each edge to the one across. Made by sums of slopes drawn by chance, always the
/// same; no picture of anybody's.
/// </summary>
public static class CSmokeNoise
{
	/// <summary>Its side, in points.</summary>
	public const int Side = 256;

	/// <summary>How much of an octave's strength the next has.</summary>
	private const float Gain = 0.55f;

	/// <summary>Red and green, row after row.</summary>
	public static byte[] Make()
	{
		var made = new byte[Side * Side * 2];
		Lay(made, 0, first: 4, octaves: 5, ridged: false, seed: 7);
		Lay(made, 1, first: 8, octaves: 4, ridged: true, seed: 11);
		return made;
	}

	private static void Lay(byte[] into, int channel, int first, int octaves, bool ridged, uint seed)
	{
		var sum = new float[Side * Side];
		float strength = 1f;
		for (int octave = 0; octave < octaves; octave++, strength *= Gain)
		{
			int cells = first << octave;
			for (int y = 0; y < Side; y++)
			{
				(int row, int nextRow, float down) = Cell(y, cells);
				for (int x = 0; x < Side; x++)
				{
					(int column, int next, float across) = Cell(x, cells);
					// Slopes at the cells' corners and not heights, whose square cells showed in the smoke from close by.
					(float dx, float dy) = (x * cells / (float)Side - column, y * cells / (float)Side - row);
					float above = Mix(Slope(column, row, octave, seed, dx, dy), Slope(next, row, octave, seed, dx - 1f, dy), across);
					float below = Mix(Slope(column, nextRow, octave, seed, dx, dy - 1f), Slope(next, nextRow, octave, seed, dx - 1f, dy - 1f), across);
					float at = Mix(above, below, down);
					sum[y * Side + x] += strength * (ridged ? -MathF.Abs(at) : at);
				}
			}
		}
		// Spread over the whole range, but for a hundredth at either end.
		var sorted = (float[])sum.Clone();
		Array.Sort(sorted);
		float least = sorted[sorted.Length / 100], greatest = sorted[^(sorted.Length / 100)];
		for (int index = 0; index < sum.Length; index++)
		{
			into[index * 2 + channel] = (byte)(Math.Clamp((sum[index] - least) / (greatest - least), 0f, 1f) * 255f + 0.5f);
		}
	}

	private static (int Cell, int Next, float Share) Cell(int point, int cells)
	{
		float at = point * cells / (float)Side;
		int cell = (int)at;
		float share = at - cell;
		return (cell, (cell + 1) % cells, share * share * share * (share * (share * 6f - 15f) + 10f));
	}

	private static float Mix(float a, float b, float share) => a + (b - a) * share;

	/// <summary>How high a slope whose way is drawn for a corner is at a point so far from it.</summary>
	private static float Slope(int x, int y, int octave, uint seed, float dx, float dy)
	{
		(float down, float across) = MathF.SinCos(Chance(x, y, octave, seed) * MathF.Tau);
		return across * dx + down * dy;
	}

	private static float Chance(int x, int y, int octave, uint seed)
	{
		uint v = (uint)x * 374761393u + (uint)y * 668265263u + (uint)octave * 2246822519u + seed * 3266489917u;
		v = (v ^ (v >> 13)) * 1274126177u;
		v ^= v >> 16;
		return (v & 0xFFFFFF) / 16777216f;
	}
}
