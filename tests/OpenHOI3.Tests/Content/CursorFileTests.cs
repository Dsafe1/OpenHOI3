using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Cursors;
using OpenHOI3.Content.Mods;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Tests.Content;

/// <summary>A cursor file read as Windows reads it, against <c>docs/mechanics/cursors.md</c>, section 1. Bytes made here.</summary>
public class CursorFileTests
{
	/// <summary>A cursor file of one picture: its directory, then a bitmap header, a palette, its colours bottom up and its mask.</summary>
	private static byte[] Cur(int width, int height, int bits, int hotX, int hotY, byte[] colours, byte[] mask, byte[]? palette = null)
	{
		var image = new MemoryStream();
		var w = new BinaryWriter(image);
		w.Write(40); w.Write(width); w.Write(height * 2); w.Write((short)1); w.Write((short)bits); w.Write(0);
		w.Write(colours.Length + mask.Length); w.Write(0); w.Write(0); w.Write(palette is null ? 0 : palette.Length / 4); w.Write(0);
		if (palette is not null)
		{
			w.Write(palette);
		}
		w.Write(colours);
		w.Write(mask);
		byte[] picture = image.ToArray();
		var file = new MemoryStream();
		var f = new BinaryWriter(file);
		f.Write((short)0); f.Write((short)2); f.Write((short)1);
		f.Write((byte)width); f.Write((byte)height); f.Write((byte)0); f.Write((byte)0);
		f.Write((short)hotX); f.Write((short)hotY); f.Write(picture.Length); f.Write(6 + 16);
		f.Write(picture);
		return file.ToArray();
	}

	private static byte[] Chunk(string id, byte[] body)
	{
		var stream = new MemoryStream();
		var w = new BinaryWriter(stream);
		w.Write(Encoding.ASCII.GetBytes(id));
		w.Write(body.Length);
		w.Write(body);
		if (body.Length % 2 == 1)
		{
			w.Write((byte)0);
		}
		return stream.ToArray();
	}

	private static byte[] Ints(params int[] values)
	{
		var stream = new MemoryStream();
		var w = new BinaryWriter(stream);
		foreach (int value in values)
		{
			w.Write(value);
		}
		return stream.ToArray();
	}

	private static byte[] Concat(params byte[][] parts)
	{
		var all = new List<byte>();
		foreach (byte[] part in parts)
		{
			all.AddRange(part);
		}
		return all.ToArray();
	}

	/// <summary>Two by two, 32 bits: the top row last in the file; a one-pixel-a-row mask padded to four bytes.</summary>
	private static byte[] TwoByTwo(byte alpha) => Cur(2, 2, 32, 1, 0,
		new byte[]
		{
			// bottom row: blue, then green (BGRA)
			255, 0, 0, alpha, 0, 255, 0, alpha,
			// top row: red, then white
			0, 0, 255, alpha, 255, 255, 255, alpha,
		},
		// The mask, bottom row first: the bottom right clear.
		new byte[] { 0x40, 0, 0, 0, 0x00, 0, 0, 0 });

	[Fact]
	public void A_32_bit_cursor_is_read_top_down_by_its_alpha_with_its_hotspot()
	{
		var problems = new List<string>();
		CCursorImage image = CCursorFile.Read(TwoByTwo(200), problems.Add)!;
		Assert.Empty(problems);
		CCursorFrame frame = Assert.Single(image.Frames);
		Assert.Equal((2, 2, 1, 0), (frame.Width, frame.Height, frame.HotX, frame.HotY));
		Assert.Equal(new byte[] { 255, 0, 0, 200, 255, 255, 255, 200, 0, 0, 255, 200, 0, 255, 0, 200 }, frame.Rgba);
		Assert.False(image.IsAnimated);
	}

	[Fact]
	public void A_32_bit_cursor_with_no_alpha_goes_by_its_mask()
	{
		CCursorFrame frame = CCursorFile.Read(TwoByTwo(0), _ => { })!.Frames[0];
		// The bottom right is clear, the rest solid - top left, top right, bottom left, bottom right.
		Assert.Equal(new byte[] { 255, 255, 255, 0 }, new[] { frame.Rgba[3], frame.Rgba[7], frame.Rgba[11], frame.Rgba[15] });
	}

