using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Land in no area handed to the enemy beside it, in each province's hour, against <c>docs/mechanics/war.md</c>, section
/// 11. The map is Cyp's at the Day of Infamy: a Soviet province of one level of infrastructure on the coast, and beside it
/// Finland's own ground and Soviet ground Finland holds, each of two levels.
/// </summary>
public class StrandedLandTests
{
	private static readonly CCountryTag Sov = new("SOV");
	private static readonly CCountryTag Fin = new("FIN");
	private static readonly CCountryTag Swe = new("SWE");
	private static readonly CCountryTag Eng = new("ENG");

	private const int Cyp = 1;
	private const int Sea = 2;
	private const int Pecenga = 3;
	private const int Titovka = 4;
	private const int Murmansk = 5;
	private const int Kurtti = 6;
	private const int Kandalaksa = 7;

	private static CProvince Land(int id, CCountryTag owner, CCountryTag controller, int infrastructure, params int[] neighbours)
	{
		var province = new CProvince(id, $"p{id}", isSea: false) { Owner = owner, Controller = controller, Continent = "europe" };
		province.SetBuildingLevel(CTestRoads.Infrastructure, CFixedPoint.FromInt(infrastructure));
		var edges = new List<CProvinceEdge>();
		foreach (int neighbour in neighbours)
		{
			edges.Add(new CProvinceEdge(neighbour, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero));
		}
		province.Edges = edges.ToArray();
		return province;
	}

	/// <summary>
	/// Cyp beside the sea, Pecenga and Titovka; Murmansk, Kurtti and Kandalaksa beside nothing until a test joins them.
	/// Britain is at war with the Soviet Union beside Finland, and holds nothing until a test gives it ground.
	/// </summary>
	private static CGameState World(bool atWar = true, int neighbourInfrastructure = 2, CCountryTag? kurtti = null,
		CCountryTag? kandalaksa = null)
	{
		CCountry Country(CCountryTag tag, int capital) => new() { Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = capital };
		var war = new CWar("continuation");
		war.Attackers.Add(Fin);
		war.Attackers.Add(Eng);
		war.Defenders.Add(Sov);
		var provinces = new List<CProvince>
		{
			new(0, "", isSea: false),
			Land(Cyp, Sov, Sov, 1, Sea, Pecenga, Titovka),
			new(Sea, "sea", isSea: true),
			Land(Pecenga, Fin, Fin, neighbourInfrastructure, Cyp, Titovka),
			Land(Titovka, Sov, Fin, neighbourInfrastructure, Cyp, Pecenga),
			Land(Murmansk, Sov, Sov, 2),
			Land(Kurtti, Sov, kurtti ?? Sov, 1),
			Land(Kandalaksa, Sov, kandalaksa ?? Sov, 1),
		};
		return new CGameState(new CDate(1941, 12, 11), provinces,
			new[] { Country(Sov, Murmansk), Country(Fin, Pecenga), Country(Swe, 0), Country(Eng, 0) },
			buildings: CTestRoads.With(), wars: atWar ? new[] { war } : null);
	}

	private static void Join(CGameState state, int from, int to)
	{
		CProvince province = state.Province(from);
		var edges = new List<CProvinceEdge>(province.Edges) { new(to, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero) };
		province.Edges = edges.ToArray();
	}

