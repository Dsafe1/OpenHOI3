using System;
using System.Collections.Generic;
using OpenHOI3.Content.Cursors;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>The map's cursor, the original's choice each frame, against <c>docs/mechanics/cursors.md</c>, section 3.</summary>
public class MapCursorTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Reb = new("REB");

	private const int Berlin = 1;
	private const int Posen = 2;
	private const int Paris = 3;
	private const int Baltic = 4;
	private const int Nowhere = 5;

	private static CGameState State()
	{
		CCountry Country(CCountryTag tag) => new() { Tag = tag, Name = tag.Value, DefinitionFile = "" };
		CProvince Land(int id, CCountryTag? owner) => new(id, id.ToString(), isSea: false) { Owner = owner, Controller = owner };
		var provinces = new List<CProvince>
		{
			new(0, "", isSea: false), Land(Berlin, Ger), Land(Posen, Pol), Land(Paris, Fra), new(Baltic, "Baltic", isSea: true),
			Land(Nowhere, null),
		};
		// Posen is held by the rebels, whom everyone fights.
		provinces[Posen].Controller = Reb;
		return new CGameState(new CDate(1936, 1, 1), provinces,
			new[] { Country(Ger), Country(Pol), Country(Fra), Country(Reb) });
	}

	private static CUnit Unit(CGameState state, EUnitKind kind, int province, CCountryTag? owner = null)
	{
		var unit = new CUnit(kind, owner ?? Ger) { Id = ++state.LastUnitId, Location = province, Name = "Unit" };
		state.Country(owner ?? Ger)!.Units.Add(unit);
		state.ForgetPositions();
		return unit;
	}

	private static CMapCursorScene Scene(IReadOnlyList<CUnit>? units = null, int under = 0, bool dragging = false, bool armed = false,
		bool provinces = false, Func<CProvince, bool>? mayPlace = null, bool overInterface = false, CUnit? hovered = null,
		bool picture = false)
	{
		return new CMapCursorScene(dragging, armed, units ?? Array.Empty<CUnit>(), provinces, mayPlace, under, overInterface,
			hovered, picture);
	}

	private static ECursor? Choose(CGameState state, CMapCursorScene scene) => CMapCursor.Choose(state, state.Country(Ger)!, scene);

	[Fact]
	public void A_drag_wins_and_with_nothing_selected_the_cursor_is_normal_or_the_deployments()
	{
		CGameState state = State();
		CUnit army = Unit(state, EUnitKind.Division, Berlin);
		Assert.Equal(ECursor.DragSelect, Choose(state, Scene(new[] { army }, Paris, dragging: true)));
		Assert.Equal(ECursor.Normal, Choose(state, Scene(under: Paris)));
		// The button down and not yet a drag is as nothing selected.
		Assert.Equal(ECursor.Normal, Choose(state, Scene(new[] { army }, Paris, armed: true)));
		Func<CProvince, bool> onlyBerlin = province => province.Id == Berlin;
		Assert.Equal(ECursor.DeployValid, Choose(state, Scene(under: Berlin, mayPlace: onlyBerlin)));
		Assert.Equal(ECursor.DeployNotValid, Choose(state, Scene(under: Paris, mayPlace: onlyBerlin)));
		// With nothing under the pointer it sets none.
		Assert.Null(Choose(state, Scene(under: 0, mayPlace: onlyBerlin)));
		// A province selected is normal, whatever is under the pointer.
		Assert.Equal(ECursor.Normal, Choose(state, Scene(under: Paris, provinces: true)));
	}

	[Fact]
	public void With_units_selected_the_interface_their_AI_and_ones_own_units_come_before_the_ground()
	{
		CGameState state = State();
		CUnit army = Unit(state, EUnitKind.Division, Berlin);
		Assert.Equal(ECursor.Selected, Choose(state, Scene(new[] { army }, Paris, overInterface: true)));
		Assert.Equal(ECursor.Selected, Choose(state, Scene(new[] { army }, Paris, hovered: Unit(state, EUnitKind.Division, Paris))));
		Assert.Equal(ECursor.Selected, Choose(state, Scene(new[] { army }, Paris, picture: true)));
		// Under the AI's command, by its own agent or one above it.
		CUnit headquarters = Unit(state, EUnitKind.Division, Berlin);
		army.Parent = headquarters;
		headquarters.Agent = new CAgent(Ger, 0);
		Assert.Equal(ECursor.Objective, Choose(state, Scene(new[] { army }, Paris)));
	}

	[Fact]
	public void An_army_on_land_goes_by_who_holds_the_ground_and_who_owns_it()
	{
		CGameState state = State();
		CUnit army = Unit(state, EUnitKind.Division, Berlin);
		IReadOnlyList<CUnit> units = new[] { army };
		Assert.Equal(ECursor.FriendlyMove, Choose(state, Scene(units, Berlin)));
		Assert.Equal(ECursor.AttackMove, Choose(state, Scene(units, Posen)));
		// Another's unit stands for the province it is in.
		Assert.Equal(ECursor.AttackMove, Choose(state, Scene(units, Paris, hovered: Unit(state, EUnitKind.Division, Posen, Pol))));
		Assert.Equal(ECursor.NoMove, Choose(state, Scene(units, Paris)));
		state.Alliances.Add(new CAlliance(Ger, Fra));
		Assert.Equal(ECursor.FriendlyMove, Choose(state, Scene(units, Paris)));
		Assert.Equal(ECursor.FriendlyMove, Choose(state, Scene(units, Nowhere)));
		// Over a sea with no fleet of one's own to board.
		Assert.Equal(ECursor.NoMove, Choose(state, Scene(units, Baltic)));
	}

	[Fact]
	public void An_air_unit_over_a_sea_zone_that_is_nobodys_may_go()
	{
		CGameState state = State();
		CUnit wing = Unit(state, EUnitKind.Air, Berlin);
		Assert.Equal(ECursor.FriendlyMove, Choose(state, Scene(new[] { wing }, Baltic)));
	}

	/// <summary>A game watched with nobody played: the cursor is chosen, and never an order's.</summary>
	[Fact]
	public void WithNobodyPlayedNoOrderIsShown()
	{
		CGameState state = State();
		CUnit army = Unit(state, EUnitKind.Division, Berlin);
		Assert.Equal(ECursor.Normal, CMapCursor.Choose(state, null, Scene(under: Paris)));
		Assert.Equal(ECursor.Normal, CMapCursor.Choose(state, null, Scene(provinces: true, under: Paris)));
		Assert.Equal(ECursor.DragSelect, CMapCursor.Choose(state, null, Scene(dragging: true)));
		Assert.Equal(ECursor.Selected, CMapCursor.Choose(state, null, Scene(new[] { army }, under: Paris)));
		// The control: the same scene for who plays the army.
		Assert.NotEqual(ECursor.Selected, Choose(state, Scene(new[] { army }, under: Posen)));
		Assert.Equal(ECursor.Selected, CMapCursor.Choose(state, null, Scene(new[] { army }, under: Posen)));
	}
}
