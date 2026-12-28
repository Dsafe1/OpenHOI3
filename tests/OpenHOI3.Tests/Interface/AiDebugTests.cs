using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.AiDebug;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>The AI debugger's snapshot and words (<c>docs/aidebug.md</c>).</summary>
public sealed class AiDebugTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Fra = new("FRA");
	private const int Berlin = 1;
	private const int Posen = 2;
	private const int Breslau = 3;

	private static CGameState State()
	{
		CCountry Country(CCountryTag tag, string name) => new() { Tag = tag, Name = name, DefinitionFile = "" };
		CProvince Land(int id, string name) => new(id, name, isSea: false) { Owner = Ger, Controller = Ger };
		var provinces = new List<CProvince> { new(0, "", isSea: false), Land(Berlin, "Berlin"), Land(Posen, "Posen"), Land(Breslau, "Breslau") };
		return new CGameState(new CDate(1939, 9, 1), provinces, new[] { Country(Ger, "Germany"), Country(Fra, "France") });
	}

	private static CUnit Unit(CGameState state, EUnitKind kind, int province, CUnit? parent = null)
	{
		var unit = new CUnit(kind, Ger) { Id = ++state.LastUnitId, Location = province, Name = kind + " " + state.LastUnitId, Parent = parent };
		parent?.Children.Add(unit);
		state.Country(Ger)!.Units.Add(unit);
		state.ForgetPositions();
		return unit;
	}

	/// <summary>A theatre with its headquarters and agent, and four divisions under it: one committed, one held back, a garrison, one neither.</summary>
	private static (CGameState State, CAgent Agent, CUnit Headquarters, CUnit[] Divisions) World()
	{
		CGameState state = State();
		var theatre = new CTheatre(7, Ger);
		theatre.Provinces.AddRange(new[] { Berlin, Posen, Breslau });
		state.Theatres[7] = theatre;
		CUnit headquarters = Unit(state, EUnitKind.Theatre, Berlin);
		var agent = new CAgent(Ger, 7) { Unit = headquarters, OurPower = 3000, TheirPower = 2000, DivisionNeed = 12500, CommandProvince = Posen };
		headquarters.Agent = agent;
		headquarters.Plan.Active = true;
		headquarters.Plan.Stance = CUnitPlan.Attacking;
		headquarters.Plan.Objectives.Add(new CObjective(Breslau, 50));
		headquarters.Plan.Path.AddRange(new[] { Berlin, Posen });
		state.Country(Ger)!.UnitAi.Agents.Add(agent);
		CUnit corps = Unit(state, EUnitKind.Corps, Berlin, headquarters);
		CUnit committed = Unit(state, EUnitKind.Division, Posen, corps);
		CUnit heldBack = Unit(state, EUnitKind.Division, Berlin, corps);
		heldBack.IsHeldBack = true;
		CUnit garrison = Unit(state, EUnitKind.Division, Breslau, corps);
		garrison.IsGarrison = true;
		CUnit neither = Unit(state, EUnitKind.Division, Breslau, corps);
		neither.AiBound = Posen;
		agent.Committed.Add(committed);
		agent.HeldBack.Add(heldBack);
		agent.Area.AddRange(new[] { Posen, Berlin });
		agent.Positions.Add(new CPosition(Posen, 120_000) { Want = 3, Have = 2, Cap = 4 });
		agent.TargetProvinces.UnionWith(new[] { Breslau, Posen });
		return (state, agent, headquarters, new[] { committed, heldBack, garrison, neither });
	}

	[Fact]
	public void The_snapshot_copies_the_agents_figures_and_lists_and_the_plan_on_its_headquarters()
	{
		(CGameState state, CAgent agent, CUnit headquarters, _) = World();
		CAiDebugSnapshot snapshot = CAiDebugGather.Gather(state, Ger)!;
		Assert.Equal("Germany", snapshot.Name);
		Assert.False(snapshot.Played);
		CAiDebugTheatre theatre = Assert.Single(snapshot.Theatres);
		Assert.Equal(7, theatre.Theatre);
		Assert.Equal(headquarters.Id, theatre.HeadquartersId);
		Assert.Equal(CUnitPlan.Attacking, theatre.Stance);
		Assert.Equal(new[] { Berlin, Posen, Breslau }, theatre.TheatreProvinces);
		Assert.Equal(new[] { Posen, Berlin }, theatre.Area);
		// The targets are a set in the agent, and come out in ascending number.
		Assert.Equal(new[] { Posen, Breslau }, theatre.TargetProvinces);
		Assert.Equal(new CAiDebugPosition(Posen, 120_000, 3, 2, 0, 4), Assert.Single(theatre.Positions));
		Assert.Equal(Breslau, Assert.Single(theatre.Objectives).Province);
		Assert.Equal(new[] { Berlin, Posen }, theatre.Axis);
		Assert.Equal(Posen, theatre.CommandProvince);
		// A copy: what the agent does next leaves the snapshot as it was.
		agent.Area.Clear();
		Assert.Equal(2, theatre.Area.Count);
	}

	[Fact]
	public void Each_land_unit_gets_its_agents_theatre_and_its_role_and_one_under_no_agent_none()
	{
		(CGameState state, _, CUnit headquarters, CUnit[] divisions) = World();
		CUnit loose = Unit(state, EUnitKind.Division, Berlin);
		CAiDebugSnapshot snapshot = CAiDebugGather.Gather(state, Ger)!;
		Assert.Equal(EAiDebugRole.Command, snapshot.Units[headquarters.Id].Role);
		Assert.Equal(new[] { EAiDebugRole.Committed, EAiDebugRole.HeldBack, EAiDebugRole.Garrison, EAiDebugRole.Other },
			divisions.Select(division => snapshot.Units[division.Id].Role));
		Assert.All(divisions, division => Assert.Equal(0, snapshot.Units[division.Id].Theatre));
		Assert.Equal(Posen, snapshot.Units[divisions[3].Id].AiBound);
		// Committed, and in no place of the line that wants anybody: it waits.
		headquarters.Agent!.LinePositions.Clear();
		Assert.Equal(EAiDebugRole.Waiting, CAiDebugGather.Gather(state, Ger)!.Units[divisions[0].Id].Role);
		Assert.Equal(EAiDebugRole.None, snapshot.Units[loose.Id].Role);
		Assert.Equal(-1, snapshot.Units[loose.Id].Theatre);
	}

	[Fact]
	public void A_country_that_is_none_has_no_snapshot_and_the_list_offers_those_with_land_units_the_played_last()
	{
		(CGameState state, _, _, _) = World();
		Assert.Null(CAiDebugGather.Gather(state, new CCountryTag("XXX")));
		Assert.Equal(new[] { Ger }, CAiDebugGather.Countries(state).Select(entry => entry.Tag));
		var french = new CUnit(EUnitKind.Division, Fra) { Id = ++state.LastUnitId, Location = Berlin };
		state.Country(Fra)!.Units.Add(french);
		state.Played.Add(Ger);
		Assert.Equal(new[] { Fra, Ger }, CAiDebugGather.Countries(state).Select(entry => entry.Tag));
		Assert.True(CAiDebugGather.Gather(state, Ger)!.Played);
	}

	[Fact]
	public void The_words_and_labels()
	{
		Assert.Equal("120  W3 H2 C4", CAiDebugText.PositionLabel(new CAiDebugPosition(Posen, 120_000, 3, 2, 0, 4)));
		Assert.Equal("12.5", CAiDebugText.Thousandths(12_500));
		Assert.Equal("1.50", CAiDebugText.Ratio(3000, 2000));
		Assert.Equal("-", CAiDebugText.Ratio(3000, 0));
		Assert.Equal("Attacking", CAiDebugText.Stance(CUnitPlan.Attacking));
		Assert.Equal("HB", CAiDebugText.RoleTag(EAiDebugRole.HeldBack));
		Assert.Equal(-1, CAiDebugText.PositionBalance(new CAiDebugPosition(Posen, 1, 3, 2, 0, 4)));
		Assert.Equal(0, CAiDebugText.PositionBalance(new CAiDebugPosition(Posen, 1, -1000, 0, 0, 0)));
	}

	[Fact]
	public void The_legend_explains_every_tag_written_under_the_counters_a_line_each()
	{
		string[] lines = CAiDebugText.RoleLegend().Split('\n');
		var divisionRoles = new[] { EAiDebugRole.Committed, EAiDebugRole.Waiting, EAiDebugRole.HeldBack, EAiDebugRole.Garrison, EAiDebugRole.Other };
		Assert.Equal(divisionRoles.Length, lines.Length);
		for (int index = 0; index < divisionRoles.Length; index++)
		{
			Assert.StartsWith(CAiDebugText.RoleTag(divisionRoles[index]) + " ", lines[index]);
		}
	}
}
