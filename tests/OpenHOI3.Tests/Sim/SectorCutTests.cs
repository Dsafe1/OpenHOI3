using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Agents;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>A stretch of front shared among commands (<c>docs/mechanics/sectors.md</c>, section 3).</summary>
public sealed class SectorCutTests
{
	private const int MapWidth = 100000;

	private static List<CSectorPlace> Row(params int[] wants)
	{
		return wants.Select((want, index) => new CSectorPlace(index + 1, (index + 1) * 25, 0, want, 1)).ToList();
	}

	private static CSectorPart Part(int id, long strength, long x, long y = 0, int land = 1) => new(id, strength, x, y, land);

	private static Dictionary<int, List<int>> Cut(IReadOnlyList<CSectorPlace> places, params CSectorPart[] parts)
	{
		var cut = parts.ToDictionary(part => part.Id, _ => new List<int>());
		foreach ((List<CSectorPlace> land, List<CSectorPart> on) in CSectorCut.ShareLands(places.ToList(), parts.ToList(), MapWidth))
		{
			List<CSectorPlace> along = CSectorOrder.Along(land, _ => true, MapWidth);
			List<CSectorPart> stand = on.ConvertAll(part => part with { At = CSectorOrder.Nearest(along, part.X, part.Y, MapWidth) });
			foreach ((int id, List<int> mine) in CSectorCut.Cut(along, stand, MapWidth))
			{
				cut[id].AddRange(mine);
			}
		}
		foreach (List<int> mine in cut.Values)
		{
			mine.Sort();
		}
		return cut;
	}

	[Fact]
	public void A_row_is_cut_by_what_it_wants_and_each_gets_the_end_it_stands_nearer()
	{
		// Wants of 2, 1, 2 come to five of ten, half for each of two equal corps.
		Dictionary<int, List<int>> cut = Cut(Row(2, 1, 2, 1, 2, 2), Part(10, 5, 150), Part(11, 5, 25));
		Assert.Equal(new[] { 1, 2, 3 }, cut[11]);
		Assert.Equal(new[] { 4, 5, 6 }, cut[10]);
	}

	[Fact]
	public void A_stronger_command_gets_the_longer_stretch()
	{
		Dictionary<int, List<int>> cut = Cut(Row(1, 1, 1, 1, 1, 1), Part(10, 2, 25), Part(11, 4, 150));
		Assert.Equal(new[] { 1, 2 }, cut[10]);
		Assert.Equal(new[] { 3, 4, 5, 6 }, cut[11]);
	}

	[Fact]
	public void Positions_that_want_nobody_are_shared_evenly()
	{
		Dictionary<int, List<int>> cut = Cut(Row(0, 0, 0, 0), Part(10, 3, 25), Part(11, 3, 100));
		Assert.Equal(new[] { 1, 2 }, cut[10]);
		Assert.Equal(new[] { 3, 4 }, cut[11]);
	}

	[Fact]
	public void A_ring_and_a_block_fall_into_parts_that_hold_together()
	{
		// Eight places round a square, and four commands at its corners: two neighbours for each.
		(int X, int Y)[] ring = { (0, 0), (50, 0), (100, 0), (100, 50), (100, 100), (50, 100), (0, 100), (0, 50) };
		List<CSectorPlace> places = ring.Select((at, index) => new CSectorPlace(index + 1, at.X, at.Y, 1, 1)).ToList();
		Dictionary<int, List<int>> cut = Cut(places, Part(10, 2, 0, 0), Part(11, 2, 100, 0), Part(12, 2, 100, 100), Part(13, 2, 0, 100));
		Assert.All(cut.Values, mine => Assert.Equal(2, mine.Count));
		Assert.Equal(Enumerable.Range(1, 8), cut.Values.SelectMany(mine => mine).Order());
		// Six by six, for two: each half of it, whole.
		List<CSectorPlace> block = Enumerable.Range(0, 36).Select(index => new CSectorPlace(index + 1, index % 6 * 25, index / 6 * 25, 1, 1)).ToList();
		cut = Cut(block, Part(10, 5, 0, 0), Part(11, 5, 125, 125));
		Assert.Equal(18, cut[10].Count);
		Assert.Empty(cut[10].Intersect(cut[11]));
		Assert.All(cut.Values, mine => Assert.Equal(18, Joined(mine)));

		static int Joined(List<int> mine)
		{
			var reached = new HashSet<int> { mine[0] };
			var next = new Queue<int>(reached);
			while (next.TryDequeue(out int here))
			{
				foreach (int beside in mine.Where(there => System.Math.Abs((there - 1) % 6 - (here - 1) % 6) + System.Math.Abs((there - 1) / 6 - (here - 1) / 6) == 1))
				{
					if (reached.Add(beside))
					{
						next.Enqueue(beside);
					}
				}
			}
			return reached.Count;
		}
	}

	[Fact]
	public void Two_lands_are_shared_out_before_either_is_cut_and_one_nobody_is_on_goes_to_somebody()
	{
		var places = Row(2, 2, 2, 2);
		places.AddRange(new[] { new CSectorPlace(21, 5000, 0, 2, 2), new CSectorPlace(22, 5025, 0, 2, 2) });
		Dictionary<int, List<int>> cut = Cut(places, Part(10, 4, 25), Part(11, 4, 100), Part(12, 4, 5000, land: 2));
		Assert.Equal(new[] { 1, 2 }, cut[10]);
		Assert.Equal(new[] { 3, 4 }, cut[11]);
		Assert.Equal(new[] { 21, 22 }, cut[12]);
		Dictionary<int, List<int>> alone = Cut(places, Part(10, 4, 25));
		Assert.Equal(new[] { 1, 2, 3, 4, 21, 22 }, alone[10]);
	}

