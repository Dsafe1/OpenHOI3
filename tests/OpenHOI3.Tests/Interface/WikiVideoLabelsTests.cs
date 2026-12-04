using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Where a video's armies are written (<c>docs/mechanics/video.md</c>, section 4, <i>Written</i>): two of a side that would
/// cover each other written as one, one of another side nudged onto its own land, none ever over another or over the legend.
/// </summary>
public sealed class WikiVideoLabelsTests
{
	private static readonly CWikiMapView View = new(0, 0, 1920, 1080);

	private static CWikiVideoArmy Army(int side, long men, double x, double y, int stretch) =>
		new(side, 0, men, x, y, new HashSet<int> { stretch });

	private static (double X, double Y, double W, double H) Box(CWikiMapLabel label)
	{
		(double w, double h) = CWikiVideoLabels.SizeOf(label.Text, label.Height);
		return (label.At.X, label.At.Y, w, h);
	}

	private static bool Overlap((double X, double Y, double W, double H) a, (double X, double Y, double W, double H) b) =>
		Math.Abs(a.X - b.X) < (a.W + b.W) / 2 && Math.Abs(a.Y - b.Y) < (a.H + b.H) / 2;

	private static void NoneOver(IReadOnlyList<CWikiMapLabel> labels)
	{
		for (int i = 0; i < labels.Count; i++)
		{
			for (int j = i + 1; j < labels.Count; j++)
			{
				Assert.False(Overlap(Box(labels[i]), Box(labels[j])), $"{labels[i].Text} over {labels[j].Text}");
			}
		}
	}

	[Fact]
	public void Two_of_a_side_that_would_cover_each_other_are_written_as_one_army()
	{
		var labels = new CWikiVideoLabels(View).Place(new[] { Army(1, 600_000, 500, 500, 1), Army(1, 400_000, 530, 505, 2) }, (_, _) => 1);
		CWikiMapLabel label = Assert.Single(labels);
		Assert.Equal("1,000,000", label.Text);
		// At the middle weighted by their men.
		Assert.Equal(512, label.At.X);
		Assert.Equal(502, label.At.Y);
	}

	[Fact]
	public void A_garrison_facing_no_enemy_near_a_larger_army_of_its_side_is_written_with_it_and_a_front_is_not()
	{
		// Capitals 30 high for 1,400,000 men and 22 for 300,000: 50 pixels north of it, the figures clear of each other by 8.
		var main = new CWikiVideoArmy(1, 0, 1_400_000, 600, 400, new HashSet<int> { 1 });
		var garrison = new CWikiVideoArmy(1, 0, 300_000, 560, 450, new HashSet<int> { 2 });
		CWikiMapLabel label = Assert.Single(new CWikiVideoLabels(View).Place(new[] { main, garrison }, (_, _) => 1));
		Assert.Equal("1,700,000", label.Text);
		// The same men facing an enemy are a front of their own, written apart.
		var front = garrison with { Enemy = 3 };
		List<CWikiMapLabel> labels = new CWikiVideoLabels(View).Place(new[] { main, front }, (x, _) => 1);
		Assert.Equal(new[] { "1,400,000", "300,000" }, labels.Select(l => l.Text));
		NoneOver(labels);
		// And a garrison beside a front is left apart from it: Britain's home army is not the army in France.
		labels = new CWikiVideoLabels(View).Place(new[] { main with { Enemy = 3 }, garrison }, (x, _) => 1);
		Assert.Equal(new[] { "1,400,000", "300,000" }, labels.Select(l => l.Text));
	}

