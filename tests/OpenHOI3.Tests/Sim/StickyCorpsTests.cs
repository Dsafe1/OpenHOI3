using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The choice <c>front_sectors</c> keeping a division with its corps (<c>docs/mechanics/sectors.md</c>, section 6): a row of
/// provinces 100 of the game's kilometres apart, province N at N x 100.
/// </summary>
public sealed class StickyCorpsTests
{
	private static readonly CCountryTag Ger = new("GER");

	private int _nextId;

	private static CGameState World(int width = 100000, int share = 250)
	{
		var provinces = new CProvince[21];
		for (int id = 0; id < provinces.Length; id++)
		{
			provinces[id] = new CProvince(id, $"p{id}", isSea: false) { Owner = Ger, Controller = Ger, CentreX = id * 25 };
		}
		var germany = new CCountry { Tag = Ger, Name = "GER", DefinitionFile = "", Capital = 1 };
		var state = new CGameState(new CDate(1936, 1, 1), provinces, new[] { germany }) { MapWidth = width };
		state.Defines.Set("military", CStickyCorps.ShareDefine, new CFixedPoint(share));
		state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>(), new[] { EChoice.FrontSectors }));
		return state;
	}

	private CUnit Corps(params int[] places)
	{
		var corps = new CUnit(EUnitKind.Corps, Ger) { Id = ++_nextId, Location = places[0] };
		foreach (int place in places)
		{
			corps.Children.Add(new CUnit(EUnitKind.Division, Ger) { Id = ++_nextId, Location = place, Parent = corps });
		}
		return corps;
	}

	private static CUnit? Better(CGameState state, CUnit unit, params CUnit[] commands)
	{
		return CStickyCorps.Better(state, unit, new List<CUnit>(commands), _ => true);
	}

	[Fact]
	public void A_division_leaves_its_corps_only_far_from_it_and_near_another()
	{
		CGameState state = World();
		CUnit own = Corps(1, 1, 7);
		CUnit lost = own.Children[2];
		// 600 from its sisters: a corps 150 away takes it, one 200 away does not.
		CUnit near = Corps(8, 8, 9, 9);
		Assert.Same(near, Better(state, lost, own, near));
		Assert.Null(Better(state, lost, own, Corps(9, 9)));
		// 400 away and no further, it stays whoever is beside it.
		lost.Location = 5;
		Assert.Null(Better(state, lost, own, Corps(5, 5)));
	}

	[Fact]
	public void With_a_share_of_nought_nobody_leaves_not_even_for_a_corps_beside_him()
	{
		CGameState state = World(share: 0);
		CUnit own = Corps(1, 1, 15);
		Assert.Null(Better(state, own.Children[2], own, Corps(15, 15)));
	}

	[Fact]
	public void It_goes_by_where_it_is_bound_and_stays_while_it_marches()
	{
		CGameState state = World();
		CUnit own = Corps(1, 1, 7);
		CUnit lost = own.Children[2];
		lost.Path.Add(8);
		Assert.Null(Better(state, lost, own, Corps(8, 8)));
		// Its sisters bound for where it stands are as good as there.
		lost.Path.Clear();
		own.Children[0].Path.Add(6);
		own.Children[1].Path.Add(6);
		Assert.Null(Better(state, lost, own, Corps(7, 7)));
	}

	[Fact]
	public void The_nearest_corps_with_room_takes_it_and_a_corps_with_nobody_has_no_place()
	{
		CGameState state = World();
		CUnit own = Corps(1, 1, 9);
		CUnit full = Corps(9, 9);
		CUnit next = Corps(10, 10);
		CUnit empty = Corps(9);
		empty.Children.Clear();
		var commands = new List<CUnit> { own, empty, full, next };
		Assert.Same(next, CStickyCorps.Better(state, own.Children[2], commands, command => command != full));
	}

	[Fact]
	public void The_middle_is_taken_the_short_way_round_the_map()
	{
		// 21 provinces on a map 525 wide: the last is beside the first.
		CGameState state = World(width: 525);
		CUnit own = Corps(20, 0, 1);
		Assert.Null(Better(state, own.Children[1], own, Corps(0, 0)));
		Assert.Null(Better(state, own.Children[2], own, Corps(1, 1)));
	}

	private static List<CUnit> Pick(CGameState state, IEnumerable<CUnit> candidates, int wanted, int count, int need,
		System.Func<CUnit, float>? score = null)
	{
		return CStickyCorps.Pick(state, new List<CUnit>(candidates), wanted, count, need, (unit, _) => score?.Invoke(unit) ?? 1f);
	}

	[Fact]
	public void Whole_corps_are_given_first_then_divisions_without_one()
	{
		CGameState state = World();
		CUnit three = Corps(1, 1, 1);
		CUnit two = Corps(2, 2);
		var loose = new CUnit(EUnitKind.Division, Ger) { Id = ++_nextId, Location = 3 };
		var all = new List<CUnit>(three.Children);
		all.AddRange(two.Children);
		all.Add(loose);
		// Of four, the better corps of three and the loose one; the corps of two no longer fits.
		List<CUnit> picked = Pick(state, all, 4, count: 6, need: 10, unit => unit.Parent == three ? 2f : 1f);
		Assert.Equal(4, picked.Count);
		Assert.All(three.Children, division => Assert.Contains(division, picked));
		Assert.Contains(loose, picked);
	}

	[Fact]
	public void A_corps_is_split_only_while_the_taker_has_less_than_half_its_need_the_furthest_division_first()
	{
		CGameState state = World();
		CUnit corps = Corps(1, 1, 1, 6);
		Assert.Empty(Pick(state, corps.Children, 2, count: 5, need: 10));
		Assert.Same(corps.Children[3], Assert.Single(Pick(state, corps.Children, 2, count: 0, need: 2)));
	}

	[Fact]
	public void A_corps_one_of_whose_divisions_may_not_go_is_not_given_whole()
	{
		CGameState state = World();
		CUnit corps = Corps(1, 1, 1);
		Assert.Empty(Pick(state, corps.Children.GetRange(0, 2), 3, count: 8, need: 10));
		Assert.Empty(Pick(state, corps.Children, 3, count: 8, need: 10, unit => unit == corps.Children[1] ? 0f : 1f));
	}

	[Fact]
	public void The_mobile_grab_takes_a_corps_half_mobile_whole_and_leaves_one_mobile_division_of_four()
	{
		CUnit half = Corps(1, 1);
		CUnit quarter = Corps(2, 2, 2, 2);
		var land = new List<CUnit>(half.Children);
		land.AddRange(quarter.Children);
		var mobile = new HashSet<CUnit> { half.Children[0], quarter.Children[0] };
		Assert.Equal(half.Children, CStickyCorps.Mobile(land, mobile.Contains));
	}

	[Fact]
	public void A_corps_stands_in_the_theatre_of_most_of_its_divisions_and_among_equals_in_its_headquarters()
	{
		string? At(CUnit unit) => unit.Location == 0 ? null : unit.Location < 5 ? "west" : "east";
		Assert.Equal("east", CStickyCorps.MostOf(Corps(1, 7, 8), At));
		Assert.Equal("west", CStickyCorps.MostOf(Corps(1, 7), At));
		CUnit abroad = Corps(7, 1);
		abroad.Location = 7;
		Assert.Equal("east", CStickyCorps.MostOf(abroad, At));
	}
}