	[Fact]
	public void A_command_stays_on_the_land_it_stands_on_and_a_cut_goes_to_the_gap_near_it()
	{
		// Three corps on a land that wants one division, none of which could walk to the other.
		var places = Row(4, 4, 4, 4);
		places.Add(new CSectorPlace(21, 5000, 0, 1, 2));
		Dictionary<int, List<int>> cut = Cut(places, Part(10, 4, 25), Part(11, 4, 5000, land: 2), Part(12, 4, 5000, land: 2), Part(13, 4, 5000, land: 2));
		Assert.Equal(new[] { 1, 2, 3, 4 }, cut[10]);
		Assert.All(new[] { 11, 12, 13 }, id => Assert.Equal(new[] { 21 }, cut[id]));
		// Nine places and, far off, seven: the even cut would give the second corps one of the nine.
		List<CSectorPlace> apart = Enumerable.Range(1, 16).Select(id => new CSectorPlace(id, id * 25 + (id > 9 ? 1000 : 0), 0, 1, 1)).ToList();
		cut = Cut(apart, Part(10, 5, 25), Part(11, 5, 1300));
		Assert.Equal(Enumerable.Range(1, 9), cut[10]);
		Assert.Equal(Enumerable.Range(10, 7), cut[11]);
	}

	[Fact]
	public void An_army_gets_a_place_for_each_of_its_corps_while_there_are_enough()
	{
		// Three corps of a division each beside one of nine: by their strength alone they had one place of the five.
		Dictionary<int, List<int>> cut = CSectorCut.Cut(Row(2, 2, 2, 2, 2), new[] { new CSectorPart(10, 3, 0, 0, 1, 0, 3), new CSectorPart(11, 9, 0, 0, 1, 4) }, 0);
		Assert.Equal(new[] { 1, 2, 3 }, cut[10]);
		Assert.Equal(new[] { 4, 5 }, cut[11]);
	}

	[Fact]
	public void With_fewer_positions_than_commands_they_share_one()
	{
		Dictionary<int, List<int>> cut = Cut(Row(5, 5), Part(10, 3, 25), Part(11, 3, 30), Part(12, 3, 50), Part(13, 3, 55));
		Assert.All(cut.Values, mine => Assert.Single(mine));
		Assert.Equal(new[] { 1, 1, 2, 2 }, new[] { cut[10][0], cut[11][0], cut[12][0], cut[13][0] });
	}

	[Fact]
	public void Whatever_order_it_is_handed_things_in_it_cuts_the_same()
	{
		List<CSectorPlace> places = Enumerable.Range(0, 40).Select(index => new CSectorPlace(index + 1, index * 37 % 211 * 5, index * 53 % 97 * 5, index % 4, index / 30)).ToList();
		CSectorPart[] parts = Enumerable.Range(0, 7).Select(index => Part(100 + index, 2 + index % 3, index * 71 % 211 * 5, index * 29 % 97 * 5, index / 5)).ToArray();
		Dictionary<int, List<int>> cut = Cut(places, parts);
		var random = new System.Random(5);
		for (int run = 0; run < 10; run++)
		{
			Dictionary<int, List<int>> again = Cut(places.OrderBy(_ => random.Next()).ToList(), parts.OrderBy(_ => random.Next()).ToArray());
			Assert.All(parts, part => Assert.Equal(cut[part.Id], again[part.Id]));
		}
	}

	[Fact]
	public void The_order_goes_along_a_front_that_bends_and_takes_the_posts_behind_it_in()
	{
		// A salient, down one side of it and up the other, 40 apart, its mouth a little wider than its tip: by the way along it 1 to 12, though 1
		// and 12 are not far from each other. And a post behind the middle of each side, none of the line's.
		List<CSectorPlace> places = Enumerable.Range(0, 6).Select(index => new CSectorPlace(index + 1, 0, index * 40, 1, 1))
			.Concat(Enumerable.Range(0, 6).Select(index => new CSectorPlace(index + 7, 60 + index * 4, 200 - index * 40, 1, 1))).ToList();
		Assert.Equal(Enumerable.Range(1, 12), Order(places, _ => true).Select(place => place.Province));
		places.Add(new CSectorPlace(20, -30, 100, 1, 1));
		places.Add(new CSectorPlace(21, 100, 100, 1, 1));
		List<int> along = Order(places, province => province < 20).ConvertAll(place => place.Province);
		Assert.Equal(Enumerable.Range(1, 12), along.Where(province => province < 20));
		Assert.InRange(along.IndexOf(20), 2, 4);
		Assert.InRange(along.IndexOf(21), 9, 11);
		// A line that zigzags a little is gone along once, not every other place on a way back.
		List<CSectorPlace> zigzag = Enumerable.Range(0, 30).Select(index => new CSectorPlace(index + 1, index * 40, index % 2 * 15, 1, 1)).ToList();
		Assert.Equal(Enumerable.Range(1, 30), Order(zigzag, _ => true).Select(place => place.Province));

		static List<CSectorPlace> Order(List<CSectorPlace> from, System.Predicate<int> line) => CSectorOrder.Along(from, line, MapWidth);
	}

	[Fact]
	public void The_misfit_is_half_the_sum_of_the_differences()
	{
		Assert.Equal(200, CFrontSectors.MisfitOf(new (long, long)[] { (7, 5), (3, 5) }));
		Assert.Equal(0, CFrontSectors.MisfitOf(new (long, long)[] { (4, 2), (8, 4) }));
		Assert.Equal(0, CFrontSectors.MisfitOf(new (long, long)[] { (0, 2), (0, 4) }));
	}
}
