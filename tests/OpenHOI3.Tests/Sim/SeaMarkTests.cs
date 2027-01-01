using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using static OpenHOI3.Tests.Sim.ConvoySeaWorld;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The search for a convoy's way round the seas its owner marked, and the home harbour it leads to, against
/// <c>docs/mechanics/ownconvoys.md</c>, section 3.
/// </summary>
public class SeaMarkTests
{
	private const int Across = 30;
	private const int Down = 16;

	/// <summary>Two harbours, a short way between them through one sea and a long one through six.</summary>
	private static (ConvoySeaWorld World, int From, int To, int Short, int[] Long) TwoWays()
	{
		var world = new ConvoySeaWorld();
		int near = world.Sea(100);
		int strait = world.Sea(200);
		int far = world.Sea(300);
		world.Join(near, strait);
		world.Join(strait, far);
		int[] round = Enumerable.Range(0, 6).Select(at => world.Sea(60 + 50 * at, 400)).ToArray();
		world.Join(near, round[0], 300);
		for (int at = 0; at + 1 < round.Length; at++)
		{
			world.Join(round[at], round[at + 1], 300);
		}
		world.Join(round[^1], far, 300);
		return (world, world.Port(Eng, near), world.Port(Eng, far), strait, round);
	}

	// --- no marks ---

	[Fact]
	public void Without_a_mark_or_without_the_choice_every_way_on_a_whole_map_is_the_originals()
	{
		(ConvoySeaWorld world, List<int> seas, List<int> ports) = WholeMap(Across, Down, seed: 7);
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		Raids(state, seas, 7);
		(ConvoySeaWorld same, _, _) = WholeMap(Across, Down, seed: 7);
		CGameState without = same.State();
		Raids(without, seas, 7);
		Mark(without, Eng, ESeaMark.Never, seas.ToArray());           // kept and not read
		Mark(state, Ger, ESeaMark.Never, seas.ToArray());             // somebody else's

		int ways = 0;
		foreach (int from in ports)
		{
			foreach (int to in ports.Where(port => port != from))
			{
				List<int>? original = CConvoyRoute.Find(state, from, to, Eng);
				Assert.Equal(original, CConvoyWays.Find(state, from, to, Eng));
				Assert.Equal(original, CConvoyWays.Find(without, from, to, Eng));
				ways += original is null ? 0 : 1;
			}
		}
		Assert.True(ways > 100, $"{ways} ways");
	}

	[Fact]
	public void Without_a_mark_the_home_harbour_is_the_nearest_by_a_straight_line()
	{
		(ConvoySeaWorld world, _, List<int> ports) = WholeMap(Across, Down, seed: 11);
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		CCountry britain = state.Country(Eng)!;
		var home = Home(Eng, ports.Take(8).ToArray());

		foreach (int far in ports.Skip(8))
		{
			Assert.Equal(CConvoyRules.NearestPort(state, britain, home, far), CConvoyWays.HomePort(state, britain, home, far, homeward: false));
			Assert.Equal(CConvoyRules.NearestPort(state, britain, home, far), CConvoyWays.HomePort(state, britain, home, far, homeward: true));
		}
	}

	// --- avoid ---

	[Fact]
	public void An_avoided_sea_is_gone_round_however_long_the_way()
	{
		var (world, from, to, strait, round) = TwoWays();
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		Assert.Contains(strait, CConvoyWays.Find(state, from, to, Eng)!);

		Mark(state, Eng, ESeaMark.Avoid, strait);

		List<int> way = CConvoyWays.Find(state, from, to, Eng)!;
		Assert.DoesNotContain(strait, way);
		Assert.Equal(round, way.Skip(2).Take(6));
	}

	[Fact]
	public void An_avoided_sea_is_crossed_where_there_is_no_other_way()
	{
		var (world, from, to, strait, round) = TwoWays();
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		Mark(state, Eng, ESeaMark.Avoid, strait);
		Mark(state, Eng, ESeaMark.Never, round[3]);

		Assert.Contains(strait, CConvoyWays.Find(state, from, to, Eng)!);
	}

