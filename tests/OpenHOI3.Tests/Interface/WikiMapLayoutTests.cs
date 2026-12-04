using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Notes;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The Wiki's map pictures laid out one a section and made cheaper (<c>docs/mechanics/wiki.md</c>, section 5a): a strip's
/// layout carried to a saved page as a gallery and to a player's copy; the province raster cut by marking ids; and the
/// factions' wash filled at a picture's own size.
/// </summary>
public class WikiMapLayoutTests
{
	[Fact]
	public void A_raster_lists_each_province_once_ascending_however_high_its_id()
	{
		// Ids past the first mark array's 4096, and a repeated pattern: what a sorted set gave.
		int[,] ids = { { 5000, 3, 3, 0 }, { 12, 5000, 70000, 3 } };
		CWikiMapRaster raster = CWikiMapRaster.Of((x, y) => ids[1 - y, x], new CWikiMapView(0, 0, 4, 2));
		Assert.Equal(new[] { 0, 3, 12, 5000, 70000 }, raster.Provinces);
		// The first row is the view's northern edge.
		Assert.Equal(new[] { 5000, 3, 3, 0, 12, 5000, 70000, 3 }, raster.Ids);
		Assert.Equal(70000 / CWikiMapRaster.PaletteWidth + 1, raster.PaletteRows);
		// A negative id, which no map gives, is still listed first.
		Assert.Equal(new[] { -1, 2 }, CWikiMapRaster.Of((x, _) => x == 0 ? -1 : 2, new CWikiMapView(0, 0, 2, 1)).Provinces);
	}

	/// <summary>A colouring of a page's own colours: province 1 red, 2 blue; 3 the sea.</summary>
	private static CWikiMapColouring Colouring()
	{
		var fills = new CWikiMapFills();
		fills.Shades[1] = CWikiMapShade.Colour(200, 0, 0);
		fills.Shades[2] = CWikiMapShade.Colour(0, 0, 100);
		return CWikiMapColouring.Of(new CWikiMapLayer[] { fills });
	}

	[Fact]
	public void The_wash_is_filled_at_the_pictures_size_each_pixel_the_mean_of_its_samples()
	{
		// Four texels wide, two high: 1 1 2 2 over 1 3 3 2.
		int[,] ids = { { 1, 1, 2, 2 }, { 1, 3, 3, 2 } };
		CWikiMapRaster raster = CWikiMapRaster.Of((x, y) => ids[1 - y, x], new CWikiMapView(0, 0, 4, 2));
		(byte, byte, byte, byte) sea = (10, 20, 30, 100);
		// At the view's own size, a pixel a texel: each its province's colour, the land at its alpha, the sea the sea's.
		byte[] whole = CWikiMapWashFill.Fill(raster, id => id == 3, Colouring(), 0, 0, 4, 2, 4, 2, 200, sea);
		Assert.Equal(new byte[] { 200, 0, 0, 200 }, whole[0..4]);
		Assert.Equal(new byte[] { 0, 0, 100, 200 }, whole[8..12]);
		Assert.Equal(new byte[] { 10, 20, 30, 100 }, whole[20..24]);
		// Halved, two pixels a texel's two: the left pixel samples 1, 1 over 1, 3 - three of land and one of sea, by alpha.
		byte[] half = CWikiMapWashFill.Fill(raster, id => id == 3, Colouring(), 0, 0, 4, 2, 2, 1, 200, sea);
		Assert.Equal(8, half.Length);
		int alphas = 3 * 200 + 100;
		Assert.Equal((byte)((3 * 200 * 200 + 10 * 100) / alphas), half[0]);
		Assert.Equal((byte)(20 * 100 / alphas), half[1]);
		Assert.Equal((byte)(alphas / 4), half[3]);
		// A picture showing more than the view: off it, nothing.
		byte[] wider = CWikiMapWashFill.Fill(raster, id => id == 3, Colouring(), -4, 0, 8, 2, 2, 1, 200, sea);
		Assert.Equal(new byte[] { 0, 0, 0, 0 }, wider[0..4]);
		Assert.NotEqual(0, wider[7]);
	}

	private static CWikiMapStrip Strip(int frames, EWikiMapLayout layout)
	{
		var scene = new CWikiMapScene { View = new CWikiMapView(0, 0, 30, 20) };
		for (int i = 0; i < frames; i++)
		{
			scene.Moments.Add(new CWikiMapMoment { Caption = $"Moment {i + 1}", Name = $"Step {i + 1}" });
		}
		return CWikiMapStrip.Of(scene, layout);
	}

	private static string Html(CWikiMapStrip strip, out int painted)
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.War, "5"), "A war");
		var section = new CWikiSection("The fronts");
		section.Blocks.Add(new CWikiBlock { MapStrip = strip });
		page.Sections.Add(section);
		int count = 0;
		string html = new CWikiHtml(new CWikiWords(key => key), _ => null, (_, _) =>
		{
			count++;
			return new byte[] { 1 };
		}).Write(page, "1 January 1944");
		painted = count;
		return html;
	}

	[Fact]
	public void A_saved_page_keeps_every_moment_of_a_slider_or_switch_as_a_gallery()
	{
		// Four moments stepped by a slider in the window: four stills, two a row.
		string fronts = Html(Strip(4, EWikiMapLayout.Slider), out int painted);
		Assert.Equal(4, painted);
		Assert.Contains("<div class=\"maps gallery\">", fronts);
		Assert.Equal(4, fronts.Split("<figure>").Length - 1);
		Assert.Contains("<figcaption>Moment 4</figcaption>", fronts);
		// Three - a campaign's, a pocket's - three a row.
		Assert.Contains("<div class=\"maps gallery gallery-3\">", Html(Strip(3, EWikiMapLayout.Row), out _));
		// One alone stays a large picture.
		Assert.Contains("<div class=\"maps\">", Html(Strip(1, EWikiMapLayout.Column), out _));
		Assert.Contains(".maps.gallery figure{", fronts);
	}

	[Fact]
	public void A_players_copy_of_a_map_is_laid_out_as_on_its_page()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Campaign, "12"), "A campaign");
		var section = new CWikiSection("Course");
		CWikiMapStrip strip = Strip(3, EWikiMapLayout.Slider);
		section.Blocks.Add(new CWikiBlock { MapStrip = strip });
		page.Sections.Add(section);
		CWikiMapStrip copy = CWikiTemplates.MapOf(page, EWikiMapMode.Political)!;
		Assert.Equal(EWikiMapLayout.Slider, copy.Layout);
		Assert.Equal(EWikiMapMode.Political, copy.Mode);
		Assert.Equal(strip.Frames, copy.Frames);
		// A strip made with no layout named is a column, as before.
		Assert.Equal(EWikiMapLayout.Column, CWikiMapStrip.Of(new CWikiMapScene()).Layout);
	}
}
