using System;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The table of who stands where, kept between hours: a unit placed or made is in it at once, the hour's check gives back
/// what making it again would, and a change made without telling it is found by the check.
/// </summary>
public class UnitPositionsTests
{
	private static readonly CCountryTag Ger = new("GER");

	private const int Berlin = 1;
	private const int Hamburg = 2;

	private static readonly CSubUnitType Infantry = Type();

	private static CSubUnitType Type()
	{
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(100));
		type.Stats.Values.Set(CSubUnitType.DefaultOrganisation, CFixedPoint.FromInt(30));
		type.Stats.Values.Set(CSubUnitType.CombatWidth, CFixedPoint.One);
		return type;
	}

	private static CGameState State(out CCountry germany)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		return new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(Berlin, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(Hamburg, "Hamburg", isSea: false) { Owner = Ger, Controller = Ger },
			},
			new[] { germany });
	}

	private static CUnit Unit(CGameState state, CCountry country, EUnitKind kind, int brigades, int location = Berlin)
	{
		var unit = new CUnit(kind, country.Tag) { Id = ++state.LastUnitId, Location = location, Name = $"unit {state.LastUnitId}" };
		for (int i = 0; i < brigades; i++)
		{
			unit.AddSubUnit(new CSubUnit(Infantry) { Id = ++state.LastUnitId, Unit = unit, Name = "infantry" });
		}
		country.Units.Add(unit);
		return unit;
	}

	/// <summary>A unit finished and waiting to be placed.</summary>
	private static CUnit Waiting(CGameState state, CCountry country, int brigades)
	{
		CUnit unit = Unit(state, country, EUnitKind.Division, brigades, location: 0);
		country.Units.Remove(unit);
		country.Deployments.Add(unit);
		return unit;
	}

	[Fact]
	public void AUnitPlacedStandsInItsProvinceAtOnceAndLast()
	{
		CGameState state = State(out CCountry germany);
		CUnit there = Unit(state, germany, EUnitKind.Division, 2);
		Assert.Equal(new[] { there }, state.UnitsIn(Berlin));
		CUnit placed = Waiting(state, germany, 2);

		CDeployment.Place(state, germany, placed, Berlin);

		Assert.Equal(new[] { there, placed }, state.UnitsIn(Berlin));
	}

	[Fact]
	public void AUnitJoiningOneInTheFieldStandsThereAndALoneBrigadeGoingIntoItDoesNot()
	{
		CGameState state = State(out CCountry germany);
		CUnit corps = Unit(state, germany, EUnitKind.Corps, 1);
		CUnit division = Unit(state, germany, EUnitKind.Division, 2, location: Hamburg);
		Assert.Equal(new[] { corps }, state.UnitsIn(Berlin));
		CUnit joining = Waiting(state, germany, 2);
		CUnit brigade = Waiting(state, germany, 1);

		CDeployment.Join(state, germany, joining, corps);
		CDeployment.Join(state, germany, brigade, division);

		Assert.Equal(new[] { corps, joining }, state.UnitsIn(Berlin));
		Assert.Equal(new[] { division }, state.UnitsIn(Hamburg));
		Assert.Equal(3, division.SubUnits.Count);
	}

	[Fact]
	public void UnitsMadeInOneProvinceComeInTheOrderTheUnitsAreWalkedAsMakingTheTableAgainWouldGive()
	{
		CGameState state = State(out CCountry germany);
		CUnit corps = Unit(state, germany, EUnitKind.Corps, 1);
		CUnit other = Unit(state, germany, EUnitKind.Corps, 1);
		Assert.Equal(new[] { corps, other }, state.UnitsIn(Berlin));

		// Made the second under the first corps and the first under the second, so the walk meets them the other way round.
		CUnit first = Unit(state, germany, EUnitKind.Division, 1);
		germany.Units.Remove(first);
		first.Parent = other;
		other.Children.Add(first);
		state.AddToPositions(first);
		CUnit second = Unit(state, germany, EUnitKind.Division, 1);
		germany.Units.Remove(second);
		second.Parent = corps;
		corps.Children.Add(second);
		state.AddToPositions(second);

		Assert.Equal(new[] { corps, other, second, first }, state.UnitsIn(Berlin));
	}

	[Fact]
	public void TheHoursCheckKeepsTheOrderAndFindsAUnitPutSomewhereWithoutTellingTheTable()
	{
		CGameState state = State(out CCountry germany);
		CUnit a = Unit(state, germany, EUnitKind.Division, 1);
		CUnit b = Unit(state, germany, EUnitKind.Division, 1);
		CUnit c = Unit(state, germany, EUnitKind.Division, 1);
		state.Positions.Move(a, Berlin, Hamburg);
		state.Positions.Move(a, Hamburg, Berlin);
		Assert.Equal(new[] { b, c, a }, state.UnitsIn(Berlin));

		state.RecheckPositions();
		Assert.Equal(new[] { b, c, a }, state.UnitsIn(Berlin));

		// Moved behind the table's back, as nothing in the game should: the next hour's check finds it.
		b.Location = Hamburg;
		Assert.Equal(new[] { b, c, a }, state.UnitsIn(Berlin));
		state.RecheckPositions();
		Assert.Equal(new[] { c, a }, state.UnitsIn(Berlin));
		Assert.Equal(new[] { b }, state.UnitsIn(Hamburg));
	}

	[Fact]
	public void AUnitTakenOutOfTheGameKeepsTheTableWhatItCommandedStandingInItsOrder()
	{
		CGameState state = State(out CCountry germany);
		CUnit before = Unit(state, germany, EUnitKind.Division, 1);
		CUnit corps = Unit(state, germany, EUnitKind.Corps, 1);
		CUnit under = Unit(state, germany, EUnitKind.Division, 1, location: Hamburg);
		germany.Units.Remove(under);
		under.Parent = corps;
		corps.Children.Add(under);
		CUnit after = Unit(state, germany, EUnitKind.Division, 1);
		Assert.Equal(new[] { before, corps, after }, state.UnitsIn(Berlin));
		long made = state.PositionsMade;
		state.CheckKept = true;                                   // the kept table set beside one made again

		CPendingUnitRemovals.Remove(state, corps, EUnitRemoval.Annexed);

		// The division it commanded is at the top of the order of battle now, after the others, and still stands where it
		// stood: the table is the one kept, not made again.
		Assert.Equal(new[] { before, after }, state.UnitsIn(Berlin));
		Assert.Equal(new[] { under }, state.UnitsIn(Hamburg));
		Assert.Null(under.Parent);
		Assert.Equal(made, state.PositionsMade);
	}

	/// <summary>
	/// The table is kept through a removal, so a province's list is the live table's after one as before: a walk that takes
	/// units out of the game, hands them over or moves them goes over a copy, and visits the units the list held as it
	/// began - what it visited when a removal threw the table away and the rest of the walk's changes went to another.
	/// </summary>
	[Fact]
	public void AWalkThatTakesUnitsOutOfTheGameGoesOverACopyOfTheProvincesList()
	{
		CGameState state = State(out CCountry germany);
		CUnit a = Unit(state, germany, EUnitKind.Division, 1);
		CUnit b = Unit(state, germany, EUnitKind.Division, 1);
		CUnit c = Unit(state, germany, EUnitKind.Division, 1);
		CUnit elsewhere = Unit(state, germany, EUnitKind.Division, 1, location: Hamburg);
		Assert.Equal(new[] { a, b, c }, state.UnitsIn(Berlin));
		state.CheckKept = true;

		// The list itself: the removal elsewhere keeps the table, and the next, in the province walked, changes the list
		// under the walk - thrown, as a list's own walk throws.
		Assert.Throws<InvalidOperationException>(() =>
		{
			foreach (CUnit unit in state.UnitsIn(Berlin))
			{
				CPendingUnitRemovals.Remove(state, elsewhere, EUnitRemoval.Annexed);
				CPendingUnitRemovals.Remove(state, unit, EUnitRemoval.Annexed);
			}
		});
		Assert.True(a.IsRemoved);

		// A copy: every unit the province held, in its order.
		var walked = new System.Collections.Generic.List<CUnit>();
		foreach (CUnit unit in state.UnitsIn(Berlin).ToList())
		{
			walked.Add(unit);
			CPendingUnitRemovals.Remove(state, unit, EUnitRemoval.Annexed);
		}
		Assert.Equal(new[] { b, c }, walked);
		Assert.Empty(state.UnitsIn(Berlin));
		Assert.Empty(state.UnitsIn(Hamburg));
	}

	[Fact]
	public void TheKeptTableIsCheckedAtARemovalAndAUnitPutSomewhereWithoutTellingItIsFound()
	{
		CGameState state = State(out CCountry germany);
		CUnit a = Unit(state, germany, EUnitKind.Division, 1);
		CUnit b = Unit(state, germany, EUnitKind.Division, 1);
		Assert.Equal(new[] { a, b }, state.UnitsIn(Berlin));
		state.CheckKept = true;

		// Moved behind the table's back, as nothing in the game should.
		a.Location = Hamburg;

		Assert.Throws<InvalidOperationException>(() => CPendingUnitRemovals.Remove(state, b, EUnitRemoval.Annexed));
	}
}
