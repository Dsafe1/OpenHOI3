using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Land in no area handed to the enemy beside it, in each province's hour, against <c>docs/mechanics/war.md</c>, section
/// 11. The map is Cyp's at the Day of Infamy: a Soviet province of one level of infrastructure on the coast, and beside it
/// Finland's own ground and Soviet ground Finland holds, each of two levels. Every world is an enhanced game's with the
/// choice <c>stranded_land_blocks</c>, which the blocks are; the original's rule is the same in any game, and the last
/// tests hold the blocks' cases to it without the choice and in a faithful game.
/// </summary>
public class StrandedLandTests
{
	private static readonly CCountryTag Sov = new("SOV");
	private static readonly CCountryTag Fin = new("FIN");
	private static readonly CCountryTag Swe = new("SWE");
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CCountryTag Kar = new("KAR");
	private static readonly CCountryTag Reb = new(CRebelFactions.Rebels);

	private const int Cyp = 1;
	private const int Sea = 2;
	private const int Pecenga = 3;
	private const int Titovka = 4;
	private const int Murmansk = 5;
	private const int Kurtti = 6;
	private const int Kandalaksa = 7;
	private const int Salla = 8;
	private const int Hull = 9;
	private const int Kemi = 10;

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
	/// Cyp beside the sea, Pecenga and Titovka; Murmansk, Kurtti and Kandalaksa beside nothing until a test joins them,
	/// and three provinces of two levels, each in an area of its own, to anchor a side to: Finland's Salla, Britain's Hull
	/// and Sweden's Kemi. Britain is at war with the Soviet Union beside Finland, and holds no land near until a test gives
	/// it some; Karelia is the Soviet Union's puppet and at war with nobody.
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
			Land(Salla, Fin, Fin, 2),
			Land(Hull, Eng, Eng, 2),
			Land(Kemi, Swe, Swe, 2),
		};
		CCountry karelia = Country(Kar, 0);
		karelia.Overlord = Sov;
		var state = new CGameState(new CDate(1941, 12, 11), provinces,
			new[] { Country(Sov, Murmansk), Country(Fin, Pecenga), Country(Swe, Kemi), Country(Eng, Hull), karelia, Country(Reb, 0) },
			buildings: CTestRoads.With(), wars: atWar ? new[] { war } : null);
		state.Rules.CopyFrom(Enhanced);
		return state;
	}

	/// <summary>An enhanced game's rules with the choice <c>stranded_land_blocks</c>: every world's but where a test says.</summary>
	private static CRules Enhanced => new(Array.Empty<EFix>(), new[] { EChoice.StrandedLandBlocks });

	/// <summary>An enhanced game's rules whose mod does not name the choice: every fix, and no block.</summary>
	private static CRules EnhancedWithoutChoice => new(Array.Empty<EFix>());

	/// <summary>The faithful game's rules: no fix and no choice.</summary>
	private static CRules Faithful => new();

	private static void Join(CGameState state, int from, int to)
	{
		CProvince province = state.Province(from);
		var edges = new List<CProvinceEdge>(province.Edges) { new(to, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero) };
		province.Edges = edges.ToArray();
	}

	/// <summary>
	/// Finland's and Britain's land in no area anchored: Pecenga joined to Salla, and Kurtti and Kandalaksa, where Finland
	/// or Britain holds them, to Salla or Hull. Titovka, Finland's or Britain's, is anchored through Pecenga, the two
	/// fighting side by side.
	/// </summary>
	private static CGameState Anchored(CGameState state)
	{
		Join(state, Pecenga, Salla);
		foreach (int id in new[] { Kurtti, Kandalaksa })
		{
			if (state.Province(id).Controller == Fin)
			{
				Join(state, id, Salla);
			}
			else if (state.Province(id).Controller == Eng)
			{
				Join(state, id, Hull);
			}
		}
		return state;
	}

	/// <summary>
	/// The clock set to the hour the blocks are looked at: hour 1 of 1 January 1942, day nought of its year. The world's
	/// own hour, hour nought of 11 December, the 344th day, is not one.
	/// </summary>
	private static CGameState Weekly(CGameState state)
	{
		Assert.False(CAgentWeek.IsWeeklyHour(state));
		state.SetClock(new CDate(1942, 1, 1).DayNumber * (long)CGameState.HoursPerDay + 1);
		Assert.True(CAgentWeek.IsWeeklyHour(state));
		return state;
	}

	/// <summary>
	/// Cyp as Ghat: every neighbour in no area, held by two enemies of its holder - Finland and Britain, both at war with
	/// the Soviet Union. Kurtti and Kandalaksa, held as given and joined back, are joined to Cyp after Pecenga and Titovka.
	/// </summary>
	private static CGameState TwoEnemies(CCountryTag kurtti, CCountryTag kandalaksa)
	{
		CGameState state = World(neighbourInfrastructure: 1, kurtti: kurtti, kandalaksa: kandalaksa);
		Join(state, Cyp, Kurtti);
		Join(state, Cyp, Kandalaksa);
		Join(state, Kurtti, Cyp);
		Join(state, Kandalaksa, Cyp);
		return state;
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
		// The original's, every hour, anchored or not.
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

	[Fact]
	public void The_blocks_are_looked_at_only_at_the_weekly_hour_of_the_agents_areas()
	{
		// Hour 1 of every seventh day of the year from 1 January, and no other.
		CGameState state = World();
		state.SetClock(new CDate(1942, 1, 8).DayNumber * (long)CGameState.HoursPerDay + 1);
		Assert.True(CAgentWeek.IsWeeklyHour(state));
		state.SetClock(new CDate(1942, 1, 8).DayNumber * (long)CGameState.HoursPerDay + 2);
		Assert.False(CAgentWeek.IsWeeklyHour(state));
		state.SetClock(new CDate(1942, 1, 9).DayNumber * (long)CGameState.HoursPerDay + 1);
		Assert.False(CAgentWeek.IsWeeklyHour(state));
		// 31 December 1942 is the 364th day: a week's hour, and 1 January 1943 the next, a day after.
		state.SetClock(new CDate(1942, 12, 31).DayNumber * (long)CGameState.HoursPerDay + 1);
		Assert.True(CAgentWeek.IsWeeklyHour(state));

		// A block of two among one enemy, and a province between two enemies: kept at any other hour, as the original
		// keeps them, and handed over at the week's.
		state = Anchored(World(neighbourInfrastructure: 1));
		state.Province(Titovka).Controller = Sov;
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.False(CStrandedLand.Run(state, state.Province(Titovka)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.True(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Titovka).Controller);
		state = Anchored(TwoEnemies(Eng, Eng));
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.True(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
	}

	[Fact]
	public void Two_provinces_of_one_side_in_no_area_side_by_side_among_enemies_go_together()
	{
		// Titovka the Soviet Union's again, of one level as Cyp: the two are one block, Finland's Pecenga all around it.
		CGameState state = Weekly(Anchored(World(neighbourInfrastructure: 1)));
		state.Province(Titovka).Controller = Sov;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Fin, state.Province(Titovka).Controller);
		// The same from the block's other province, the later one in the hour's order.
		state = Weekly(Anchored(World(neighbourInfrastructure: 1)));
		state.Province(Titovka).Controller = Sov;
		Assert.True(CStrandedLand.Run(state, state.Province(Titovka)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Fin, state.Province(Titovka).Controller);
	}

	[Fact]
	public void A_tie_is_answered_by_the_walk_from_the_blocks_lowest_numbered_province_wherever_it_began()
	{
		// Cyp and Titovka the Soviet Union's; Titovka's ways out Kurtti, Britain's, first. From Cyp the walk meets
		// Finland's Pecenga first, from Titovka Britain's Kurtti: one each, and the walk from Cyp, the lower, decides.
		CGameState state = Weekly(Anchored(World(neighbourInfrastructure: 1, kurtti: Eng)));
		state.Province(Titovka).Controller = Sov;
		state.Province(Titovka).Edges = new[]
		{
			new CProvinceEdge(Kurtti, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero),
			new CProvinceEdge(Cyp, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero),
			new CProvinceEdge(Pecenga, EProvinceEdgeKind.Plain, 0, CFixedPoint.Zero),
		};
		Assert.True(CStrandedLand.Run(state, state.Province(Titovka)));
		Assert.Equal(Fin, state.Province(Titovka).Controller);
		Assert.Equal(Fin, state.Province(Cyp).Controller);
	}

	[Fact]
	public void A_province_of_the_block_whose_holder_is_not_at_war_with_the_taker_stays()
	{
		// Titovka Karelia's, the Soviet Union's puppet and at war with nobody: one block with Cyp, which goes alone.
		CGameState state = Weekly(Anchored(World(neighbourInfrastructure: 1)));
		state.Province(Titovka).Controller = Kar;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Kar, state.Province(Titovka).Controller);
	}

	[Fact]
	public void A_block_in_no_area_is_kept_by_a_province_of_it_beside_its_own_ground_in_an_area()
	{
		// Kurtti, the Soviet Union's and of one level, joins Cyp to Murmansk, Soviet ground of two levels.
		CGameState state = Weekly(Anchored(World(neighbourInfrastructure: 1)));
		Join(state, Cyp, Kurtti);
		Join(state, Kurtti, Cyp);
		Join(state, Kurtti, Murmansk);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.False(CStrandedLand.Run(state, state.Province(Kurtti)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.Equal(Sov, state.Province(Kurtti).Controller);
		// Murmansk Finland's: Kurtti goes to it by the original's rule, and keeps nothing; Cyp goes with Finland's Pecenga.
		state = Weekly(Anchored(World(neighbourInfrastructure: 1)));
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

	[Fact]
	public void A_province_of_the_block_beside_a_neutrals_ground_in_an_area_keeps_nothing_and_goes_with_it()
	{
		// Titovka the Soviet Union's, beside Sweden's Kemi: it stays every hour, as the original's, but a neutral's ground
		// keeps no block, so at the week's hour it is walked on and goes with Cyp to Finland.
		CGameState state = Anchored(World(neighbourInfrastructure: 1));
		state.Province(Titovka).Controller = Sov;
		Join(state, Titovka, Kemi);
		Assert.False(CStrandedLand.Run(state, state.Province(Titovka)));
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.True(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Fin, state.Province(Titovka).Controller);
	}

	[Fact]
	public void Two_blocks_stranded_against_each_other_leave_each_other_where_they_are()
	{
		// Cyp and Titovka the Soviet Union's, Pecenga and Kurtti Finland's, all of one level, and neither side's land
		// joined to an area of its side: nothing is anchored, and nothing moves.
		CGameState Pocket()
		{
			CGameState pocket = Weekly(World(neighbourInfrastructure: 1, kurtti: Fin));
			pocket.Province(Titovka).Controller = Sov;
			Join(pocket, Pecenga, Kurtti);
			Join(pocket, Kurtti, Pecenga);
			return pocket;
		}
		CGameState state = Pocket();
		foreach (int id in new[] { Cyp, Pecenga, Titovka, Kurtti })
		{
			Assert.False(CStrandedLand.Run(state, state.Province(id)));
		}
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.Equal(Sov, state.Province(Titovka).Controller);
		Assert.Equal(Fin, state.Province(Pecenga).Controller);
		Assert.Equal(Fin, state.Province(Kurtti).Controller);
		// Finland's block joined to Salla: anchored, it takes the Soviet block.
		state = Pocket();
		Join(state, Kurtti, Salla);
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		Assert.Equal(Fin, state.Province(Titovka).Controller);
	}

	[Fact]
	public void The_rebels_holding_stranded_land_lose_it_and_never_take_it_by_the_block()
	{
		// Without the fix rebels_leave_stranded_land, whose own tests are below. The rebels hold Cyp, between Finland's
		// Pecenga and Britain's Titovka: kept every hour, as the original keeps it, and at the week's hour one each,
		// Finland's met first.
		var rules = new CRules(new[] { EFix.RebelsLeaveStrandedLand }, new[] { EChoice.StrandedLandBlocks });
		CGameState state = Anchored(World(neighbourInfrastructure: 1));
		state.Rules.CopyFrom(rules);
		state.Province(Cyp).Controller = Reb;
		state.Province(Titovka).Controller = Eng;
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.True(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		// The rebels holding Pecenga, first, and Finland Titovka: the rebels are no anchor, so Finland's is the only
		// enemy counted and the first, and takes Cyp at the week's hour.
		state = Anchored(World(neighbourInfrastructure: 1));
		state.Rules.CopyFrom(rules);
		state.Province(Pecenga).Controller = Reb;
		Join(state, Titovka, Salla);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.True(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
	}

	[Fact]
	public void With_every_neighbour_in_no_area_and_two_enemies_beside_it_the_one_holding_the_most_takes_it()
	{
		// Finland holds Pecenga, the first; Britain Titovka, Kurtti and Kandalaksa.
		CGameState state = TwoEnemies(Eng, Eng);
		state.Province(Titovka).Controller = Eng;
		state = Weekly(Anchored(state));
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Eng, state.Province(Cyp).Controller);
		Assert.Equal(Sov, state.Province(Cyp).Owner);
		// Finland three to Britain's one, Britain's in the middle of the walk.
		state = Weekly(Anchored(TwoEnemies(Eng, Fin)));
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
	}

	[Fact]
	public void With_every_neighbour_in_no_area_and_two_enemies_holding_as_many_the_one_met_first_takes_it()
	{
		// Pecenga and Titovka Finland's, Kurtti and Kandalaksa Britain's: two each, Finland's met first.
		CGameState state = Weekly(Anchored(TwoEnemies(Eng, Eng)));
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		// Britain holding Pecenga, the first in the walk, and Kandalaksa: still two each, Britain's met first.
		state = TwoEnemies(Fin, Eng);
		state.Province(Pecenga).Controller = Eng;
		state = Weekly(Anchored(state));
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Eng, state.Province(Cyp).Controller);
	}

	[Fact]
	public void With_every_neighbour_in_no_area_and_two_enemies_beside_it_a_neighbour_of_its_own_beside_its_ground_keeps_it()
	{
		// Britain's two to Finland's one, and Kandalaksa the Soviet Union's own, last in the walk, beside Murmansk.
		CGameState state = TwoEnemies(Eng, Sov);
		state.Province(Titovka).Controller = Eng;
		state.Province(Pecenga).Controller = Eng;
		state.Province(Kurtti).Controller = Fin;
		Join(state, Kandalaksa, Murmansk);
		state = Weekly(Anchored(state));
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		// Beside nothing else, Kandalaksa is stranded with Cyp, and Britain takes both.
		state = TwoEnemies(Eng, Sov);
		state.Province(Titovka).Controller = Eng;
		state.Province(Pecenga).Controller = Eng;
		state.Province(Kurtti).Controller = Fin;
		state = Weekly(Anchored(state));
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
		state = Anchored(state);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.False(CStrandedLand.Run(Weekly(state), state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
	}

	[Fact]
	public void Without_the_choice_and_in_a_faithful_game_two_enemies_around_it_keep_it_where_it_is_at_the_weekly_hour_too()
	{
		foreach (CRules rules in new[] { EnhancedWithoutChoice, Faithful })
		{
			// Britain's three to Finland's one, as above, where the choice gives it to Britain.
			CGameState state = TwoEnemies(Eng, Eng);
			state.Province(Titovka).Controller = Eng;
			state = Weekly(Anchored(state));
			state.Rules.CopyFrom(rules);
			Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
			Assert.Equal(Sov, state.Province(Cyp).Controller);
			// Two each, where the choice gives it to Finland, met first.
			state = Weekly(Anchored(TwoEnemies(Eng, Eng)));
			state.Rules.CopyFrom(rules);
			Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
			Assert.Equal(Sov, state.Province(Cyp).Controller);
		}
	}

	[Fact]
	public void Without_the_choice_and_in_a_faithful_game_a_block_keeps_itself_where_it_is_at_the_weekly_hour_too()
	{
		foreach (CRules rules in new[] { EnhancedWithoutChoice, Faithful })
		{
			// Cyp and Titovka the Soviet Union's among Finland's Pecenga: each keeps the other, from either end.
			foreach (int start in new[] { Cyp, Titovka })
			{
				CGameState state = Weekly(Anchored(World(neighbourInfrastructure: 1)));
				state.Rules.CopyFrom(rules);
				state.Province(Titovka).Controller = Sov;
				Assert.False(CStrandedLand.Run(state, state.Province(start)));
				Assert.Equal(Sov, state.Province(Cyp).Controller);
				Assert.Equal(Sov, state.Province(Titovka).Controller);
			}
			// Titovka beside Sweden's Kemi keeps Cyp, as the original's: a friend's province beside it.
			CGameState neutral = Weekly(Anchored(World(neighbourInfrastructure: 1)));
			neutral.Rules.CopyFrom(rules);
			neutral.Province(Titovka).Controller = Sov;
			Join(neutral, Titovka, Kemi);
			Assert.False(CStrandedLand.Run(neutral, neutral.Province(Cyp)));
			Assert.Equal(Sov, neutral.Province(Cyp).Controller);
			// The original's rule still acts every hour, the week's among them: one enemy holding the first goes as ever.
			CGameState single = Weekly(World(neighbourInfrastructure: 1));
			single.Rules.CopyFrom(rules);
			Assert.True(CStrandedLand.Run(single, single.Province(Cyp)));
			Assert.Equal(Fin, single.Province(Cyp).Controller);
		}
	}

	/// <summary>An enhanced game's rules but for <c>rebels_leave_stranded_land</c>.</summary>
	private static CRules WithoutRebelsFix => new(new[] { EFix.RebelsLeaveStrandedLand });

	[Fact]
	public void The_original_hands_land_in_no_area_to_a_rising_beside_it_and_never_takes_it_back()
	{
		foreach (CRules rules in new[] { Faithful, WithoutRebelsFix })
		{
			CGameState state = World(atWar: false);
			state.Rules.CopyFrom(rules);
			state.Province(Pecenga).Controller = Reb;
			state.Province(Titovka).Controller = Reb;
			Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
			Assert.Equal(Reb, state.Province(Cyp).Controller);
			state.Province(Pecenga).Controller = Sov;
			state.Province(Titovka).Controller = Sov;
			Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
			Assert.Equal(Reb, state.Province(Cyp).Controller);
		}
	}

	[Fact]
	public void Under_the_fix_the_rebels_are_handed_no_land_in_no_area()
	{
		// Beside their ground in an area, and beside theirs in none.
		foreach (int infrastructure in new[] { 2, 1 })
		{
			CGameState state = World(neighbourInfrastructure: infrastructure);
			state.Province(Pecenga).Controller = Reb;
			state.Province(Titovka).Controller = Reb;
			Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
			Assert.Equal(Sov, state.Province(Cyp).Controller);
			// A country at war with its holder still takes it, whichever of the two the walk meets last.
			state.Province(Pecenga).Controller = Fin;
			Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
			Assert.Equal(Fin, state.Province(Cyp).Controller);
		}
	}

	[Fact]
	public void Under_the_fix_land_the_rebels_hold_goes_back_to_its_owner_once_they_hold_no_ground_in_an_area_beside_it()
	{
		CGameState state = World(atWar: false);
		state.Province(Cyp).Controller = Reb;
		state.Province(Pecenga).Controller = Sov;
		state.Province(Titovka).Controller = Reb;
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Reb, state.Province(Cyp).Controller);
		state.Province(Titovka).Controller = Sov;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.False(CStrandedLand.Run(state, state.Province(Cyp)));
	}

	[Fact]
	public void Under_the_fix_it_goes_to_the_owners_enemy_beside_it_and_never_to_a_neutral()
	{
		// Finland, at war with the Soviet Union, holds all the ground beside it.
		CGameState state = World();
		state.Province(Cyp).Controller = Reb;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Fin, state.Province(Cyp).Controller);
		// At peace Finland is a neutral, though the rebels are its enemy.
		state = World(atWar: false);
		state.Province(Cyp).Controller = Reb;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		// Ground of the owner's own beside it comes before its enemy's.
		state = World();
		Join(state, Cyp, Murmansk);
		state.Province(Cyp).Controller = Reb;
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
	}

	[Fact]
	public void Under_the_fix_the_rebels_keep_land_in_no_area_while_a_land_unit_of_theirs_stands_in_it()
	{
		// An army of theirs keeps it; an air unit of theirs, or an army of its owner's, does not.
		foreach ((EUnitKind kind, CCountryTag of, bool kept) in new[]
			{ (EUnitKind.Division, Reb, true), (EUnitKind.Air, Reb, false), (EUnitKind.Division, Sov, false) })
		{
			CGameState state = World(atWar: false);
			state.Province(Cyp).Controller = Reb;
			var unit = new CUnit(kind, of) { Id = 100, Location = Cyp, Name = "u" };
			state.Country(of)!.Units.Add(unit);
			Assert.Equal(!kept, CStrandedLand.Run(state, state.Province(Cyp)));
			Assert.Equal(kept ? Reb : Sov, state.Province(Cyp).Controller);
			if (kept)
			{
				state.Country(of)!.Units.Remove(unit);
				state.RecheckPositions();
				Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
				Assert.Equal(Sov, state.Province(Cyp).Controller);
			}
		}
	}

	[Fact]
	public void Under_the_fix_two_provinces_the_rebels_hold_do_not_keep_each_other()
	{
		CGameState state = World(atWar: false, neighbourInfrastructure: 1);
		foreach (int id in new[] { Cyp, Pecenga, Titovka })
		{
			state.Province(id).Controller = Reb;
		}
		Assert.True(CStrandedLand.Run(state, state.Province(Cyp)));
		Assert.Equal(Sov, state.Province(Cyp).Controller);
		Assert.True(CStrandedLand.Run(state, state.Province(Pecenga)));
		Assert.Equal(Fin, state.Province(Pecenga).Controller);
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