	[Fact]
	public void And_then_as_little_of_it_as_can_be_though_the_rest_of_the_way_is_dear()
	{
		// Three avoided seas in short steps, or one of them with a long way along an enemy's coast behind it: at a price of
		// a hundred to a step the first would be the cheaper, and two seas more of what the owner avoids.
		var (world, from, to, strait, round) = TwoWays();
		foreach (int sea in round.Take(5))
		{
			world.Port(Ger, sea);
		}
		int second = world.Sea(210, 110);
		int third = world.Sea(220, 120);
		world.Join(strait, second);
		world.Join(second, third);
		world.War(Eng, Ger);
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		int near = state.Province(from).PortSea;
		int far = state.Province(to).PortSea;
		// The strait opens onto the far sea only through the other two.
		state.Province(strait).Edges = state.Province(strait).Edges.Where(edge => edge.To != far).ToArray();
		state.Province(third).Edges = state.Province(third).Edges
			.Append(new CProvinceEdge(far, EProvinceEdgeKind.Plain, 0, CFixedPoint.FromInt(10))).ToArray();
		foreach (int sea in round)
		{
			state.Province(sea).LastConvoyAttackHour = state.TotalHours;
		}
		Mark(state, Eng, ESeaMark.Avoid, strait, second, third, round[2]);

		List<int> way = CConvoyWays.Find(state, from, to, Eng)!;

		Assert.Equal(new[] { from, near }.Concat(round).Concat(new[] { far, to }), way);
	}

	// --- never ---

	[Fact]
	public void A_sea_never_to_be_used_is_never_crossed_and_no_way_is_none()
	{
		var (world, from, to, strait, round) = TwoWays();
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		Mark(state, Eng, ESeaMark.Never, strait);
		Assert.Equal(round, CConvoyWays.Find(state, from, to, Eng)!.Skip(2).Take(6));

		Mark(state, Eng, ESeaMark.Never, round[0]);
		Assert.Null(CConvoyWays.Find(state, from, to, Eng));

		// Nor with something avoided beside it, which sends it to the second search.
		Mark(state, Eng, ESeaMark.Avoid, round[1]);
		Assert.Null(CConvoyWays.Find(state, from, to, Eng));
	}

	[Fact]
	public void Marks_are_their_countrys_own()
	{
		var (world, from, to, strait, _) = TwoWays();
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		Mark(state, Ger, ESeaMark.Never, strait);

		Assert.Contains(strait, CConvoyWays.Find(state, from, to, Eng)!);
		Assert.DoesNotContain(strait, CConvoyWays.Find(state, from, to, Ger)!);
		Assert.Equal(ESeaMark.Never, CSeaMarks.At(state, Ger, strait));
		Assert.Equal(ESeaMark.None, CSeaMarks.At(state, Eng, strait));
	}

	[Fact]
	public void Only_sea_that_is_no_lake_can_be_marked()
	{
		var world = new ConvoySeaWorld();
		int sea = world.Sea(100);
		int lake = world.Sea(200, lake: true);
		int port = world.Port(Eng, sea);
		CGameState state = world.State(EChoice.ConvoySeaMarks);

		Assert.Equal(new[] { false, true, false, false },
			new[] { 0, sea, lake, port }.Select(id => CSeaMarks.CanMark(state.Province(id))));
	}

	// --- the exact search, against a plain one that goes on until nothing gets better ---

