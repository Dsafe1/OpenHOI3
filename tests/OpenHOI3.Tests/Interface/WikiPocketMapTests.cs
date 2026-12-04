using System.Collections.Generic;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// An encirclement's small maps (<c>docs/mechanics/wiki.md</c>, section 5): the view about its land, each province's role,
/// and the picture painted from a raster made by hand.
/// </summary>
public class WikiPocketMapTests
{
	private static CProvinceShape Box(int minX, int minY, int maxX, int maxY) => new(minX, minY, maxX, maxY, (maxX - minX + 1) * (maxY - minY + 1));

	[Fact]
	public void A_pocket_of_one_small_province_is_shown_with_its_neighbours_at_the_least_size_and_three_by_two()
	{
		var shapes = new[] { default, Box(500, 200, 509, 209) };
		CWikiMapView view = CWikiMapPainter.View(shapes, new[] { 1 }, 2000, 800);
		Assert.Equal((CWikiMapPainter.MinWidth, CWikiMapPainter.MinHeight), (view.Width, view.Height));
		// About the province's centre.
		Assert.True(view.X < 500 && view.X + view.Width > 510 && view.Y < 200 && view.Y + view.Height > 210);
		Assert.InRange(view.X + view.Width / 2, 503, 506);
	}

	[Fact]
	public void A_large_pocket_is_widened_on_each_side_made_three_by_two_and_kept_inside_the_map()
	{
		// 100 by 40 pixels: 200 by 80 with its margins, then 200 by 133.
		var shapes = new[] { default, Box(1000, 300, 1049, 339), Box(1050, 300, 1099, 339) };
		CWikiMapView view = CWikiMapPainter.View(shapes, new[] { 1, 2 }, 3000, 1000);
		Assert.Equal((200, 133), (view.Width, view.Height));
		Assert.Equal((950, 254), (view.X, view.Y));

		// At the map's southern edge: moved north to stay on it, not cut.
		var south = new[] { default, Box(1000, 0, 1099, 39) };
		CWikiMapView kept = CWikiMapPainter.View(south, new[] { 1 }, 3000, 1000);
		Assert.Equal(0, kept.Y);
		Assert.Equal(133, kept.Height);
	}

	[Fact]
	public void Two_sides_counters_coloured_near_alike_are_drawn_in_their_roles_shades()
	{
		// The United States' olive and Italy's green, 150 apart: too near. Germany's grey and the Soviet Union's red are not.
		Assert.True(CWikiPocketMap.CloseColours(CWikiMapShade.Colour(0x6b, 0x8e, 0x23), CWikiMapShade.Colour(0x74, 0xc3, 0x65)));
		Assert.False(CWikiPocketMap.CloseColours(CWikiMapShade.Colour(0x4d, 0x5d, 0x53), CWikiMapShade.Colour(0x7d, 0x0d, 0x18)));
	}

	[Fact]
	public void A_province_is_the_pockets_its_holders_side_or_another()
	{
		var sides = new Dictionary<string, int> { ["GER"] = 1, ["HUN"] = 1, ["SOV"] = 2, ["MON"] = 2 };
		Assert.Equal(EWikiMapRole.Encircled, CWikiPocketMap.Role(true, "GER", "SOV", "GER", sides));
		Assert.Equal(EWikiMapRole.EncirclerSide, CWikiPocketMap.Role(false, "GER", "SOV", "GER", sides));
		Assert.Equal(EWikiMapRole.EncirclerSide, CWikiPocketMap.Role(false, "HUN", "SOV", "GER", sides));
		Assert.Equal(EWikiMapRole.TrappedSide, CWikiPocketMap.Role(false, "MON", "SOV", "GER", sides));
		Assert.Equal(EWikiMapRole.Other, CWikiPocketMap.Role(false, "SWE", "SOV", "GER", sides));
		Assert.Equal(EWikiMapRole.Other, CWikiPocketMap.Role(false, "", "SOV", "GER", sides));
		// With no war known, the two countries alone.
		Assert.Equal(EWikiMapRole.Other, CWikiPocketMap.Role(false, "HUN", "SOV", "GER", new Dictionary<string, int>()));
	}

	/// <summary>
	/// A raster four pixels wide and three high, north at the top of this picture:
	///
	///     y=2   1 1 2 3
	///     y=1   1 1 2 3
	///     y=0   4 4 4 4
	///
	/// 1 the pocket, 2 the encircler's, 3 the encircler's too, 4 sea.
	/// </summary>
	private static int At(int x, int y) => y < 0 || y > 2 ? 0 : y == 0 ? 4 : x <= 1 ? 1 : x == 2 ? 2 : 3;

	[Fact]
	public void The_picture_is_north_at_the_top_each_province_its_shade_and_lines_where_provinces_meet()
	{
		var frame = new CWikiMapFrame();
		frame.Roles[1] = EWikiMapRole.Encircled;
		frame.Roles[2] = EWikiMapRole.EncirclerSide;
		frame.Roles[3] = EWikiMapRole.EncirclerSide;
		frame.Roles[4] = EWikiMapRole.Sea;
		frame.Controllers[1] = "SOV";
		frame.Controllers[2] = "GER";
		frame.Controllers[3] = "GER";
		byte[] pixels = CWikiMapPainter.Paint(At, frame, new CWikiMapView(0, 0, 4, 3), 4, 3);
		(byte, byte, byte) Pixel(int x, int y) => (pixels[(y * 4 + x) * 4], pixels[(y * 4 + x) * 4 + 1], pixels[(y * 4 + x) * 4 + 2]);
		(byte, byte, byte) Dark((byte R, byte G, byte B) c, double keep) => ((byte)(c.R * keep), (byte)(c.G * keep), (byte)(c.B * keep));

		// The top row is the north's: the pocket, its edge with the encircler's land a strong line.
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Encircled), Pixel(0, 0));
		Assert.Equal(Dark(CWikiMapPainter.Colour(EWikiMapRole.Encircled), CWikiMapPainter.StrongLine), Pixel(1, 0));
		// Two provinces of one holder: a thin line.
		Assert.Equal(Dark(CWikiMapPainter.Colour(EWikiMapRole.EncirclerSide), CWikiMapPainter.ThinLine), Pixel(2, 0));
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.EncirclerSide), Pixel(3, 0));
		// The coast: a strong line on the land's side; the sea's bottom row is sea.
		Assert.Equal(Dark(CWikiMapPainter.Colour(EWikiMapRole.Encircled), CWikiMapPainter.StrongLine), Pixel(0, 1));
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Sea), Pixel(0, 2));
		Assert.Equal(255, pixels[3]);

		// Twice the size: each pixel of the raster two of the picture, the lines still one wide.
		byte[] large = CWikiMapPainter.Paint(At, frame, new CWikiMapView(0, 0, 4, 3), 8, 6);
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Encircled).Item1, large[(0 * 8 + 2) * 4]);
		Assert.Equal(Dark(CWikiMapPainter.Colour(EWikiMapRole.Encircled), CWikiMapPainter.StrongLine).Item1, large[(0 * 8 + 3) * 4]);
	}
}
