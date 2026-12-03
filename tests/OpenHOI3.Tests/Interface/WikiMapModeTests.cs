using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A map scene's modes (<c>docs/mechanics/wiki.md</c>, section 5a): the holder, side and role each province carries, the
/// colours each mode gives it, the lines the same in every mode, and the raster cut for the window's shader.
/// </summary>
public class WikiMapModeTests
{
	/// <summary>
	/// Six pixels by two, north at the top: 9 sea; 1 the pocket, held by the trapped SOV; 2 the trapped side's, SOV's;
	/// 3 the encircler's GER; 4 an ally of GER's, HUN; 5 a neutral's, SWE; 6 nobody's.
	/// </summary>
	private static readonly string[] Grid =
	{
		"112349",
		"122356",
	};

	private static int At(int x, int y) => x < 0 || x >= 6 || y < 0 || y >= 2 ? 0 : Grid[1 - y][x] - '0';

	private static readonly Dictionary<int, string> Holders = new() { [1] = "SOV", [2] = "SOV", [3] = "GER", [4] = "HUN", [5] = "SWE", [6] = "" };

	/// <summary>The war's sides: GER and HUN on 1, SOV on 2; SWE in none.</summary>
	private static readonly Dictionary<string, int> WarSides = new() { ["GER"] = 1, ["HUN"] = 1, ["SOV"] = 2 };