	[Fact]
	public void One_of_another_side_is_nudged_onto_its_own_land_and_neither_covers_the_other()
	{
		// West of x 960 the first side's land, east of it the second's.
		int StretchAt(int x, int y) => x < 960 ? 1 : 2;
		List<CWikiMapLabel> labels = new CWikiVideoLabels(View).Place(
			new[] { Army(1, 2_000_000, 950, 500, 1), Army(2, 994_330, 955, 510, 2) }, StretchAt);
		Assert.Equal(new[] { "2,000,000", "994,330" }, labels.Select(l => l.Text));
		NoneOver(labels);
		Assert.Equal(1, StretchAt(labels[0].At.X, labels[0].At.Y));
		Assert.Equal(2, StretchAt(labels[1].At.X, labels[1].At.Y));
	}

	[Fact]
	public void One_with_no_room_on_its_own_land_goes_over_the_sea_never_over_anothers_land()
	{
		// The second side's pocket too small for its figure: north of y 560 the sea, west of x 960 the first side's land,
		// east of it a neutral's.
		int SideAt(int x, int y) => y > 560 ? 0 : x < 960 ? 1 : -1;
		List<CWikiMapLabel> labels = new CWikiVideoLabels(View).Place(
			new[] { Army(1, 2_000_000, 900, 500, 1), Army(2, 994_330, 905, 505, 2) }, (x, y) => x < 960 ? 1 : 0, SideAt);
		Assert.Equal(new[] { "2,000,000", "994,330" }, labels.Select(l => l.Text));
		NoneOver(labels);
		Assert.Equal(0, SideAt(labels[1].At.X, labels[1].At.Y));
	}

	[Fact]
	public void However_crowded_no_label_is_written_over_another_or_over_the_legend()
	{
		var placer = new CWikiVideoLabels(View, legendLines: 5, legendLetters: 13);
		var armies = Enumerable.Range(1, 9).Select(i => Army(i, 100_000 * i, 600 + 7 * i, 400 - 5 * i, i)).ToList();
		armies.Add(Army(10, 3_000_000, 40, 40, 10));
		for (int day = 0; day < 5; day++)
		{
			List<CWikiMapLabel> labels = placer.Place(armies, (_, _) => 0);
			Assert.NotEmpty(labels);
			NoneOver(labels);
			// The legend's corner, as the titles draw it: 44 + 22 + 12 + 13 a letter + 16 across, 44 + 32 a line + 12 up.
			var legend = (X: (44 + 22 + 12 + 13 * 13 + 16) / 2.0, Y: (44 + 32 * 5 + 12) / 2.0, W: 44 + 22 + 12 + 13 * 13 + 16.0, H: 44 + 32 * 5 + 12.0);
			Assert.All(labels, label => Assert.False(Overlap(Box(label), legend), label.Text));
		}
	}

	[Fact]
	public void A_letterboxed_films_figures_stay_on_the_map_between_its_bands()
	{
		// Bands of a fifth at the top and the foot: an army standing in either is written on the map, a hundredth clear (to the pixel a figure is put at).
		var placer = new CWikiVideoLabels(View) { Bands = new CWikiVideoBands(0.2, 0.2) };
		List<CWikiMapLabel> labels = placer.Place(new[] { Army(1, 900_000, 400, 1060, 1), Army(2, 900_000, 1400, 20, 2) }, (x, _) => x < 960 ? 1 : 2);
		Assert.Equal(2, labels.Count);
		Assert.All(labels, label =>
		{
			(_, double y, _, double h) = Box(label);
			Assert.InRange(y - h / 2, 0.21 * 1080 - 1, 0.79 * 1080 + 1);
			Assert.InRange(y + h / 2, 0.21 * 1080 - 1, 0.79 * 1080 + 1);
		});
		// Without bands the same armies are written nearer the edges: below the top's 16% and above the foot's 4%.
		List<CWikiMapLabel> plain = new CWikiVideoLabels(View).Place(new[] { Army(1, 900_000, 400, 1060, 1), Army(2, 900_000, 1400, 20, 2) }, (x, _) => x < 960 ? 1 : 2);
		Assert.True(plain.Max(l => l.At.Y) > labels.Max(l => l.At.Y));
		Assert.True(plain.Min(l => l.At.Y) < labels.Min(l => l.At.Y));
	}
}
