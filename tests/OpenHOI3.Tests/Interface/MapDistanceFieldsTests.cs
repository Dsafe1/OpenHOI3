using System;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>The distance fields an enhanced mod's map look draws its borders from (<c>docs/mechanics/mapdraw.md</c>, section 9).</summary>
public class MapDistanceFieldsTests
{
	// 12 x 3: provinces 1 and 2 (land, columns 0-3 and 4-7), then 3 (land, column 8), then 4 (sea, columns 9-11).
	private static CMapDistanceFields Fields()
	{
		const int W = 12;
		var raster = new ushort[W * 3];
		for (int y = 0; y < 3; y++)
		{
			for (int x = 0; x < W; x++)
			{
				raster[y * W + x] = (ushort)(x < 4 ? 1 : x < 8 ? 2 : x < 9 ? 3 : 4);
			}
		}
		return new CMapDistanceFields(W, 3, raster, 5, id => id != 4);
	}

	private static byte At(CMapDistanceFields fields, int x, int y, int channel) => Bytes(fields)[(y * fields.Width + x) * 4 + channel];

	private static byte[] Bytes(CMapDistanceFields fields)
	{
		var bytes = new byte[fields.Width * fields.Height * 4];
		fields.Write(0, bytes);
		return bytes;
	}

	[Fact]
	public void A_province_border_is_half_a_pixel_from_the_pixels_beside_it()
	{
		CMapDistanceFields fields = Fields();
		Assert.Equal(16, At(fields, 3, 1, 1));
		Assert.Equal(16, At(fields, 4, 1, 1));
		Assert.Equal(80, At(fields, 1, 1, 1));
		// a province's class differs from its neighbours', and the sea has none
		Assert.NotEqual(At(fields, 3, 1, 3) & 0x0F, At(fields, 4, 1, 3) & 0x0F);
		Assert.NotEqual(0, At(fields, 0, 1, 3) & 0x0F);
		Assert.Equal(0, At(fields, 10, 1, 3));
	}

	[Fact]
	public void The_coast_is_measured_on_both_sides()
	{
		CMapDistanceFields fields = Fields();
		float Coast(int x) => CMapDistanceFields.DecodeSigned(At(fields, x, 1, 2));
		// more than nought on land, less at sea, growing away from the shore on either side
		Assert.True(Coast(7) > 0 && Coast(10) < 0);
		Assert.True(Coast(0) > Coast(4) && Coast(4) > Coast(7));
		Assert.True(Coast(11) < Coast(10) && Coast(10) < Coast(9));
		// the shore lies between the last land and the first sea
		Assert.InRange(Coast(8) + Coast(9), -0.6f, 0.6f);
		Assert.Equal(-3f, CMapDistanceFields.DecodeSigned(CMapDistanceFields.EncodeSigned(-3f)), 0.2f);
	}

	[Fact]
	public void An_island_of_a_pixel_is_kept()
	{
		const int W = 9;
		var raster = new ushort[W * W];
		Array.Fill(raster, (ushort)2);
		raster[4 * W + 4] = 1;
		var fields = new CMapDistanceFields(W, W, raster, 3, id => id == 1);
		Assert.True(CMapDistanceFields.DecodeSigned(At(fields, 4, 4, 2)) > 0.4f);
		Assert.True(CMapDistanceFields.DecodeSigned(At(fields, 2, 4, 2)) < 0f);
	}

