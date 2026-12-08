using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Wiki.Video;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The look of a video of the war (<c>docs/mechanics/video.md</c>, section 4): its lines smooth curves through the province
/// raster's edges, never its pixel steps; its counters at the view's scale, a side's stacks that would cover each other one.
/// </summary>
public sealed class WikiVideoLookTests
{
	/// <summary>A view's raster from a rule over its texels, x east and y down from its north-western corner.</summary>
	private static CWikiVideoEdges Edges(int width, int height, Func<int, int, int> at) =>
		CWikiVideoEdges.Of(CWikiMapRaster.Of((x, row) => at(x, height - 1 - row), new CWikiMapView(0, 0, width, height)));

	[Fact]
	public void A_staircase_is_drawn_as_its_diagonal()
	{
		// Province 1 the texels with x + y up to 7: the line between it and 2 a staircase of one-texel steps.
		CWikiVideoEdges edges = Edges(12, 12, (x, y) => x + y <= 7 ? 1 : 2);
		var chains = CWikiVideoChains.Chains(edges.Between(1, 2));
		(List<(int X, int Y)> points, bool ring) = Assert.Single(chains);
		Assert.False(ring);
		// The steps' corners lie on x + y = 8 and 9 by turns: a staircase half a texel either side of its diagonal.
		Assert.Contains(points, p => p.X + p.Y == 8);
		Assert.Contains(points, p => p.X + p.Y == 9);

		Vector2[] line = Assert.Single(new CWikiVideoChains(edges).Between(2, 1));
		// Its ends kept where the edges stop, on the view's sides.
		Assert.Equal(new Vector2(points[0].X, points[0].Y), line[0]);
		Assert.Equal(new Vector2(points[^1].X, points[^1].Y), line[^1]);
		// Within, every point on the diagonal through the steps' middles: no step left - but near the ends, which the relaxing
		// draws toward the ends kept (CWikiVideoChains.Relaxations, a point a pass, four points after the corners' cuts).
		int nearEnds = 4 * (CWikiVideoChains.Relaxations + 1);
		Assert.True(line.Length > 2 * nearEnds + 10);
		foreach (Vector2 p in line.Skip(nearEnds).SkipLast(nearEnds))
		{
			Assert.Equal(8.5f, p.X + p.Y, 3);
		}
	}

	[Fact]
	public void An_island_is_a_closed_ring_inside_its_texels()
	{
		CWikiVideoEdges edges = Edges(8, 8, (x, y) => x is >= 3 and <= 4 && y is >= 2 and <= 4 ? 2 : 1);
		(List<(int X, int Y)> points, bool ring) = Assert.Single(CWikiVideoChains.Chains(edges.Between(1, 2)));
		Assert.True(ring);
		// Its ten corners and edges' points, none repeated.
		Assert.Equal(10, points.Count);
		Assert.Equal(points.Count, points.Distinct().Count());

		Vector2[] line = Assert.Single(new CWikiVideoChains(edges).Between(1, 2));
		Assert.Equal(line[0], line[^1]);
		Assert.All(line, p => Assert.InRange(p.X, 3f, 5f));
		Assert.All(line, p => Assert.InRange(p.Y, 2f, 5f));
		// Its corners cut: no point of it on a corner of the block.
		Assert.DoesNotContain(line, p => (p.X == 3 || p.X == 5) && (p.Y == 2 || p.Y == 5));
	}

	[Fact]
	public void Lines_meeting_where_three_provinces_do_end_on_the_one_point()
	{
		// 1 the west half, 2 the north-east quarter, 3 the south-east: the three meet at (4, 4).
		var chains = new CWikiVideoChains(Edges(8, 8, (x, y) => x < 4 ? 1 : y < 4 ? 2 : 3));
		foreach ((int a, int b) in new[] { (1, 2), (1, 3), (2, 3) })
		{
			Vector2[] line = Assert.Single(chains.Between(a, b));
			Assert.True(line[0] == new Vector2(4, 4) || line[^1] == new Vector2(4, 4), $"{a} and {b} meet at the corner");
		}
		// The same lines asked for again: kept, not made afresh.
		Assert.Same(chains.Between(1, 2), chains.Between(2, 1));
	}

	[Fact]
	public void A_counter_is_taller_in_a_close_view()
	{
		// 17 pixels of 1080 in a campaign's view, 15 at 1,050 rows, 13 over the world: some two thirds of the 26 to 20 before.
		Assert.Equal(17f, CWikiVideoCounters.Height(173));
		Assert.Equal(17f, CWikiVideoCounters.Height(CWikiVideoCounters.CloseRows));
		Assert.Equal(15f, CWikiVideoCounters.Height(1050), 3);
		Assert.Equal(13f, CWikiVideoCounters.Height(3159));
	}

	[Fact]
	public void A_counter_of_several_divisions_is_drawn_as_a_stack_with_their_figure()
	{
		// No plate and no figure for one division; a plate behind for two, two for more.
		Assert.Equal(new[] { 0, 0, 1, 2, 2, 2 }, new[] { 0, 1, 2, 3, 12, 140 }.Select(CWikiVideoCounters.Plates));
		Assert.Equal(new[] { "", "", "2", "12", "140" }, new[] { 0, 1, 2, 12, 140 }.Select(CWikiVideoCounters.Badge));
		// Each plate shifted a fifth of the counter's height down and right, three pixels at the least.
		Assert.Equal(3.4f, CWikiVideoCounters.PlateShift(17), 3);
		Assert.Equal(3f, CWikiVideoCounters.PlateShift(13));
	}

	[Fact]
	public void A_sides_stacks_that_would_cover_each_other_are_one_counter()
	{
		var stacks = new List<(double X, double Y, int Side, int Divisions)>
		{
			(100, 100, 1, 2),
			(104, 102, 1, 6), // covers the first: the larger, so the group is drawn at its place
			(103, 101, 2, 1), // another side's, never merged
			(120, 100, 1, 1), // a counter's width and more away: one of its own
			(110, 103, 1, 3), // covers the second's place, not the first's
		};
		List<List<int>> groups = CWikiVideoCounters.Merge(stacks, 10, 7);
		Assert.Equal(new[] { 1, 4, 0 }, groups.Single(g => g.Contains(0)));
		Assert.Equal(new[] { 2 }, groups.Single(g => g.Contains(2)));
		Assert.Equal(new[] { 3 }, groups.Single(g => g.Contains(3)));
		Assert.Equal(3, groups.Count);
		Assert.Equal(11, groups.Single(g => g.Contains(0)).Sum(i => stacks[i].Divisions));
		// Two groups of a side never closer than a counter across and up.
		foreach (List<int> a in groups)
		{
			foreach (List<int> b in groups.Where(b => b != a && stacks[b[0]].Side == stacks[a[0]].Side))
			{
				Assert.False(Math.Abs(stacks[a[0]].X - stacks[b[0]].X) < 10 && Math.Abs(stacks[a[0]].Y - stacks[b[0]].Y) < 7);
			}
		}
	}

	[Fact]
	public void Stacks_with_room_stand_apart()
	{
		var stacks = new List<(double X, double Y, int Side, int Divisions)> { (0, 0, 1, 4), (30, 0, 1, 4), (0, 30, 1, 4) };
		Assert.Equal(3, CWikiVideoCounters.Merge(stacks, 10, 7).Count);
		// The same stacks at a continent's scale, a counter three times as large: one.
		Assert.Single(CWikiVideoCounters.Merge(stacks, 31, 31));
	}
}
