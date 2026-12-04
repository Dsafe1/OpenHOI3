using System;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A picture made NV12, the layout Windows' H.264 encoder takes (<c>docs/mechanics/video.md</c>, section 1): the light of
/// every pixel in a plane, then the two colours of every two by two pixels side by side in a plane half as high - in BT.601's
/// limited range, as ffmpeg's <c>yuv420p</c> makes it from the same frames. Made here rather than left to the system's
/// own converter, so that what the encoder is handed does not hang on which converter a machine has.
/// </summary>
public static class CNv12
{
	/// <summary>The bytes an NV12 picture of the size takes: a byte a pixel of light, and half that again of colour.</summary>
	public static int Length(int width, int height) => width * height * 3 / 2;

	/// <summary>
	/// An RGBA picture, rows top first, four bytes a pixel, written as NV12 into <paramref name="nv12"/>; the width and the
	/// height even. The colour of each two by two block is that of their average.
	/// </summary>
	public static void FromRgba(ReadOnlySpan<byte> rgba, int width, int height, Span<byte> nv12)
	{
		if (width <= 0 || height <= 0 || (width & 1) != 0 || (height & 1) != 0)
		{
			throw new ArgumentOutOfRangeException(nameof(width), $"{width} by {height}: NV12 asks for an even width and height");
		}
		if (rgba.Length < width * height * 4 || nv12.Length < Length(width, height))
		{
			throw new ArgumentException("the picture or the room for it is too short");
		}
		Span<byte> light = nv12[..(width * height)];
		Span<byte> colour = nv12[(width * height)..Length(width, height)];
		for (int y = 0; y < height; y++)
		{
			ReadOnlySpan<byte> row = rgba.Slice(y * width * 4, width * 4);
			Span<byte> lights = light.Slice(y * width, width);
			for (int x = 0; x < width; x++)
			{
				int r = row[4 * x], g = row[4 * x + 1], b = row[4 * x + 2];
				lights[x] = (byte)(((66 * r + 129 * g + 25 * b + 128) >> 8) + 16);
			}
		}
		for (int y = 0; y < height; y += 2)
		{
			ReadOnlySpan<byte> top = rgba.Slice(y * width * 4, width * 4), under = rgba.Slice((y + 1) * width * 4, width * 4);
			Span<byte> colours = colour.Slice(y / 2 * width, width);
			for (int x = 0; x < width; x += 2)
			{
				int i = 4 * x;
				int r = (top[i] + top[i + 4] + under[i] + under[i + 4] + 2) >> 2;
				int g = (top[i + 1] + top[i + 5] + under[i + 1] + under[i + 5] + 2) >> 2;
				int b = (top[i + 2] + top[i + 6] + under[i + 2] + under[i + 6] + 2) >> 2;
				colours[x] = (byte)(((-38 * r - 74 * g + 112 * b + 128) >> 8) + 128);
				colours[x + 1] = (byte)(((112 * r - 94 * g - 18 * b + 128) >> 8) + 128);
			}
		}
	}
}