	[Fact]
	public void A_border_runs_only_between_two_colours_of_land()
	{
		CMapDistanceFields fields = Fields();
		// provinces 1 and 2 one colour, 3 another: the border is between columns 7 and 8, not 3 and 4, nor at the coast
		fields.SetColours(new uint[] { 0, 0xFF0000, 0xFF0000, 0x00FF00, 0x0000FF });
		Assert.Equal(0.5f, CMapDistanceFields.Decode(At(fields, 7, 1, 0)), 0.1f);
		Assert.Equal(0.5f, CMapDistanceFields.Decode(At(fields, 8, 1, 0)), 0.1f);
		Assert.Equal(4.5f, CMapDistanceFields.Decode(At(fields, 3, 1, 0)), 0.1f);
		Assert.Equal(At(fields, 3, 1, 3) >> 4, At(fields, 4, 1, 3) >> 4);
		Assert.NotEqual(At(fields, 7, 1, 3) >> 4, At(fields, 8, 1, 3) >> 4);
		Assert.Equal(0, At(fields, 10, 1, 3) >> 4);
		// the provinces' classes are kept
		Assert.NotEqual(At(fields, 3, 1, 3) & 0x0F, At(fields, 4, 1, 3) & 0x0F);
		// and a change of colour moves the border
		fields.SetColours(new uint[] { 0, 0xFF0000, 0x00FF00, 0x00FF00, 0x0000FF });
		Assert.Equal(0.5f, CMapDistanceFields.Decode(At(fields, 3, 1, 0)), 0.1f);
		Assert.Equal(4.5f, CMapDistanceFields.Decode(At(fields, 8, 1, 0)), 0.1f);
	}

	[Fact]
	public void The_colours_part_kept_is_put_back_as_it_was()
	{
		CMapDistanceFields fields = Fields();
		var first = new uint[] { 0, 0xFF0000, 0xFF0000, 0x00FF00, 0x0000FF };
		fields.SetColours(first);
		byte[] made = Bytes(fields);
		CMapKeptColours kept = fields.KeepColours();
		fields.SetColours(new uint[] { 0, 0xFF0000, 0x00FF00, 0x00FF00, 0x0000FF });
		Assert.NotEqual(made, Bytes(fields));
		fields.PutBackColours(kept);
		Assert.Equal(made, Bytes(fields));
	}

	[Fact]
	public void A_distance_is_kept_finely_near_a_border()
	{
		Assert.Equal(0.5f, CMapDistanceFields.Decode(CMapDistanceFields.Encode(0.5f)), 0.1f);
		Assert.Equal(CMapDistanceFields.Reach, CMapDistanceFields.Decode(CMapDistanceFields.Encode(1000f)));
	}

	/// <summary>A map of several squares across, of provinces of seven pixels by five, some of them sea.</summary>
	private static (CMapDistanceFields Fields, int Provinces) Large()
	{
		const int W = 300, H = 200;
		var raster = new ushort[W * H];
		for (int y = 0; y < H; y++)
		{
			for (int x = 0; x < W; x++)
			{
				raster[y * W + x] = (ushort)(1 + y / 5 * (W / 7 + 1) + x / 7);
			}
		}
		int provinces = raster[^1] + 1;
		return (new CMapDistanceFields(W, H, raster, provinces, id => id % 11 != 3), provinces);
	}

	[Fact]
	public void A_province_changing_hands_leaves_what_making_it_all_again_would()
	{
		(CMapDistanceFields followed, int provinces) = Large();
		var colours = new uint[provinces];
		for (int id = 1; id < provinces; id++)
		{
			colours[id] = (uint)(1 + id / 400);
		}
		followed.SetColours(colours);
		foreach (int taken in new[] { 5, 700, 701, provinces - 1 })
		{
			colours[taken] = colours[taken] == 2u ? 3u : 2u;
			followed.SetColours(colours);
			CMapDistanceFields anew = Large().Fields;
			anew.SetColours(colours);
			Assert.Equal(Bytes(anew), Bytes(followed));
		}
	}

	[Fact]
	public void Rows_are_written_the_same_a_few_at_a_time()
	{
		CMapDistanceFields fields = Large().Fields;
		byte[] whole = Bytes(fields);
		int row = fields.Width * 4;
		for (int top = 0; top < fields.Height; top += 33)
		{
			var some = new byte[Math.Min(33, fields.Height - top) * row];
			fields.Write(top, some);
			Assert.Equal(whole.AsSpan(top * row, some.Length).ToArray(), some);
		}
	}
}
