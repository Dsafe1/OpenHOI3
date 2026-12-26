using System;
using System.Threading.Tasks;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): a soft height of the land made from
/// what terrain.bmp paints - the original's map holds no heights - for an effect to light as relief. Each palette index's
/// terrain gives a height by its name (a mountain's the most, a highland's and a hill's less, any other none); the
/// heights are taken at half the map's size and blurred, so that a range rises and falls rather than steps. A byte a
/// texel, 0 the lowest and 255 the highest, rows as the map's.
/// </summary>
public static class CMapRelief
{
	/// <summary>How many map pixels a texel of the relief is across.</summary>
	public const int Step = 2;

	/// <summary>The blur's deviation, in texels of the relief.</summary>
	public const float Softness = 1.3f;

	/// <summary>The height a terrain's name gives: by the words BlackICE's and the original's names are made of.</summary>
	public static float HeightOf(string name, bool isWater)
	{
		if (isWater)
		{
			return 0f;
		}
		string n = name.ToLowerInvariant();
		return n.Contains("mountain") ? 1f
			: n.Contains("highland") ? 0.55f
			: n.Contains("hill") ? 0.4f
			: 0.05f;
	}

	/// <summary>The relief of a terrain raster (palette indices, the map's rows), given each index's height.</summary>
	public static byte[] Make(int width, int height, byte[] terrain, float[] heightOfIndex, out int reliefWidth,
		out int reliefHeight)
	{
		int w = reliefWidth = width / Step;
		int h = reliefHeight = height / Step;
		var field = new float[w * h];
		Parallel.For(0, h, y =>
		{
			for (int x = 0; x < w; x++)
			{
				float sum = 0f;
				for (int dy = 0; dy < Step; dy++)
				{
					int row = (y * Step + dy) * width;
					for (int dx = 0; dx < Step; dx++)
					{
						byte index = terrain[row + x * Step + dx];
						sum += index < heightOfIndex.Length ? heightOfIndex[index] : 0f;
					}
				}
				field[y * w + x] = sum / (Step * Step);
			}
		});
		Blur(field, w, h, Softness);
		var bytes = new byte[w * h];
		for (int at = 0; at < bytes.Length; at++)
		{
			bytes[at] = (byte)Math.Clamp((int)MathF.Round(field[at] * 255f), 0, 255);
		}
		return bytes;
	}

	/// <summary>A Gaussian blur in place, rows then columns, the map's east and west edges meeting, its north and south held.</summary>
	private static void Blur(float[] field, int w, int h, float sigma)
	{
		int radius = (int)MathF.Ceiling(sigma * 3f);
		var kernel = new float[radius * 2 + 1];
		float total = 0f;
		for (int k = -radius; k <= radius; k++)
		{
			kernel[k + radius] = MathF.Exp(-k * k / (2f * sigma * sigma));
			total += kernel[k + radius];
		}
		for (int k = 0; k < kernel.Length; k++)
		{
			kernel[k] /= total;
		}
		var copy = new float[field.Length];
		Parallel.For(0, h, y =>
		{
			int row = y * w;
			for (int x = 0; x < w; x++)
			{
				float sum = 0f;
				for (int k = -radius; k <= radius; k++)
				{
					int across = x + k;
					across = across < 0 ? across + w : across >= w ? across - w : across;
					sum += kernel[k + radius] * field[row + across];
				}
				copy[row + x] = sum;
			}
		});
		Parallel.For(0, h, y =>
		{
			for (int x = 0; x < w; x++)
			{
				float sum = 0f;
				for (int k = -radius; k <= radius; k++)
				{
					sum += kernel[k + radius] * copy[Math.Clamp(y + k, 0, h - 1) * w + x];
				}
				field[y * w + x] = sum;
			}
		});
	}
}