	[Fact]
	public void A_province_in_no_area_goes_to_the_enemy_holding_the_ground_in_an_area_beside_it()
	{
		CGameState state = World();
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Sov, state.Province(Cyp).Owner);
	}

	[Fact]
	public void Nothing_changes_at_peace_nor_in_an_area()
	{
		CGameState state = World(atWar: false);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		// Two levels put it in an area of its own.
		state = World();
		state.Province(Cyp).SetBuildingLevel(CTestRoads.Infrastructure, CFixedPoint.FromInt(2));
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
	}

	[Fact]
	public void Ground_of_its_own_in_an_area_beside_it_keeps_it()
	{
		CGameState state = World();
		Join(state, Cyp, Murmansk);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
	}

	[Fact]
	public void An_impassable_way_is_not_looked_at()
	{
		CGameState state = World();
		CProvince cyp = state.Province(Cyp);
		var edges = new List<CProvinceEdge>(cyp.Edges) { new(Murmansk, EProvinceEdgeKind.Impassable, 0, CFixedPoint.Zero) };
		cyp.Edges = edges.ToArray();
		Assert.True(CStrandedLand.Run(state, cyp));
		Assert.Equal(Fin, cyp.Controller);
	}

	[Fact]
	public void With_every_neighbour_in_no_area_it_goes_to_the_enemy_holding_the_first_where_every_enemy_is_that_one()
	{
		CGameState state = World(neighbourInfrastructure: 1);
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
	}

	[Fact]
	public void With_every_neighbour_in_no_area_a_neutral_holding_the_first_keeps_it()
	{
		// The enemy beside it is not the first neighbour's holder.
		CGameState state = World(neighbourInfrastructure: 1);
		state.Province(Pecenga).Controller = Swe;
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
	}

	/// <summary>
	/// The clock set to the hour the blocks are looked at: hour 1 of 1 January 1942, day nought of its year. The world's
	/// own hour, hour nought of 11 December, the 344th day, is not one.
	/// </summary>
	private static CGameState Weekly(CGameState state)
	{
		Assert.False(CStrandedLand.IsWeeklyHour(state));
		state.SetClock(new CDate(1942, 1, 1).DayNumber * (long)CGameState.HoursPerDay + 1);
		Assert.True(CStrandedLand.IsWeeklyHour(state));
		return state;
	}

	[Fact]
	public void The_blocks_are_looked_at_only_at_the_weekly_hour_of_the_agents_areas()
	{
		// Hour 1 of every seventh day of the year from 1 January, and no other.
		CGameState state = World();
		state.SetClock(new CDate(1942, 1, 8).DayNumber * (long)CGameState.HoursPerDay + 1);
		Assert.True(CStrandedLand.IsWeeklyHour(state));
		state.SetClock(new CDate(1942, 1, 8).DayNumber * (long)CGameState.HoursPerDay + 2);
		Assert.False(CStrandedLand.IsWeeklyHour(state));
		state.SetClock(new CDate(1942, 1, 9).DayNumber * (long)CGameState.HoursPerDay + 1);
		Assert.False(CStrandedLand.IsWeeklyHour(state));
		// 31 December 1942 is the 364th day: a week's hour, and 1 January 1943 the next, a day after.
		state.SetClock(new CDate(1942, 12, 31).DayNumber * (long)CGameState.HoursPerDay + 1);
		Assert.True(CStrandedLand.IsWeeklyHour(state));

		// A block of two among one enemy, and a province between two enemies: kept at any other hour, as the original
		// keeps them, and handed over at the week's.
		state = World(neighbourInfrastructure: 1);
		state.Province(Titovka).Controller = Sov;
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.False(CStrandedLand.Run(state, state.Province(Titovka)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.True(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Titovka).Controller);
		state = TwoEnemies(Eng, Eng);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.True(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
	}

	[Fact]
	public void Two_provinces_of_one_side_in_no_area_side_by_side_among_enemies_go_together()
	{
		// Titovka the Soviet Union's again, of one level as Cyp: the two are one block, Finland's Pecenga all around it.
		CGameState state = Weekly(World(neighbourInfrastructure: 1));
		state.Province(Titovka).Controller = Sov;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Fin, state.Province(Titovka).Controller);
		// The same from the block's other province, the later one in the hour's order.
		state = Weekly(World(neighbourInfrastructure: 1));
		state.Province(Titovka).Controller = Sov;
		Assert.True(CStrandedLand.Run(state, state.Province(Titovka)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Fin, state.Province(Titovka).Controller);
	}

	[Fact]
	public void A_block_in_no_area_is_kept_by_a_province_of_it_beside_its_own_ground_in_an_area()
	{
		// Kurtti, the Soviet Union's and of one level, joins Cyp to Murmansk, Soviet ground of two levels.
		CGameState state = Weekly(World(neighbourInfrastructure: 1));
		Join(state, Cyp, Kurtti);
		Join(state, Kurtti, Cyp);
		Join(state, Kurtti, Murmansk);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.False(CStrandedLand.Run(state, state.Province(Kurtti)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.Equal(Sov, state.Province(Kurtti).Controller);
		// Murmansk Finland's: Kurtti goes to it by the original's rule, and keeps nothing; Cyp goes with Finland's Pecenga.
		state = Weekly(World(neighbourInfrastructure: 1));
		Join(state, Cyp, Kurtti);
		Join(state, Kurtti, Cyp);
		Join(state, Kurtti, Murmansk);
		state.Province(Murmansk).Controller = Fin;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Sov, state.Province(Kurtti).Controller);
		Assert.True(CStrandedLand.Run(state, state.Province(Kurtti)));
		Assert.Equal(Fin, state.Province(Kurtti).Controller);
	}

	/// <summary>
	/// Cyp as Ghat: every neighbour in no area, held by two enemies of its holder - Finland and Britain, both at war with
	/// the Soviet Union. Kurtti and Kandalaksa, held as given, are joined to Cyp after Pecenga and Titovka.
	/// </summary>
	private static CGameState TwoEnemies(CCountryTag kurtti, CCountryTag kandalaksa)
	{
		CGameState state = World(neighbourInfrastructure: 1, kurtti: kurtti, kandalaksa: kandalaksa);
		Join(state, Cyp, Kurtti);
		Join(state, Cyp, Kandalaksa);
		return state;
	}

	[Fact]
	public void With_every_neighbour_in_no_area_and_two_enemies_beside_it_the_one_holding_the_most_takes_it()
	{
		// Finland holds Pecenga, the first; Britain Titovka, Kurtti and Kandalaksa.
		CGameState state = Weekly(TwoEnemies(Eng, Eng));
		state.Province(Titovka).Controller = Eng;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Eng, state.Province(Cyp).Controller);
		Assert.Equal(Sov, state.Province(Cyp).Owner);
		// Finland three to Britain's one, Britain's in the middle of the walk.
		state = Weekly(TwoEnemies(Eng, Fin));
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
	}

	[Fact]
	public void With_every_neighbour_in_no_area_and_two_enemies_holding_as_many_the_one_met_first_takes_it()
	{
		// Pecenga and Titovka Finland's, Kurtti and Kandalaksa Britain's: two each, Finland's met first.
		CGameState state = Weekly(TwoEnemies(Eng, Eng));
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		// Britain holding Pecenga, the first in the walk, and Kandalaksa: still two each, Britain's met first.
		state = Weekly(TwoEnemies(Fin, Eng));
		state.Province(Pecenga).Controller = Eng;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Eng, state.Province(Cyp).Controller);
	}

	[Fact]
	public void With_every_neighbour_in_no_area_and_two_enemies_beside_it_a_neighbour_of_its_own_beside_its_ground_keeps_it()
	{
		// Britain's three to Finland's one, and Kandalaksa the Soviet Union's own, last in the walk, beside Murmansk.
		CGameState state = Weekly(TwoEnemies(Eng, Sov));
		state.Province(Titovka).Controller = Eng;
		state.Province(Pecenga).Controller = Eng;
		state.Province(Kurtti).Controller = Fin;
		Join(state, Kandalaksa, Murmansk);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		// Beside nothing else, Kandalaksa is stranded with Cyp, and Britain takes both.
		state = Weekly(TwoEnemies(Eng, Sov));
		state.Province(Titovka).Controller = Eng;
		state.Province(Pecenga).Controller = Eng;
		state.Province(Kurtti).Controller = Fin;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Eng, state.Province(Cyp).Controller);
		Assert.Equal(Eng, state.Province(Kandalaksa).Controller);
	}

	[Fact]
	public void With_every_neighbour_in_no_area_one_enemy_not_holding_the_first_still_keeps_it()
	{
		// The original's, kept, at any hour and at the week's: a neutral holds the first, one enemy the other three.
		CGameState state = TwoEnemies(Fin, Fin);
		state.Province(Pecenga).Controller = Swe;
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.False(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
	}

	[Fact]
	public void The_sea_and_land_nobody_owns_are_left_alone()
	{
		CGameState state = World();
		Assert.False(CStrandedLand.Run(state, state.Province(Sea)));
		state.Province(Cyp).Owner = null;
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
	}
}