	private static CWikiMapScene Scene()
	{
		var scene = new CWikiMapScene { View = new CWikiMapView(0, 0, 6, 2) };
		CWikiMapMoment moment = CWikiPocketMap.Moment("As it formed", 100, new[] { 1, 2, 3, 4, 5, 6, 9 }, id => id == 9, id => Holders[id],
			(id, holder) => CWikiPocketMap.Role(id == 1, holder, "SOV", "GER", WarSides), holder => CWikiPocketMap.Side(holder, "SOV", "GER", WarSides));
		scene.Moments.Add(moment);
		scene.Countries["SOV"] = CWikiMapShade.Colour(200, 20, 20);
		scene.Countries["GER"] = CWikiMapShade.Colour(80, 80, 80);
		scene.Countries["HUN"] = CWikiMapShade.Colour(100, 140, 60);
		scene.Countries["SWE"] = CWikiMapShade.Colour(40, 90, 200);
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Encircled), "Encircled"));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.EncirclerSide), "Germany and allies"));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), "Others"));
		return scene;
	}

	private static CWikiMapColouring Colouring(EWikiMapMode mode)
	{
		CWikiMapScene scene = Scene();
		return CWikiMapColouring.Of(scene, scene.Moments[0], mode);
	}

	[Fact]
	public void A_pockets_side_is_the_encirclers_first_then_the_trapped_countrys_and_none_for_others()
	{
		Assert.Equal(CWikiPocketMap.EncirclerSide, CWikiPocketMap.Side("GER", "SOV", "GER", WarSides));
		Assert.Equal(CWikiPocketMap.EncirclerSide, CWikiPocketMap.Side("HUN", "SOV", "GER", WarSides));
		Assert.Equal(CWikiPocketMap.TrappedSide, CWikiPocketMap.Side("SOV", "SOV", "GER", WarSides));
		Assert.Equal(0, CWikiPocketMap.Side("SWE", "SOV", "GER", WarSides));
		Assert.Equal(0, CWikiPocketMap.Side("", "SOV", "GER", WarSides));
		// Outside a war, the two countries alone have sides.
		var none = new Dictionary<string, int>();
		Assert.Equal(CWikiPocketMap.EncirclerSide, CWikiPocketMap.Side("GER", "SOV", "GER", none));
		Assert.Equal(0, CWikiPocketMap.Side("HUN", "SOV", "GER", none));
		// The roles follow the sides, the pocket's land first.
		Assert.Equal(EWikiMapRole.Encircled, CWikiPocketMap.Role(true, "SOV", "SOV", "GER", WarSides));
		Assert.Equal(EWikiMapRole.EncirclerSide, CWikiPocketMap.Role(false, "HUN", "SOV", "GER", WarSides));
		Assert.Equal(EWikiMapRole.TrappedSide, CWikiPocketMap.Role(false, "SOV", "SOV", "GER", WarSides));
		Assert.Equal(EWikiMapRole.Other, CWikiPocketMap.Role(false, "SWE", "SOV", "GER", WarSides));
	}

	[Fact]
	public void Each_land_province_carries_its_holder_its_side_and_its_role()
	{
		CWikiMapColouring c = Colouring(EWikiMapMode.Roles);
		Assert.Equal(("SOV", 2, EWikiMapRole.Encircled), (c.Holder(1), c.Side(1), c.Shade(1).Role));
		Assert.Equal(("SOV", 2, EWikiMapRole.TrappedSide), (c.Holder(2), c.Side(2), c.Shade(2).Role));
		Assert.Equal(("GER", 1, EWikiMapRole.EncirclerSide), (c.Holder(3), c.Side(3), c.Shade(3).Role));
		Assert.Equal(("HUN", 1, EWikiMapRole.EncirclerSide), (c.Holder(4), c.Side(4), c.Shade(4).Role));
		Assert.Equal(("SWE", 0, EWikiMapRole.Other), (c.Holder(5), c.Side(5), c.Shade(5).Role));
		Assert.Equal(("", 0, EWikiMapRole.Other), (c.Holder(6), c.Side(6), c.Shade(6).Role));
		Assert.Equal(("", 0, EWikiMapRole.Sea), (c.Holder(9), c.Side(9), c.Shade(9).Role));
		// Only a province on a side is named in the borders' sides.
		var borders = Scene().Moments[0].Layers.OfType<CWikiMapBorders>().Single();
		Assert.Equal(new[] { 1, 2, 3, 4 }, borders.Sides.Keys.OrderBy(id => id));
	}

	[Fact]
	public void The_roles_mode_gives_each_province_its_roles_shade()
	{
		CWikiMapColouring c = Colouring(EWikiMapMode.Roles);
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Encircled), c.Colour(1));
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.TrappedSide), c.Colour(2));
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.EncirclerSide), c.Colour(4));
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Other), c.Colour(5));
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Sea), c.Colour(9));
	}

	[Fact]
	public void The_political_mode_gives_land_its_holders_colour_and_unheld_land_the_political_maps_grey()
	{
		CWikiMapColouring c = Colouring(EWikiMapMode.Political);
		Assert.Equal(((byte)200, (byte)20, (byte)20), c.Colour(1));
		Assert.Equal(((byte)200, (byte)20, (byte)20), c.Colour(2));
		Assert.Equal(((byte)80, (byte)80, (byte)80), c.Colour(3));
		Assert.Equal(((byte)40, (byte)90, (byte)200), c.Colour(5));
		Assert.Equal(((byte)153, (byte)153, (byte)153), c.Colour(6));
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Sea), c.Colour(9));
	}

	[Fact]
	public void The_mixed_mode_keeps_the_pocket_red_and_fades_the_sides_land_less_than_others()
	{
		CWikiMapColouring c = Colouring(EWikiMapMode.Mixed);
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Encircled), c.Colour(1));
		// SOV's (200, 20, 20) faded 0.4 toward the others' 206: 200 + 6 * 0.4, 20 + 186 * 0.4.
		Assert.Equal(((byte)202, (byte)94, (byte)94), c.Colour(2));
		// SWE's (40, 90, 200) faded 0.75: 40 + 166 * 0.75 = 164.5, 90 + 116 * 0.75, 200 + 6 * 0.75 = 204.5, rounded to even.
		Assert.Equal(((byte)164, (byte)177, (byte)204), c.Colour(5));
		// Nobody's land fades the political map's grey: 153 + 53 * 0.75 = 192.75.
		Assert.Equal(((byte)193, (byte)193, (byte)193), c.Colour(6));
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Sea), c.Colour(9));
		// A colour of the page's own is kept, as the subject's shade is.
		Assert.True(CWikiMapColouring.KeepsShade(CWikiMapShade.Colour(1, 2, 3)));
		Assert.False(CWikiMapColouring.KeepsShade(CWikiMapShade.Of(EWikiMapRole.TrappedSide)));
	}

	[Fact]
	public void The_lines_are_the_same_in_every_mode()
	{
		CWikiMapColouring roles = Colouring(EWikiMapMode.Roles), political = Colouring(EWikiMapMode.Political), mixed = Colouring(EWikiMapMode.Mixed);
		int[] ids = { 1, 2, 3, 4, 5, 6, 9 };
		foreach (int a in ids)
		{
			foreach (int b in ids)
			{
				Assert.Equal(roles.Line(a, b), political.Line(a, b));
				Assert.Equal(roles.Line(a, b), mixed.Line(a, b));
			}
		}
		// The pocket's edge inside one holder's land is strong in the political mode too: the shades differ.
		Assert.Equal(2, political.Line(1, 2));
		Assert.Equal(2, roles.Line(3, 4));
	}

	[Fact]
	public void The_legend_in_a_mode_shows_the_shades_it_draws()
	{
		CWikiMapScene scene = Scene();
		Assert.Equal(3, scene.LegendIn(EWikiMapMode.Roles).Count());
		Assert.Empty(scene.LegendIn(EWikiMapMode.Political));
		Assert.Equal(new[] { "Encircled" }, scene.LegendIn(EWikiMapMode.Mixed).Select(e => e.Label));
	}

	[Fact]
	public void The_painter_paints_a_mode_and_the_roles_mode_as_before()
	{
		CWikiMapScene scene = Scene();
		CWikiMapMoment moment = scene.Moments[0];
		Assert.Equal(CWikiMapPainter.Paint(At, scene, moment, 12, 4), CWikiMapPainter.Paint(At, scene, moment, EWikiMapMode.Roles, 12, 4));
		byte[] political = CWikiMapPainter.Paint(At, scene, moment, EWikiMapMode.Political, 12, 4);
		// The top row's first pixel is the pocket's, held by SOV, with no line to its right.
		Assert.Equal(new byte[] { 200, 20, 20, 255 }, political[0..4]);
	}

	[Fact]
	public void The_raster_cuts_the_view_north_at_the_top_with_each_texels_lines_and_a_palette()
	{
		CWikiMapScene scene = Scene();
		CWikiMapRaster raster = CWikiMapRaster.Of(At, new CWikiMapView(1, 0, 4, 2));
		Assert.Equal(new[] { 1, 2, 3, 4, 2, 2, 3, 5 }, raster.Ids);
		Assert.Equal(new[] { 1, 2, 3, 4, 5 }, raster.Provinces);
		Assert.Equal(new byte[] { 1, 0, 2, 0 }, raster.IdBytes()[0..4]);

		CWikiMapColouring c = CWikiMapColouring.Of(scene, scene.Moments[0], EWikiMapMode.Political);
		byte[] lines = raster.Lines(c);
		// The pocket (1) and the trapped side's (2) east of it: strong; south of it the trapped side's again: strong.
		Assert.Equal(new byte[] { 2, 2 }, lines[0..2]);
		// 2 to 2 to its south: none; 2 to 3 east: strong.
		Assert.Equal(new byte[] { 2, 0 }, lines[2..4]);
		// The view's last column has no eastern line, the last row no southern one.
		Assert.Equal(0, lines[3 * 2]);
		Assert.Equal(0, lines[(4 + 1) * 2 + 1]);

		Assert.Equal(1, raster.PaletteRows);
		byte[] palette = raster.Palette(c);
		Assert.Equal(CWikiMapRaster.PaletteWidth * 4, palette.Length);
		Assert.Equal(new byte[] { 80, 80, 80, 255 }, palette[(3 * 4)..(3 * 4 + 4)]);
		// An id the view does not hold is left empty.
		Assert.Equal(new byte[] { 0, 0, 0, 0 }, palette[(6 * 4)..(6 * 4 + 4)]);
	}
}
