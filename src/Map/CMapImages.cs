using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// An image as large as the map made of rows written where they are wanted, in memory of the system's that is given back at
/// once: an array of .NET's as large would lie among its large objects until the next full collection, some hundreds of
/// megabytes of them in a minute of war (<c>docs/performance.md</c>, section 49). Beside anything, on any thread.
/// </summary>
public static class CMapImages
{
	/// <summary>Some rows' bytes, from the first of them, written into the room given.</summary>
	public delegate void DRows(int top, Span<byte> into);

	/// <summary>How many rows are written at a time.</summary>
	private const int Rows = 64;

	public static unsafe Image Make(int width, int height, Image.Format format, int bytesAPixel, DRows write)
	{
		int row = width * bytesAPixel;
		nint length = (nint)row * height;
		byte* held = (byte*)NativeMemory.Alloc((nuint)length);
		try
		{
			nint at = (nint)held;
			Parallel.For(0, (height + Rows - 1) / Rows, strip =>
			{
				int top = strip * Rows;
				write(top, new Span<byte>((byte*)at + (nint)top * row, Math.Min(Rows, height - top) * row));
			});
			return Image.CreateFromData(width, height, false, format, new ReadOnlySpan<byte>(held, checked((int)length)));
		}
		finally
		{
			NativeMemory.Free(held);
		}
	}
}
