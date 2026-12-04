using System;
using System.IO;
using System.IO.Compression;
using System.Text;

/// <summary>
/// RGBA bytes written as a PNG file: one IDAT of rows filtered by none, deflated. Enough for a picture the tool paints
/// itself - a Wiki map's frame - to be looked at; nothing is read back.
/// </summary>
internal static class CPngFile
{
	public static void Write(string path, byte[] rgba, int width, int height)
	{
		using var file = File.Create(path);
		Write(file, rgba, width, height);
	}

	/// <summary>The PNG's bytes: what a saved page carries in itself.</summary>
	public static byte[] Bytes(byte[] rgba, int width, int height)
	{
		using var bytes = new MemoryStream();
		Write(bytes, rgba, width, height);
		return bytes.ToArray();
	}

	private static void Write(Stream file, byte[] rgba, int width, int height)
	{
		file.Write(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A });
		var header = new byte[13];
		BigEndian(header, 0, (uint)width);
		BigEndian(header, 4, (uint)height);
		header[8] = 8;  // bits a channel
		header[9] = 6;  // RGBA
		Chunk(file, "IHDR", header);
		using var packed = new MemoryStream();
		using (var deflate = new ZLibStream(packed, CompressionLevel.Optimal, leaveOpen: true))
		{
			for (int y = 0; y < height; y++)
			{
				deflate.WriteByte(0);
				deflate.Write(rgba, y * width * 4, width * 4);
			}
		}
		Chunk(file, "IDAT", packed.ToArray());
		Chunk(file, "IEND", Array.Empty<byte>());
	}

	private static void Chunk(Stream file, string type, byte[] data)
	{
		var length = new byte[4];
		BigEndian(length, 0, (uint)data.Length);
		file.Write(length);
		byte[] name = Encoding.ASCII.GetBytes(type);
		file.Write(name);
		file.Write(data);
		uint crc = Crc(Crc(0xFFFFFFFFu, name), data) ^ 0xFFFFFFFFu;
		var sum = new byte[4];
		BigEndian(sum, 0, crc);
		file.Write(sum);
	}

	private static uint Crc(uint crc, byte[] data)
	{
		foreach (byte b in data)
		{
			crc ^= b;
			for (int k = 0; k < 8; k++)
			{
				crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
			}
		}
		return crc;
	}

	private static void BigEndian(byte[] to, int at, uint value)
	{
		to[at] = (byte)(value >> 24);
		to[at + 1] = (byte)(value >> 16);
		to[at + 2] = (byte)(value >> 8);
		to[at + 3] = (byte)value;
	}
}
