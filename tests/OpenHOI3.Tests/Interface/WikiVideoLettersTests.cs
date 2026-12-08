using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The armies' men lettered onto their land (<c>docs/mechanics/video.md</c>, section 4, <i>Lettered</i>): the land cut into
/// cells, a line fitted along its length as large as it is thick, turned no more than 60 degrees and hidden where it would
/// be too small; the figures rounded to three figures and held; and a line kept from frame to frame, gliding and fading.
/// </summary>
public sealed class WikiVideoLettersTests
{
	/// <summary>A view of so many texels whose province at each texel <paramref name="at"/> gives, rows from its northern edge.</summary>
	private static CWikiMapRaster Raster(int width, int height, Func<int, int, int> at) =>
		CWikiMapRaster.Of((x, y) => at(x, height - 1 - y), new CWikiMapView(0, 0, width, height));

	private static CWikiVideoLetterShape Shape(CWikiMapRaster raster, int rows, int province = 1)
	{
		var grid = new CWikiVideoLetterGrid(raster, rows: rows);
		return grid.Shapes(id => id == province ? 0 : -1, 1)[0];
	}

	[Fact]
	public void A_figure_is_rounded_to_three_figures_and_a_million_written_short()
	{
		Assert.Equal(1_240_000, CWikiVideoLetters.Rounded(1_237_512));
		Assert.Equal(870_000, CWikiVideoLetters.Rounded(869_551));
		Assert.Equal(51_500, CWikiVideoLetters.Rounded(51_479));
		Assert.Equal(999, CWikiVideoLetters.Rounded(999));
		Assert.Equal(1_000_000, CWikiVideoLetters.Rounded(999_600));
		Assert.Equal("870,000", CWikiVideoLetters.Figure(870_000));
		Assert.Equal("1.24M", CWikiVideoLetters.Figure(1_240_000));
		Assert.Equal("1.00M", CWikiVideoLetters.Figure(1_000_000));
		Assert.Equal("10.2M", CWikiVideoLetters.Figure(10_200_000));
		Assert.Equal("124M", CWikiVideoLetters.Figure(124_000_000));
	}

	[Fact]
	public void A_figure_is_held_until_the_men_move_most_of_a_unit_from_it()
	{
		// 1,240,000 shown: a unit of its third figure is 10,000, so it stands until the men are 7,500 from it.
		Assert.Equal(1_240_000, CWikiVideoLetters.Held(1_240_000, 1_246_000));
		Assert.Equal(1_240_000, CWikiVideoLetters.Held(1_240_000, 1_233_000));
		Assert.Equal(1_250_000, CWikiVideoLetters.Held(1_240_000, 1_248_000));
		// Men going up and down about a rounding do not flicker.
		long shown = 0;
		var seen = new HashSet<long>();
		foreach (long men in new long[] { 1_244_900, 1_245_100, 1_244_800, 1_245_300, 1_244_700 })
		{
			shown = CWikiVideoLetters.Held(shown, men);
			seen.Add(shown);
		}
		Assert.Equal(new long[] { 1_240_000 }, seen);
	}

	[Fact]
	public void A_band_of_land_is_lettered_level_along_it_as_high_as_it_is_thick()
	{
		// A band 21 texels high across a view of 200 by 100, a cell a texel.
		CWikiMapRaster raster = Raster(200, 100, (x, y) => y >= 40 && y <= 60 && x >= 10 && x < 190 ? 1 : 2);
		CWikiVideoLetterShape shape = Shape(raster, 100);
		Assert.Equal(0, shape.Axis, 1);
		CWikiVideoLetterFit fit = CWikiVideoLetterFitter.Best(shape, "1.24M", shape.Middle, most: 100)!;
		Assert.Equal(0, fit.Angle);
		// The capitals as high as the band less its margins: 21 over 1.24, within a sample.
		Assert.InRange(fit.Height, 20 / 1.24 - 1, 21 / 1.24);
		Assert.InRange(fit.Y, 48, 53);
		// The line's box inside the band.
		double length = CWikiVideoLetterFitter.Aspect("1.24M") * fit.Height * (1 + 2 * CWikiVideoLetterFitter.Pad);
		Assert.InRange(fit.X - length / 2, 10, 190);
		Assert.InRange(fit.X + length / 2, 10, 190);
		// Capped at the most it may be: the place nearest the middle kept.
		CWikiVideoLetterFit capped = CWikiVideoLetterFitter.Best(shape, "1.24M", shape.Middle, most: 8)!;
		Assert.Equal(8, capped.Height, 6);
		Assert.InRange(capped.X, 95, 105);
	}