	[Theory]
	[InlineData(3)]
	[InlineData(19)]
	public void On_a_whole_map_marked_at_random_no_way_is_better_than_the_one_found(int seed)
	{
		(ConvoySeaWorld world, List<int> seas, List<int> ports) = WholeMap(Across, Down, seed);
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		Raids(state, seas, seed);
		var random = new Random(seed);
		Mark(state, Eng, ESeaMark.Avoid, seas.Where(_ => random.Next(2) == 0).ToArray());
		Mark(state, Eng, ESeaMark.Never, seas.Where(_ => random.Next(12) == 0).ToArray());

		int across = 0;
		int none = 0;
		foreach (int from in ports)
		{
			Dictionary<int, (int Avoided, long Cost)> best = Plainly(state, from);
			foreach (int to in ports.Where(port => port != from))
			{
				List<int>? way = CConvoyWays.Find(state, from, to, Eng);
				List<int>? exact = CConvoyWays.FindExact(state, from, to, Eng);
				if (!best.TryGetValue(to, out (int Avoided, long Cost) least))
				{
					Assert.Null(way);
					Assert.Null(exact);
					none++;
					continue;
				}
				Assert.Equal(least, Of(state, exact!));
				Assert.Equal(least.Avoided, Of(state, way!).Avoided);
				Assert.DoesNotContain(way!, id => CSeaMarks.At(state, Eng, id) == ESeaMark.Never);
				across += least.Avoided > 0 ? 1 : 0;
			}
		}
		Assert.True(across > 20, $"{across} ways through avoided water, {none} with none");
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void The_home_harbour_is_the_one_the_best_way_leads_to_the_way_the_convoy_sails(bool homeward)
	{
		int notTheNearest = 0;
		for (int seed = 20; seed < 30; seed++)
		{
			(ConvoySeaWorld world, List<int> seas, List<int> ports) = WholeMap(Across, Down, seed);
			CGameState state = world.State(EChoice.ConvoySeaMarks);
			Raids(state, seas, seed);
			var random = new Random(seed);
			Mark(state, Eng, ESeaMark.Avoid, seas.Where(_ => random.Next(3) == 0).ToArray());
			int[] home = ports.Take(8).ToArray();
			foreach (int far in ports.Skip(8))
			{
				// The nearest by a straight line stays while a clear way leads from it; otherwise the best of all.
				int nearest = CConvoyRules.NearestPort(state, state.Country(Eng)!, Home(Eng, home), far);
				int best = CConvoyRoute.Find(state, homeward ? far : nearest, homeward ? nearest : far, Eng, state.Country(Eng)!.SeaMarks) is not null
					? nearest : home.Select(port => (Port: port, Way: homeward
						? CConvoyWays.FindExact(state, far, port, Eng) : CConvoyWays.FindExact(state, port, far, Eng)))
					.Where(found => found.Way is not null)
					.OrderBy(found => Of(state, found.Way!)).Select(found => found.Port).FirstOrDefault();

				Assert.Equal(best, CConvoyWays.HomePort(state, state.Country(Eng)!, Home(Eng, home), far, homeward));
				notTheNearest += best != nearest ? 1 : 0;
			}
		}
		Assert.True(notTheNearest > 5, $"{notTheNearest} of 40 another than the nearest by a straight line");
	}

	// --- the home harbour ---

	/// <summary>London on the Channel and Liverpool on the Irish Sea, each with its way to the ocean and New York.</summary>
	private static (ConvoySeaWorld World, int London, int Liverpool, int NewYork, int Channel) Britain()
	{
		var world = new ConvoySeaWorld();
		int thames = world.Sea(500);
		int channel = world.Sea(450);
		int irish = world.Sea(470, 30);
		int ocean = world.Sea(300);
		int west = world.Sea(100);
		world.Join(thames, channel);
		world.Join(channel, ocean);
		world.Join(irish, ocean, 200);
		world.Join(ocean, west);
		return (world, world.Port(Eng, channel, 10), world.Port(Eng, irish, 5), world.Port(Eng, west), channel);
	}

	[Theory]
	[InlineData(ESeaMark.Avoid)]
	[InlineData(ESeaMark.Never)]
	public void With_the_Channel_marked_the_convoys_run_from_Liverpool(ESeaMark mark)
	{
		var (world, london, liverpool, newYork, channel) = Britain();
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		CCountry britain = state.Country(Eng)!;
		Assert.Equal(london, CConvoyWays.HomePort(state, britain, Home(Eng, london, liverpool), newYork, homeward: false));

		Mark(state, Eng, mark, channel);

		Assert.Equal(liverpool, CConvoyWays.HomePort(state, britain, Home(Eng, london, liverpool), newYork, homeward: false));
		Assert.Equal(liverpool, CConvoyWays.HomePort(state, britain, Home(Eng, london, liverpool), newYork, homeward: true));
		// A country with London alone has it still where the Channel is only avoided.
		Assert.Equal(mark == ESeaMark.Avoid ? london : 0, CConvoyWays.HomePort(state, britain, Home(Eng, london), newYork, homeward: false));
	}

	[Fact]
	public void Of_two_home_harbours_alike_the_first_is_taken_and_none_where_there_is_none()
	{
		var world = new ConvoySeaWorld();
		int near = world.Sea(100);
		int far = world.Sea(200);
		int elsewhere = world.Sea(900);
		world.Join(near, far);
		int one = world.Port(Eng, near);
		int other = world.Port(Eng, near);
		int across = world.Port(Eng, far);
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		CCountry britain = state.Country(Eng)!;
		Mark(state, Eng, ESeaMark.Avoid, elsewhere);

		Assert.Equal(one, CConvoyWays.HomePort(state, britain, Home(Eng, one, other), across, homeward: false));
		Assert.Equal(other, CConvoyWays.HomePort(state, britain, Home(Eng, other, one), across, homeward: false));
		Assert.Equal(0, CConvoyWays.HomePort(state, britain, Home(Eng), across, homeward: false));
		Assert.Equal(0, CConvoyWays.HomePort(state, britain, null, across, homeward: false));
	}

	[Fact]
	public void A_step_costs_what_it_does_the_way_the_convoy_sails()
	{
		// Out from the first harbour is short and back to it long, and the other way about at the second.
		var world = new ConvoySeaWorld();
		int first = world.Sea(100);
		int second = world.Sea(110);
		int far = world.Sea(200);
		world.Join(first, far, 10, back: 90);
		world.Join(second, far, 90, back: 10);
		int one = world.Port(Eng, first);
		int other = world.Port(Eng, second);
		int across = world.Port(Eng, far);
		CGameState state = world.State(EChoice.ConvoySeaMarks);
		Mark(state, Eng, ESeaMark.Avoid, far);                          // no clear way from either

		Assert.Equal(one, CConvoyWays.HomePort(state, state.Country(Eng)!, Home(Eng, one, other), across, homeward: false));
		Assert.Equal(other, CConvoyWays.HomePort(state, state.Country(Eng)!, Home(Eng, one, other), across, homeward: true));
	}

	/// <summary>The avoided provinces of a way and what it costs, each step by the rules of convoys.md, section 4.</summary>
	private static (int Avoided, long Cost) Of(CGameState state, List<int> way)
	{
		int avoided = 0;
		long cost = 0;
		for (int at = 1; at < way.Count; at++)
		{
			avoided += CSeaMarks.At(state, Eng, way[at]) == ESeaMark.Avoid ? 1 : 0;
			cost += Step(state, state.Province(way[at - 1]), state.Province(way[at - 1]).Edges.Single(edge => edge.To == way[at]));
		}
		return (avoided, cost);
	}

	private static long Step(CGameState state, CProvince here, CProvinceEdge edge)
	{
		long cost = edge.Distance.Raw;
		if (here.LastConvoyAttackHour != CProvince.NoConvoyAttack && state.TotalHours / 24 - here.LastConvoyAttackHour / 24 < 5)
		{
			cost *= 5;
		}
		return here.Edges.Any(beside => state.Province(beside.To).Controller == Ger) ? cost * 8 : cost;
	}

	/// <summary>The best way to everywhere from a harbour, every step tried again until none makes anything better.</summary>
	private static Dictionary<int, (int Avoided, long Cost)> Plainly(CGameState state, int from)
	{
		var best = new Dictionary<int, (int Avoided, long Cost)> { [from] = (0, 0) };
		bool better = true;
		while (better)
		{
			better = false;
			foreach (CProvince here in state.Provinces)
			{
				if (!best.TryGetValue(here.Id, out (int Avoided, long Cost) so) || (!here.IsSea && here.Id != from))
				{
					continue;
				}
				foreach (CProvinceEdge edge in here.Edges)
				{
					ESeaMark mark = CSeaMarks.At(state, Eng, edge.To);
					if (mark == ESeaMark.Never)
					{
						continue;
					}
					(int, long) total = (so.Avoided + (mark == ESeaMark.Avoid ? 1 : 0), so.Cost + Step(state, here, edge));
					if (!best.TryGetValue(edge.To, out (int, long) was) || total.CompareTo(was) < 0)
					{
						best[edge.To] = total;
						better = true;
					}
				}
			}
		}
		return best;
	}
}
