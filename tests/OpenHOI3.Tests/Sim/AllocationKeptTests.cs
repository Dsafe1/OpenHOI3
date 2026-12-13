using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What the hours do with less made on the heap, the same as before (<c>docs/performance.md</c>, section 22.3): the units of a
/// province walked by value, a country's units in order sorted only where out of order, a building found by its key.
/// </summary>
public sealed class AllocationKeptTests
{
	private static readonly CCountryTag Ger = new("GER");

	private const int Berlin = 1;
	private const int Hamburg = 2;

	private static CGameState State(out CCountry germany, IReadOnlyList<CBuilding>? buildings = null)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		return new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(Berlin, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(Hamburg, "Hamburg", isSea: false) { Owner = Ger, Controller = Ger },
			},
			new[] { germany }, buildings: buildings);
	}

	private static CUnit Unit(CGameState state, CCountry country, int location, long listOrder = long.MaxValue)
	{
		var unit = new CUnit(EUnitKind.Division, country.Tag) { Id = ++state.LastUnitId, Location = location, ListOrder = listOrder };
		country.Units.Add(unit);
		return unit;
	}

	[Fact]
	public void A_province_is_walked_as_its_list_and_an_empty_one_as_nothing()
	{
		CGameState state = State(out CCountry germany);
		CUnit first = Unit(state, germany, Berlin);
		CUnit second = Unit(state, germany, Berlin);
		state.ForgetPositions();

		CUnitsHere here = state.UnitsIn(Berlin);
		Assert.Equal(2, here.Count);
		Assert.Same(first, here[0]);
		var walked = new List<CUnit>();
		foreach (CUnit unit in here)
		{
			walked.Add(unit);
		}
		Assert.Equal(new[] { first, second }, walked);
		Assert.Equal(new[] { first, second }, here.ToList());
		Assert.True(here.Contains(second));

		CUnitsHere nobody = state.UnitsIn(Hamburg);
		Assert.Equal(0, nobody.Count);
		Assert.Empty(nobody);
		Assert.Empty(nobody.ToList());
		Assert.False(nobody.Contains(first));
		Assert.Throws<ArgumentOutOfRangeException>(() => nobody[0]);
	}

	[Fact]
	public void Units_in_order_are_sorted_where_out_of_order_and_left_where_in_it()
	{
		CGameState state = State(out CCountry germany);
		CUnit a = Unit(state, germany, Berlin, listOrder: 3);
		CUnit b = Unit(state, germany, Berlin, listOrder: 1);
		CUnit c = Unit(state, germany, Berlin);
		CUnit d = Unit(state, germany, Berlin);
		Assert.Equal(new[] { b, a, c, d }, germany.UnitsInOrder());

		germany.Units.Clear();
		germany.Units.AddRange(new[] { b, a, c, d });
		Assert.Equal(new[] { b, a, c, d }, germany.UnitsInOrder());

		// Two never made in order since: by their numbers.
		germany.Units.Clear();
		germany.Units.AddRange(new[] { d, c });
		Assert.Equal(new[] { c, d }, germany.UnitsInOrder());
	}

	[Fact]
	public void A_building_is_found_by_its_key_as_written_the_first_of_two()
	{
		var first = new CBuilding(0, "factory", 10, "", CFixedPoint.Zero);
		var second = new CBuilding(1, "factory", 10, "", CFixedPoint.Zero);
		var port = new CBuilding(2, "naval_base", 10, "", CFixedPoint.Zero);
		CGameState state = State(out _, new[] { first, second, port });
		state.CheckKept = true;
		CProvince berlin = state.Province(Berlin);
		berlin.SetBuildingMaxLevel(first, CFixedPoint.FromInt(3));
		berlin.SetBuildingMaxLevel(second, CFixedPoint.FromInt(5));

		Assert.Equal(3, CNamedConditions.Built(state, berlin, "factory"));
		Assert.Equal(0, CNamedConditions.Built(state, berlin, "naval_base"));
		Assert.Equal(0, CNamedConditions.Built(state, berlin, "Factory"));
		Assert.Equal(0, CNamedConditions.Built(state, berlin, "nothing"));
	}
}