	[Fact]
	public void A_band_running_up_at_30_degrees_is_lettered_along_it()
	{
		// A band some 24 texels thick rising to the right at 30 degrees, rows counting down.
		double t = Math.PI / 6;
		CWikiMapRaster raster = Raster(300, 200, (x, y) =>
		{
			double u = (x - 150) * Math.Cos(t) - (y - 100) * Math.Sin(t), v = (x - 150) * Math.Sin(t) + (y - 100) * Math.Cos(t);
			return Math.Abs(v) <= 12 && Math.Abs(u) <= 130 ? 1 : 2;
		});
		CWikiVideoLetterShape shape = Shape(raster, 200);
		Assert.Equal(30, shape.Axis, 0);
		CWikiVideoLetterFit fit = CWikiVideoLetterFitter.Best(shape, "870,000", shape.Middle, most: 100)!;
		Assert.Equal(30, fit.Angle, 0);
		Assert.InRange(fit.Height, 15, 25 / 1.24);
		// Level, it would be far smaller.
		CWikiVideoLetterFit level = CWikiVideoLetterFitter.Largest(shape, 0, CWikiVideoLetterFitter.Aspect("870,000"), shape.Middle, 100)!;
		Assert.True(level.Height < fit.Height / 2, $"level {level.Height}, along {fit.Height}");
	}

	[Fact]
	public void A_land_standing_upright_is_lettered_no_steeper_than_60_degrees()
	{
		// A tall thin strip: its axis is upright, the line turned 60 degrees at the most and never upside down.
		CWikiMapRaster raster = Raster(200, 200, (x, y) => x >= 80 && x < 120 && y >= 5 && y < 195 ? 1 : 2);
		CWikiVideoLetterShape shape = Shape(raster, 200);
		Assert.Equal(90, Math.Abs(shape.Axis), 1);
		CWikiVideoLetterFit fit = CWikiVideoLetterFitter.Best(shape, "1.24M", shape.Middle, most: 100)!;
		Assert.InRange(fit.Angle, -CWikiVideoLetterFitter.MostAngle, CWikiVideoLetterFitter.MostAngle);
		Assert.Equal(60, Math.Abs(fit.Angle));
	}

	[Fact]
	public void A_land_as_long_every_way_is_lettered_level_and_one_too_small_not_at_all()
	{
		CWikiMapRaster raster = Raster(200, 200, (x, y) => (x - 100) * (x - 100) + (y - 100) * (y - 100) <= 80 * 80 ? 1 : 2);
		CWikiVideoLetterFit fit = CWikiVideoLetterFitter.Best(Shape(raster, 200), "1.24M", (100, 100), most: 200)!;
		Assert.Equal(0, fit.Angle);
		// A province of 12 by 6 texels in a view 1,080 high: no line of 16 pixels fits, so none is lettered.
		CWikiMapRaster small = Raster(1920, 1080, (x, y) => x >= 900 && x < 912 && y >= 500 && y < 506 ? 1 : 2);
		var letters = new CWikiVideoLetters(small, 1, 1);
		Assert.Empty(letters.Next(new[] { Group(1, 900_000, 1) }));
		// Half as wide as a line of 900,000 at 16 pixels needs, but tall: none either.
		Assert.Equal(16, CWikiVideoLetters.LeastPixels);
	}

	private static CWikiVideoLetterGroup Group(int camp, long men, params int[] provinces) => new(camp, 0, men, provinces, (100, 120, 200));

	/// <summary>A view of 400 by 200 texels: provinces 1 to 4 its columns of 100, each the whole height.</summary>
	private static CWikiMapRaster Columns() => Raster(400, 200, (x, _) => 1 + x / 100);