	[Fact]
	public void A_one_bit_cursor_takes_its_palette_and_its_mask()
	{
		// Black and white; the top row white then black, the bottom row black then white; the top left clear.
		byte[] file = Cur(2, 2, 1, 0, 0,
			new byte[] { 0x40, 0, 0, 0, 0x80, 0, 0, 0 },
			new byte[] { 0x00, 0, 0, 0, 0x80, 0, 0, 0 },
			new byte[] { 0, 0, 0, 0, 255, 255, 255, 0 });
		CCursorFrame frame = CCursorFile.Read(file, _ => { })!.Frames[0];
		Assert.Equal(new byte[] { 255, 255, 255, 0, 0, 0, 0, 255, 0, 0, 0, 255, 255, 255, 255, 255 }, frame.Rgba);
	}

	[Fact]
	public void An_animated_cursor_steps_by_its_rates_in_its_order()
	{
		byte[] frame = TwoByTwo(255);
		byte[] header = Ints(36, 2, 3, 0, 0, 0, 0, 10, 3);
		byte[] list = Concat(Encoding.ASCII.GetBytes("fram"), Chunk("icon", frame), Chunk("icon", frame));
		byte[] body = Concat(Encoding.ASCII.GetBytes("ACON"), Chunk("anih", header), Chunk("rate", Ints(5, 50, 7)),
			Chunk("seq ", Ints(0, 1, 0)), Chunk("LIST", list));
		byte[] file = Concat(Encoding.ASCII.GetBytes("RIFF"), Ints(body.Length), body);

		var problems = new List<string>();
		CCursorImage image = CCursorFile.Read(file, problems.Add)!;
		Assert.Empty(problems);
		Assert.Equal(2, image.Frames.Count);
		Assert.Equal(new[] { new CCursorStep(0, 5), new CCursorStep(1, 50), new CCursorStep(0, 7) }, image.Steps);
		Assert.True(image.IsAnimated);
		Assert.Equal(50 / 60.0, CCursorImage.Seconds(image.Steps[1]));
	}

	[Fact]
	public void An_animated_cursor_with_no_rate_or_order_shows_each_picture_at_the_headers_pace()
	{
		byte[] frame = TwoByTwo(255);
		byte[] body = Concat(Encoding.ASCII.GetBytes("ACON"), Chunk("anih", Ints(36, 2, 2, 0, 0, 0, 0, 8, 1)),
			Chunk("LIST", Concat(Encoding.ASCII.GetBytes("fram"), Chunk("icon", frame), Chunk("icon", frame))));
		CCursorImage image = CCursorFile.Read(Concat(Encoding.ASCII.GetBytes("RIFF"), Ints(body.Length), body), _ => { })!;
		Assert.Equal(new[] { new CCursorStep(0, 8), new CCursorStep(1, 8) }, image.Steps);
	}

	[Fact]
	public void What_is_no_cursor_is_said_and_read_as_none()
	{
		var problems = new List<string>();
		Assert.Null(CCursorFile.Read(new byte[] { 1, 2, 3, 4, 5, 6 }, problems.Add));
		Assert.Single(problems);
		Assert.Null(CCursorFile.Read(Array.Empty<byte>(), problems.Add));
	}

	[Fact]
	public void The_game_cursors_setting_is_read_and_written_and_on_with_no_file()
	{
		Assert.True(CEnhancedSettings.Default.GameCursors);
		CEnhancedSettings off = CEnhancedSettingsFile.Parse("game_cursors = no\n", "test", _ => { });
		Assert.False(off.GameCursors);
		Assert.Contains("game_cursors = no\n", CEnhancedSettingsFile.Write(off));
		Assert.Contains("game_cursors = yes\n", CEnhancedSettingsFile.Write(CEnhancedSettings.Default));
	}

