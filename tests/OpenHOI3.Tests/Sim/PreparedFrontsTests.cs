using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A mod's prepared fronts (<c>docs/mechanics/moving.md</c>, section 11.8) on a strip of six provinces: Germany holds 1 to
/// 3, Poland 4 to 6, and they are at peace.
/// </summary>
public sealed class PreparedFrontsTests
{
	private static CGameState World(string trigger, int least = 0, int most = 0, bool enhanced = true, CCountry? third = null, string? far = null)
	{
		CCountry Country(CCountryTag tag, int capital, string faction) => new()
		{
			Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = capital, Manpower = CFixedPoint.FromInt(100), Faction = faction,
		};
		var provinces = new List<CProvince>();
		for (int id = 0; id <= 6; id++)
		{
			CCountryTag? owner = id == 0 ? null : id < 4 ? ScriptWorld.Ger : ScriptWorld.Pol;
			provinces.Add(new CProvince(id, $"p{id}", isSea: false)
			{
				Owner = owner, Controller = owner, CentreX = id * 10, Continent = id == 6 ? far ?? "" : "",
				Neighbours = id == 0 ? System.Array.Empty<int>() : new[] { id - 1, id + 1 }.Where(n => n is >= 1 and <= 6).ToArray(),
			});
		}
		TestRoads.Pave(provinces);
		var state = new CGameState(new CDate(1939, 8, 1), provinces.ToArray(),
			new[] { Country(ScriptWorld.Ger, 1, "axis"), Country(ScriptWorld.Pol, 6, "allies"), third }.OfType<CCountry>().ToArray(), buildings: new[] { TestRoads.Infra })
		{
			MapWidth = 100000,
		};
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		}
		var front = new CPreparedFront("line") { MinDivisions = least, MaxDivisions = most };
		// One on the border, one behind it that nobody of Germany's faces.
		front.Provinces.Add(4);
		front.Provinces.Add(5);
		front.Trigger.Children.AddRange(ScriptWorld.Condition(trigger).Children);
		state.PreparedFronts.Add(front);
		CPreparedFronts.Refresh(state);
		return state;
	}

	private static Dictionary<int, CPreparedFrontHeld> Prepared(CGameState state) =>
		state.Country(ScriptWorld.Ger)!.UnitAi.PreparedProvinces;

	[Fact]
	public void Only_the_provinces_on_the_border_count_and_only_while_the_trigger_holds()
	{
		KeyValuePair<int, CPreparedFrontHeld> held = Assert.Single(Prepared(World("faction = axis", least: 6)));
		Assert.Equal(4, held.Key);
		Assert.Equal((1, 1), (held.Value.Faced, held.Value.Facing));
		Assert.Empty(Prepared(World("faction = allies", least: 6)));
	}

	[Fact]
	public void A_faithful_game_and_a_country_a_person_plays_have_none()
	{
		Assert.Empty(Prepared(World("always = yes", least: 6, enhanced: false)));
		CGameState state = World("always = yes", least: 6);
		state.Played.Add(ScriptWorld.Ger);
		CPreparedFronts.Refresh(state);
		Assert.Empty(Prepared(state));
	}

	[Fact]
	public void A_province_the_country_took_is_a_front_no_more_and_the_next_one_is()
	{
		CGameState state = World("always = yes", least: 6);
		state.Province(4).Controller = ScriptWorld.Ger;
		CPreparedFronts.Refresh(state);
		Assert.Equal(5, Assert.Single(Prepared(state)).Key);
	}

	[Theory]
	// Of an entry of 20 to 30 over four provinces: a share of each for those an area faces.
	[InlineData(4, 3000, 20000)]
	[InlineData(4, 25000, 25000)]
	[InlineData(4, 58000, 30000)]
	[InlineData(2, 3000, 10000)]
	[InlineData(2, 58000, 15000)]
	public void What_the_fronts_call_for_is_held_between_the_two_figures(int counted, long sum, long expected)
	{
		var held = new CPreparedFrontHeld(new CPreparedFront("line") { MinDivisions = 20, MaxDivisions = 30 }, Faced: 4, Facing: 3, Least: 20);
		Assert.Equal(expected, CPreparedFronts.Clamp(held, sum, counted));
	}

	[Fact]
	public void With_no_most_a_long_front_calls_for_what_it_did()
	{
		var held = new CPreparedFrontHeld(new CPreparedFront("line") { MinDivisions = 20 }, Faced: 4, Facing: 3, Least: 20);
		Assert.Equal(58000, CPreparedFronts.Clamp(held, 58000, 4));
	}

	[Fact]
	public void The_least_is_shared_over_the_positions_on_the_border()
	{
		CGameState state = World("always = yes", least: 7);
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		var positions = new List<CPosition> { new(2, 10_000), new(3, 1_000) };
		Assert.Equal(new Dictionary<int, int> { [3] = 7 }, CPreparedFronts.LeastAt(state, germany, positions));
		// With Poland's 1 beside Germany's 2 there are two positions, the odd one to the first.
		state.Province(1).Controller = ScriptWorld.Pol;
		state.PreparedFronts[0].Provinces.Add(1);
		CPreparedFronts.Refresh(state);
		Assert.Equal(new Dictionary<int, int> { [2] = 4, [3] = 3 }, CPreparedFronts.LeastAt(state, germany, positions));
	}

	[Fact]
	public void The_line_goes_to_the_least_first_with_what_nobody_wants_and_then_from_the_fullest()
	{
		// A quiet front holds position 1 to 2 of a line of 12: ten are wanted nowhere.
		var positions = new List<CPosition> { new(1, 10_000) { Want = 2, Cap = 2 }, new(2, 0) { Cap = 20 }, new(3, 0) { Cap = 20 } };
		var least = new Dictionary<int, int> { [2] = 5, [3] = 4 };
		CLineFill.RaiseToLeast(positions, 12, least);
		Assert.Equal(new[] { 2, 5, 4 }, positions.Select(position => position.Want));
		// Of a line of 7 all wanted at 1, the least is made up from there as far as it goes.
		positions = new List<CPosition> { new(1, 10_000) { Want = 7, Cap = 20 }, new(2, 0) { Cap = 20 }, new(3, 0) { Cap = 20 } };
		CLineFill.RaiseToLeast(positions, 7, least);
		Assert.Equal(new[] { 0, 5, 2 }, positions.Select(position => position.Want));
	}

	[Theory]
	[InlineData(21, 24, 0, 4)]
	[InlineData(21, 24, 6, 6)]
	[InlineData(3, 24, 0, 3)]
	public void The_garrisons_leave_the_line_its_least(int garrisons, int divisions, int brigaded, int expected)
	{
		var least = new Dictionary<int, int> { [2] = 10, [3] = 10 };
		Assert.Equal(expected, CPreparedFronts.MostGarrisons(garrisons, divisions, brigaded, least));
		Assert.Equal(garrisons, CPreparedFronts.MostGarrisons(garrisons, divisions, brigaded, new Dictionary<int, int>()));
	}

	[Fact]
	public void A_country_named_by_its_tag_is_faced_wherever_it_holds_the_border()
	{
		CGameState state = World("always = yes", most: 3);
		state.PreparedFronts[0].Provinces.Clear();
		CPreparedFronts.Refresh(state);
		Assert.Empty(Prepared(state));
		state.PreparedFronts[0].Holders.Add(ScriptWorld.Pol);
		CPreparedFronts.Refresh(state);
		Assert.Equal(4, Assert.Single(Prepared(state)).Key);
		state.Province(3).Controller = ScriptWorld.Pol;
		CPreparedFronts.Refresh(state);
		Assert.Equal(3, Assert.Single(Prepared(state)).Key);
	}

	[Fact]
	public void The_least_is_let_go_while_an_enemy_holds_land_at_home_and_the_most_stays()
	{
		CGameState state = World("always = yes", least: 6, most: 8);
		state.PreparedFronts[0].Provinces.Add(3);
		// Held by a country it is at peace with, it is no invasion.
		state.Province(3).Controller = ScriptWorld.Pol;
		CPreparedFronts.Refresh(state);
		Assert.Equal(6, Assert.Single(Prepared(state)).Value.Least);
		var war = new CWar("war");
		war.Attackers.Add(ScriptWorld.Pol);
		war.Defenders.Add(ScriptWorld.Ger);
		state.Wars.Add(war);
		CPreparedFronts.Refresh(state);
		// Land taken from another country, with no core of its own, is no home.
		Assert.Equal(6, Assert.Single(Prepared(state)).Value.Least);
		state.Province(3).AddCore(ScriptWorld.Ger);
		CPreparedFronts.Refresh(state);
		CPreparedFrontHeld held = Assert.Single(Prepared(state)).Value;
		Assert.Equal((0, 8), (held.Least, held.Front.MaxDivisions));
		Assert.Empty(CPreparedFronts.LeastAt(state, state.Country(ScriptWorld.Ger)!, new List<CPosition> { new(2, 10_000) }));
	}

	private static CUnit Division(CGameState state, int location, CCountryTag? of = null)
	{
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		infantry.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(10));
		infantry.Stats.Values.Set("maximum_speed", CFixedPoint.FromInt(4));
		var unit = new CUnit(EUnitKind.Division, of ?? ScriptWorld.Ger) { Name = $"division at {location}", Location = location, Id = 70 + location };
		unit.SubUnits.Add(new CSubUnit(infantry) { Id = 170 + location, Unit = unit });
		CUnits.RebuildStats(unit.SubUnits[0]);
		unit.SubUnits[0].Strength = CFixedPoint.FromInt(10);
		unit.SubUnits[0].Highest = CFixedPoint.FromInt(10);
		unit.SuppliesReceived = CFixedPoint.One;
		state.Country(of ?? ScriptWorld.Ger)!.Units.Add(unit);
		state.ForgetPositions();
		return unit;
	}

	/// <summary>Germany may walk through Poland, and holds the far end of the strip.</summary>
	private static CGameState Through(int least)
	{
		CGameState state = World("always = yes", least: least);
		CGameState.Status(state.Country(ScriptWorld.Ger)!, state.Country(ScriptWorld.Pol)!).HasMilitaryAccess = true;
		state.Province(6).Controller = ScriptWorld.Ger;
		CPreparedFronts.Refresh(state);
		return state;
	}

	[Fact]
	public void No_division_is_sent_into_or_through_the_country_faced_with_a_least()
	{
		CGameState state = Through(least: 6);
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		CUnit unit = Division(state, 3);
		Assert.Equal(new[] { ScriptWorld.Pol }, germany.UnitAi.ClosedLands);
		Assert.False(CAiMoves.CanReach(state, germany, unit, 6));
		Assert.False(CAiMoves.CanReach(state, germany, unit, 5));
		Assert.True(CAiMoves.CanReach(state, germany, unit, 1));
		// With no least figure the way through is as it was.
		CGameState open = Through(least: 0);
		Assert.True(CAiMoves.CanReach(open, open.Country(ScriptWorld.Ger)!, Division(open, 3), 6));
	}

	[Fact]
	public void One_standing_inside_is_sent_to_the_nearest_province_out_and_one_on_its_way_in_is_halted()
	{
		CGameState state = Through(least: 6);
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		CUnit inside = Division(state, 5);
		CUnit marching = Division(state, 3);
		marching.Path.AddRange(new[] { 4, 5, 6 });
		CUnit athome = Division(state, 2);
		athome.Path.Add(1);
		CPreparedFronts.LeadOut(state, germany);
		foreach (CCommand command in state.Outbox.ToList())
		{
			Assert.True(command.MayExecute(state));
			command.Execute(state);
		}
		Assert.Equal(new[] { 6 }, inside.Path);
		Assert.Empty(marching.Path);
		Assert.Equal(new[] { 1 }, athome.Path);
	}

	[Fact]
	public void Nothing_is_closed_once_the_two_are_at_war()
	{
		CGameState state = Through(least: 6);
		var war = new CWar("war");
		war.Attackers.Add(ScriptWorld.Ger);
		war.Defenders.Add(ScriptWorld.Pol);
		state.Wars.Add(war);
		CPreparedFronts.Refresh(state);
		Assert.Empty(state.Country(ScriptWorld.Ger)!.UnitAi.ClosedLands);
	}

	[Fact]
	public void An_allys_border_counts_only_where_the_entry_says_so_and_nobody_plays_the_ally()
	{
		Assert.Equal(new[] { 4 }, Prepared(WithItaly(fromAllies: false)).Keys);
		CGameState both = WithItaly(fromAllies: true);
		CCountry germany = both.Country(ScriptWorld.Ger)!;
		Assert.Equal(new[] { 4, 5 }, Prepared(both).Keys.Order());
		Assert.Equal((2, 2), (Prepared(both)[5].Faced, Prepared(both)[5].Facing));
		Assert.True(CPreparedFronts.IsHeldForAlly(both, germany, 6));
		Assert.False(CPreparedFronts.IsHeldForAlly(both, germany, 3));
		Assert.Equal(new[] { 4 }, Prepared(WithItaly(fromAllies: true, italy: "")).Keys);
		both.Played.Add(ScriptWorld.Ita);
		CPreparedFronts.Refresh(both);
		Assert.Equal(new[] { 4 }, Prepared(both).Keys);
		Assert.False(CPreparedFronts.IsHeldForAlly(both, germany, 6));
	}

	/// <summary>Italy, of Germany's faction, holds 6 at the far end: 5 borders it alone.</summary>
	private static CGameState WithItaly(bool fromAllies, string italy = "axis", bool atWar = true, string? far = null)
	{
		CGameState state = World("tag = GER", least: 6, third: new CCountry
		{
			Tag = ScriptWorld.Ita, Name = "ITA", DefinitionFile = "", Capital = 6, Faction = italy,
		}, far: far);
		state.Province(6).Owner = state.Province(6).Controller = ScriptWorld.Ita;
		state.PreparedFronts[0].FromAllies = fromAllies;
		if (atWar)
		{
			// Beside Germany, against a country far away.
			var war = new CWar("war");
			war.Attackers.AddRange(new[] { ScriptWorld.Ger, ScriptWorld.Ita });
			war.Defenders.Add(new CCountryTag("ENG"));
			state.Wars.Add(war);
		}
		CPreparedFronts.Refresh(state);
		return state;
	}

	[Fact]
	public void An_allys_border_on_another_continent_takes_no_share_and_is_not_opened()
	{
		CGameState state = WithItaly(fromAllies: true, atWar: false, far: "asia");
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		KeyValuePair<int, CPreparedFrontHeld> held = Assert.Single(Prepared(state));
		Assert.Equal((4, 1, 1), (held.Key, held.Value.Faced, held.Value.Facing));
		Assert.Empty(germany.UnitAi.HostLands);
		Assert.False(CPreparedFronts.IsHeldForAlly(state, germany, 6));
	}

	[Fact]
	public void An_allys_area_goes_to_the_theatre_that_takes_the_entry_and_from_any_other()
	{
		CGameState state = WithItaly(fromAllies: true);
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		CSupplyArea italian = CSupplyNetworks.Refresh(state).AreaOf(6)!;
		var groups = new List<CSupplyGroup> { italian.RegionGroup! };
		var other = new CTheatre(1, ScriptWorld.Ger);
		var east = new CTheatre(2, ScriptWorld.Ger);
		var front = new CFront { Enemy = ScriptWorld.Pol };
		front.Provinces.Add(3);
		germany.Strategy.Theatres.AddRange(new[] { other, east });
		List<CSupplyArea> Shared(CTheatre theatre, params CSupplyArea[] before)
		{
			var focus = new List<CSupplyArea>(before);
			CPreparedFronts.ShareFocus(state, germany, theatre, focus, groups);
			return focus;
		}
		// With no border of the country's own against the entry the areas stay as they are.
		Assert.Equal(new[] { italian }, Shared(other, italian));
		Assert.Empty(Shared(east));
		east.Fronts.Add(front);
		Assert.Empty(Shared(other, italian));
		Assert.Equal(new[] { italian }, Shared(east));
		Assert.Equal(new[] { italian }, Shared(east, italian));
		CSupplyArea own = CSupplyNetworks.Refresh(state).AreaOf(3)!;
		Assert.Equal(new[] { italian }, CPreparedFronts.AlliedAreas(state, germany, new List<CSupplyArea> { own, italian }));
		// Land to be reached by sea is no focus of it.
		groups.Clear();
		Assert.Empty(Shared(east));
	}

	[Theory]
	[InlineData(true, false, 1)]
	[InlineData(true, true, 2)]
	[InlineData(false, false, 2)]
	public void Allies_divisions_fill_no_place_of_a_front_that_counts_their_borders_unless_it_says_so(bool fromAllies, bool countAllies, int expected)
	{
		CGameState state = WithItaly(fromAllies: fromAllies);
		state.PreparedFronts[0].CountAllies = countAllies;
		CPreparedFronts.Refresh(state);
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		CUnit own = Division(state, 3);
		CUnit theirs = Division(state, 3, ScriptWorld.Ita);
		var agent = new CAgent(ScriptWorld.Ger, 1) { FrontierAtWar = true };
		agent.FocusAreas.Add(CSupplyNetworks.Refresh(state).AreaOf(6)!);
		int heading = 0, standing = 0;
		CPositionCount.Count(state, germany, new[] { own }, new[] { 3 }, _ => heading++, _ => standing++, divisionsOnly: true,
			withAllies: agent, ownAlone: CPreparedFronts.OwnAlone(state, germany));
		Assert.Equal((expected, expected), (heading, standing));
		Assert.Equal(3, theirs.Location);
	}

	[Fact]
	public void An_ally_at_peace_has_its_land_open_to_the_country_for_the_passes_alone()
	{
		CGameState state = WithItaly(fromAllies: true, atWar: false);
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		CCountry italy = state.Country(ScriptWorld.Ita)!;
		Assert.Equal(new[] { 4, 5 }, Prepared(state).Keys.Order());
		Assert.Equal(new[] { ScriptWorld.Ita }, germany.UnitAi.HostLands);
		Assert.True(CApproaches.MayOperateIn(state, germany, ScriptWorld.Ita));
		Assert.True(CApproaches.IsFriendly(state, germany, ScriptWorld.Ita));
		Assert.True(CFrontSearch.Allows(state, germany, CSupplyNetworks.Refresh(state).AreaOf(6)!, anyUnplayed: false, out _));
		// Not the other way round, and not the country faced.
		Assert.False(CApproaches.MayOperateIn(state, italy, ScriptWorld.Ger));
		Assert.False(CApproaches.MayOperateIn(state, germany, ScriptWorld.Pol));
		CHostLands.Close(state, CHostLands.Open(state));
		Assert.Empty(germany.UnitAi.HostLands);
		Assert.False(CApproaches.MayOperateIn(state, germany, ScriptWorld.Ita));
	}

	[Fact]
	public void No_land_is_opened_by_an_ally_at_war_beside_the_country_nor_by_an_entry_that_does_not_ask_for_it()
	{
		Assert.Empty(WithItaly(fromAllies: true).Country(ScriptWorld.Ger)!.UnitAi.HostLands);
		Assert.Empty(WithItaly(fromAllies: false, atWar: false).Country(ScriptWorld.Ger)!.UnitAi.HostLands);
		Assert.Empty(WithItaly(fromAllies: true, italy: "", atWar: false).Country(ScriptWorld.Ger)!.UnitAi.HostLands);
	}

	[Fact]
	public void A_hosts_land_that_touches_the_countrys_is_one_block_with_it_until_the_passes_are_over()
	{
		CGameState state = WithItaly(fromAllies: true, atWar: false);
		// Italy between Germany's 1 and 3, and at the far end: the two it touches are joined, the far one is a block apart.
		state.Province(2).Owner = state.Province(2).Controller = ScriptWorld.Ita;
		CSupplyNetwork network = CSupplyNetworks.Refresh(state, force: true);
		CSupplyGroup? home = network.AreaOf(1)!.RegionGroup;
		CSupplyGroup? theirs = network.AreaOf(2)!.RegionGroup;
		CSupplyGroup? far = network.AreaOf(6)!.RegionGroup;
		Assert.NotSame(home, theirs);
		Dictionary<CSupplyArea, CSupplyGroup?>? before = CHostLands.Open(state);
		CSupplyGroup joined = network.AreaOf(1)!.RegionGroup!;
		Assert.Same(joined, network.AreaOf(2)!.RegionGroup);
		Assert.Same(joined, network.AreaOf(3)!.RegionGroup);
		Assert.Equal(3, joined.Areas.Count);
		Assert.Same(far, network.AreaOf(6)!.RegionGroup);
		CHostLands.Close(state, before);
		Assert.Same(home, network.AreaOf(1)!.RegionGroup);
		Assert.Same(theirs, network.AreaOf(2)!.RegionGroup);
	}

	[Fact]
	public void The_file_reads_its_entries_and_reports_the_rest()
	{
		CScriptContext context = ScriptFixture.Context();
		CGameState state = ScriptWorld.State();
		List<CPreparedFront> read = CPreparedFrontReader.ReadFile(ScriptFixture.Parse(@"
			line = {
				facing = sudetenland
				facing = 4
				facing = ITA
				trigger = { faction = axis }
				min_divisions = 20
				max_divisions = 30
				from_allies = yes
				count_allies = yes
			}
			nowhere = { facing = nowhere min_divisions = 2 }
			no_figure = { facing = 4 }
			turned_round = { facing = 4 min_divisions = 5 max_divisions = 4 }
			misspelt = { facing = 4 min_divisons = 5 max_divisions = 4 }", context), state, context);
		Assert.Equal(new[] { "line", "misspelt" }, read.Select(front => front.Name));
		Assert.Equal(new[] { 1, 2, 4 }, read[0].Provinces);
		Assert.Equal(new[] { ScriptWorld.Ita }, read[0].Holders);
		Assert.Single(read[0].Trigger.Children);
		Assert.True(read[0].FromAllies);
		Assert.True(read[0].CountAllies);
		Assert.False(read[1].FromAllies);
		Assert.False(read[1].CountAllies);
		Assert.Equal((20, 30), (read[0].MinDivisions, read[0].MaxDivisions));
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownName));
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey));
		Assert.Equal(3, ScriptFixture.Of(context, EScriptProblem.WrongShape).Length);
	}
}