	[Fact]
	public void A_line_is_kept_from_frame_to_frame_by_the_land_it_shares_and_glides_to_its_new_place()
	{
		var letters = new CWikiVideoLetters(Columns(), glide: 0.5, fade: 0.25, rows: 200);
		// The first frame's lines are whole at once: nothing came before them.
		CWikiVideoLettering first = Assert.Single(letters.Next(new[] { Group(1, 500_000, 1, 2) }));
		Assert.Equal(1, first.Alpha);
		Assert.Equal("500,000", first.Text);
		Assert.InRange(first.X, 90, 110);
		// The army's land moves east by a column: the same line, sharing province 2, its men up by less than most of a unit of
		// its figure, which stands. Its new place the one in its new land nearest its last - the line's western end at the
		// land's - and the line half way there.
		CWikiVideoLettering second = Assert.Single(letters.Next(new[] { Group(1, 500_600, 2, 3) }));
		Assert.Equal("500,000", second.Text);
		double half = CWikiVideoLetterFitter.Aspect(second.Text) * second.Height * (1 + 2 * CWikiVideoLetterFitter.Pad) / 2;
		Assert.Equal((first.X + 100 + half) / 2, second.X, 0);
		Assert.Equal(1, second.Alpha);
		// Another side's army on the same land is another line, faded in; the first army gone fades out where it was.
		List<CWikiVideoLettering> third = letters.Next(new[] { Group(2, 300_000, 2, 3) });
		Assert.Equal(2, third.Count);
		CWikiVideoLettering fading = third.Single(l => l.Text == "500,000"), coming = third.Single(l => l.Text == "300,000");
		Assert.Equal(0.75, fading.Alpha, 6);
		Assert.Equal(second.X, fading.X, 6);
		Assert.Equal(0.25, coming.Alpha, 6);
		// Snapped to its place as it comes, not glided from nowhere.
		Assert.InRange(coming.X, 190, 210);
		// Gone once faded out.
		for (int i = 0; i < 3; i++)
		{
			letters.Next(new[] { Group(2, 300_000, 2, 3) });
		}
		Assert.Equal(new[] { "300,000" }, letters.Next(new[] { Group(2, 300_000, 2, 3) }).Select(l => l.Text));
	}

	[Fact]
	public void Two_armies_of_a_side_are_matched_each_to_the_line_whose_land_it_shares_most()
	{
		var letters = new CWikiVideoLetters(Columns(), glide: 1, fade: 1, rows: 200);
		List<CWikiVideoLettering> before = letters.Next(new[] { Group(1, 400_000, 1), Group(1, 600_000, 3, 4) });
		// The two swap their sizes and the larger's land shrinks: each still its own line, by the land it keeps.
		List<CWikiVideoLettering> after = letters.Next(new[] { Group(1, 610_000, 1), Group(1, 390_000, 4) });
		Assert.Equal(2, after.Count);
		CWikiVideoLettering west = after.Single(l => l.X < 100), east = after.Single(l => l.X > 300);
		Assert.Equal("610,000", west.Text);
		Assert.Equal("390,000", east.Text);
	}

	[Fact]
	public void Nothing_is_lettered_where_the_titles_are_kept_clear()
	{
		// The western half kept clear: a land across the whole view is lettered in its eastern half alone.
		var letters = new CWikiVideoLetters(Columns(), 1, 1, clear: (x, _) => x >= 200, rows: 200);
		CWikiVideoLettering line = Assert.Single(letters.Next(new[] { Group(1, 2_000_000, 1, 2, 3, 4) }));
		double half = CWikiVideoLetterFitter.Aspect(line.Text) * line.Height * (1 + 2 * CWikiVideoLetterFitter.Pad) / 2;
		Assert.True(line.X - half >= 199, $"{line.X} - {half}");
	}

	[Fact]
	public void The_ink_is_a_darker_shade_of_the_lands_colour_and_a_large_line_is_spaced()
	{
		var line = new CWikiVideoLettering("1.24M", 0, 0, 0, 10, (200, 40, 40), 1);
		Assert.Equal(((byte)110, (byte)22, (byte)22), line.Ink);
		Assert.Equal(0, CWikiVideoLettering.Tracking(16));
		Assert.Equal(CWikiVideoLettering.MostTracking, CWikiVideoLettering.Tracking(120));
		Assert.InRange(CWikiVideoLettering.Tracking(38), 0.01, 0.05);
	}
}
