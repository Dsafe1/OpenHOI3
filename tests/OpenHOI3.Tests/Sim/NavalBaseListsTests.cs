using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A country's naval bases kept until the map moves (<c>CNavalBaseLists</c>; <c>docs/performance.md</c>, section 16): after
/// every change that can move them - a base built, destroyed or finished, a province taken, given back or captured with
/// its base, a save's load setting the controlled lists' order afresh - the kept list is the one worked out from the map
/// alone, and a base damaged leaves it as it was.
/// </summary>
public sealed class NavalBaseListsTests
{
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CBuilding NavalBase = new(0, "naval_base", 10, "naval_capacity", CFixedPoint.One);

	private static CGameState World()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int id = 1; id <= 6; id++)
		{
			CCountryTag holder = id <= 4 ? Fra : Ger;
			provinces.Add(new CProvince(id, $"P{id}", isSea: false) { Owner = holder, Controller = holder, ControlOrder = id });
		}
		foreach (int id in new[] { 2, 4, 5 })
		{
			provinces[id].SetBuildingLevel(NavalBase, CFixedPoint.FromInt(2));
		}
		var countries = new[]
		{
			new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Capital = 1 },
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 5 },
		};
		return new CGameState(new CDate(1940, 1, 1), provinces, countries, new[] { NavalBase }) { CheckKept = true };
	}

	/// <summary>The bases from the map alone: every province the country controls with a naval base built, in its list's order.</summary>
	private static int[] Fresh(CGameState state, CCountryTag tag)
	{
		return state.Provinces.Where(p => p.Controller == tag && p.BuildingMaxLevel(NavalBase) > CFixedPoint.Zero)
			.OrderBy(p => p.ControlOrder).ThenBy(p => p.Id).Select(p => p.Id).ToArray();
	}

	private static int[] Kept(CGameState state, CCountryTag tag) => CFleetBase.NavalBases(state, tag).Select(p => p.Id).ToArray();

	private static void Same(CGameState state)
	{
		Assert.Equal(Fresh(state, Fra), Kept(state, Fra));
		Assert.Equal(Fresh(state, Ger), Kept(state, Ger));
	}

	[Fact]
	public void The_kept_bases_are_the_maps_after_each_change_that_moves_them()
	{
		CGameState state = World();
		Same(state);
		Assert.Equal(new[] { 2, 4 }, Kept(state, Fra));

		// A base built where there was none.
		state.Province(3).SetBuildingLevel(NavalBase, CFixedPoint.One);
		Same(state);
		Assert.Equal(new[] { 2, 3, 4 }, Kept(state, Fra));

		// Captured with its base: off the loser's list, on the end of the taker's.
		CProvinceHands.SetController(state, state.Province(2), Ger);
		Same(state);
		Assert.Equal(new[] { 3, 4 }, Kept(state, Fra));
		Assert.Equal(new[] { 5, 2 }, Kept(state, Ger));

		// Given back: on the end of its list now, not where it stood.
		CProvinceHands.SetController(state, state.Province(2), Fra);
		Same(state);
		Assert.Equal(new[] { 3, 4, 2 }, Kept(state, Fra));

		// A base destroyed, and one raised by a building line's end.
		state.Province(4).SetBuildingLevel(NavalBase, CFixedPoint.Zero);
		state.Province(6).SetBuildingMaxLevel(NavalBase, CFixedPoint.One);
		Same(state);
		Assert.Equal(new[] { 3, 2 }, Kept(state, Fra));
		Assert.Equal(new[] { 5, 6 }, Kept(state, Ger));
	}

	[Fact]
	public void A_base_damaged_to_nothing_working_is_still_a_base()
	{
		CGameState state = World();
		Assert.Equal(new[] { 2, 4 }, Kept(state, Fra));
		int built = state.BuiltChanges;

		state.Province(2).SetBuildingCurrentLevel(NavalBase, CFixedPoint.Zero);

		Assert.Equal(built, state.BuiltChanges);
		Same(state);
		Assert.Equal(new[] { 2, 4 }, Kept(state, Fra));
	}

	[Fact]
	public void A_loads_new_order_of_the_controlled_lists_makes_them_again()
	{
		CGameState state = World();
		Assert.Equal(new[] { 2, 4 }, Kept(state, Fra));

		// As the save's loader does: the places set without a change of hands, and the lists kept in their order dropped.
		state.Province(4).ControlOrder = 0;
		state.ControlledLists = null;
		state.NavalBaseLists = null;

		Same(state);
		Assert.Equal(new[] { 4, 2 }, Kept(state, Fra));
	}

	[Fact]
	public void The_check_throws_where_the_map_moved_behind_the_kept_lists_back()
	{
		CGameState state = World();
		Assert.Equal(new[] { 2, 4 }, Kept(state, Fra));

		// A place changed with nothing told: what no writer in play does.
		state.Province(4).ControlOrder = 0;

		Assert.Throws<InvalidOperationException>(() => Kept(state, Fra));
	}

	[Fact]
	public void A_fleet_with_no_base_finds_one_built_after_it_last_looked()
	{
		CGameState state = World();
		state.Province(2).SetBuildingLevel(NavalBase, CFixedPoint.Zero);
		state.Province(4).SetBuildingLevel(NavalBase, CFixedPoint.Zero);
		CCountry france = state.Country(Fra)!;
		var fleet = new CUnit(EUnitKind.Navy, Fra) { Location = 1, Base = 0 };
		CFleetBase.Check(state, france, fleet);
		Assert.Equal(0, fleet.Base);

		state.Province(3).SetBuildingLevel(NavalBase, CFixedPoint.One);
		CFleetBase.Check(state, france, fleet);

		Assert.Equal(3, fleet.Base);
	}
}