	/// <summary>
	/// An install whose normal cursor has its hotspot at (1, 0), with a mod over it whose own, in gfx/openhoi/cursors, has
	/// it at (0, 1) - the mod an enhanced one or not.
	/// </summary>
	private static (CCursorImage? Normal, string Root) LoadWithMod(bool enhanced)
	{
		string root = Path.Combine(Path.GetTempPath(), "openhoi3-cursors-" + Guid.NewGuid().ToString("N"));
		void Write(string relative, byte[] bytes)
		{
			string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, bytes);
		}
		Directory.CreateDirectory(Path.Combine(root, "tfh", "common"));
		Directory.CreateDirectory(Path.Combine(root, "Documents"));
		Write("gfx/cursors/normal.cur", TwoByTwo(255));
		Write("tfh/mod/Look.mod", Encoding.ASCII.GetBytes("name = \"Look\"\npath = \"tfh/mod/Look\"\n"));
		Write("tfh/mod/Look/gfx/openhoi/cursors/normal.cur", Cur(2, 2, 32, 0, 1, new byte[16], new byte[8]));
		if (enhanced)
		{
			Write("tfh/mod/Look/common/openhoi_enhanced.txt", Array.Empty<byte>());
		}
		IReadOnlyList<CMod> mods = CModReader.Select(root, Path.Combine(root, "Documents"), new[] { "mod/Look.mod" }, _ => { });
		CCursorImage?[] cursors = CCursorFiles.Load(CDirectorySettings.At(root, mods, Path.Combine(root, "Documents")), _ => { });
		return (cursors[0], root);
	}

	/// <summary>
	/// A theme's folder stands before the mod's own, which stands for what it lacks, and <c>original</c> passes both by: each set's
	/// normal and busy cursors told by their hot spots - the install's (1, 0), the mod's (0, 1), the theme's (1, 1).
	/// </summary>
	[Theory]
	[InlineData("", 0, 1, 0, 1, 0)]
	[InlineData("gfx/openhoi/cursors/brass", 1, 1, 0, 1, 12)]
	[InlineData("gfx/openhoi/cursors/brass/", 1, 1, 0, 1, 12)]
	[InlineData("original", 1, 0, 1, 0, 0)]
	[InlineData("gfx/nowhere", 0, 1, 0, 1, 13)]
	public void A_themes_cursors_stand_before_the_mods_and_original_is_the_installs(string themed, int normalX, int normalY, int busyX, int busyY, int lacking)
	{
		string root = Path.Combine(Path.GetTempPath(), "openhoi3-cursors-" + Guid.NewGuid().ToString("N"));
		void Write(string relative, byte[] bytes)
		{
			string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, bytes);
		}
		try
		{
			Directory.CreateDirectory(Path.Combine(root, "tfh", "common"));
			Directory.CreateDirectory(Path.Combine(root, "Documents"));
			Write("tfh/mod/Look.mod", Encoding.ASCII.GetBytes("name = \"Look\"\npath = \"tfh/mod/Look\"\n"));
			Write("tfh/mod/Look/common/openhoi_enhanced.txt", Array.Empty<byte>());
			foreach (string name in new[] { "normal.cur", "busy.ani" })
			{
				Write("gfx/cursors/" + name, Cur(2, 2, 32, 1, 0, new byte[16], new byte[8]));
				Write("tfh/mod/Look/gfx/openhoi/cursors/" + name, Cur(2, 2, 32, 0, 1, new byte[16], new byte[8]));
			}
			Write("tfh/mod/Look/gfx/openhoi/cursors/brass/normal.cur", Cur(2, 2, 32, 1, 1, new byte[16], new byte[8]));
			IReadOnlyList<CMod> mods = CModReader.Select(root, Path.Combine(root, "Documents"), new[] { "mod/Look.mod" }, _ => { });
			var said = new List<string>();
			CCursorImage?[] cursors = CCursorFiles.Load(CDirectorySettings.At(root, mods, Path.Combine(root, "Documents")), said.Add, themed);
			Assert.Equal((normalX, normalY), (cursors[(int)ECursor.Normal]!.Frames[0].HotX, cursors[(int)ECursor.Normal]!.Frames[0].HotY));
			Assert.Equal((busyX, busyY), (cursors[(int)ECursor.Busy]!.Frames[0].HotX, cursors[(int)ECursor.Busy]!.Frames[0].HotY));
			Assert.Equal(lacking, said.FindAll(line => line.Contains("of the theme")).Count);
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}

	[Fact]
	public void An_enhanced_mods_own_cursor_stands_for_the_installs_and_a_faithful_mods_is_not_read()
	{
		(CCursorImage? own, string first) = LoadWithMod(enhanced: true);
		(CCursorImage? install, string second) = LoadWithMod(enhanced: false);
		try
		{
			Assert.Equal((0, 1), (own!.Frames[0].HotX, own.Frames[0].HotY));
			Assert.Equal((1, 0), (install!.Frames[0].HotX, install.Frames[0].HotY));
		}
		finally
		{
			Directory.Delete(first, recursive: true);
			Directory.Delete(second, recursive: true);
		}
	}
}
