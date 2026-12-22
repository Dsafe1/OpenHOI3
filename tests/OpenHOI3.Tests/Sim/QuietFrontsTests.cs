using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A mod's quiet fronts (<c>docs/mechanics/moving.md</c>, section 11.7) on a strip of five provinces: Germany holds 1 to
/// 3, Poland 4 and 5, and they are at war.
/// </summary>
public sealed class QuietFrontsTests
{
	private static int _nextId = 9000;

	private static CGameState World(string trigger, int unlessBelow = 0, bool enhanced = true)
	{
		CCountry Country(CCountryTag tag, int capital, string faction) => new()
		{
			Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = capital, Manpower = CFixedPoint.FromInt(100), Faction = faction,
		};
		var provinces = new List<CProvince>();
		for (int id = 0; id <= 5; id++)
		{
			CCountryTag? owner = id == 0 ? null : id < 4 ? ScriptWorld.Ger : ScriptWorld.Pol;
			provinces.Add(new CProvince(id, $"p{id}", isSea: false)
			{
				Owner = owner, Controller = owner, CentreX = id * 10,
				Neighbours = id == 0 ? System.Array.Empty<int>() : new[] { id - 1, id + 1 }.Where(n => n is >= 1 and <= 5).ToArray(),
			});
		}
		TestRoads.Pave(provinces);
		foreach (CProvince province in provinces)
		{
			province.Modifier.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Infrastructure, CFixedPoint.One);
		}
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		infantry.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(10));
		infantry.Stats.Values.Set(CSubUnitType.DefaultOrganisation, CFixedPoint.FromInt(30));
		infantry.Stats.Values.Set("maximum_speed", CFixedPoint.FromInt(4));
		var war = new CWar("war");
		war.Attackers.Add(ScriptWorld.Ger);
		war.Defenders.Add(ScriptWorld.Pol);
		var state = new CGameState(new CDate(1939, 9, 1), provinces.ToArray(),
			new[] { Country(ScriptWorld.Ger, 1, "axis"), Country(ScriptWorld.Pol, 5, "allies") }, buildings: new[] { TestRoads.Infra },
			wars: new List<CWar> { war })
		{
			MapWidth = 100000,
			SubUnitTypes = new Dictionary<string, CSubUnitType> { ["infantry_brigade"] = infantry },
		};
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		}
		var front = new CQuietFront("line") { UnlessDefendersBelow = unlessBelow };
		front.Provinces.Add(4);
		front.Trigger.Children.AddRange(ScriptWorld.Condition(trigger).Children);
		state.QuietFronts.Add(front);
		return state;
	}

	private static CUnit Division(CGameState state, CCountryTag owner, int location)
	{
		var unit = new CUnit(EUnitKind.Division, owner) { Id = ++_nextId, Location = location, Name = $"u{_nextId}" };
		unit.SubUnits.Add(new CSubUnit(state.SubUnitTypes["infantry_brigade"]) { Id = ++_nextId, Unit = unit });
		CUnits.RebuildStats(unit.SubUnits[0]);
		unit.SubUnits[0].Strength = CFixedPoint.FromInt(10);
		unit.SubUnits[0].Organisation = CFixedPoint.FromInt(30);
		unit.SubUnits[0].Highest = CFixedPoint.FromInt(10);
		unit.SuppliesReceived = CFixedPoint.One;
		state.Country(owner)!.Units.Add(unit);
		state.ForgetPositions();
		return unit;
	}

	private static bool Sends(CGameState state, int to = 4)
	{
		CUnit division = Division(state, ScriptWorld.Ger, 3);
		CQuietFronts.Refresh(state);
		return CAiMoves.Move(state, state.Country(ScriptWorld.Ger)!, division, to, safe: false);
	}

	[Fact]
	public void The_ai_sends_nobody_into_a_quiet_front_while_its_trigger_holds()
	{
		Assert.False(Sends(World("faction = axis")));
		// The controls: the same order goes out where the trigger does not hold, and behind the line where it does.
		Assert.True(Sends(World("faction = allies")));
		Assert.True(Sends(World("faction = axis"), to: 2));
	}

	[Fact]
	public void A_faithful_game_and_a_country_a_person_plays_have_no_quiet_front()
	{
		Assert.True(Sends(World("always = yes", enhanced: false)));
		CGameState played = World("always = yes");
		played.Played.Add(ScriptWorld.Ger);
		Assert.True(Sends(played));
	}

	[Fact]
	public void A_front_held_by_fewer_divisions_than_the_entry_says_is_open()
	{
		CGameState state = World("always = yes", unlessBelow: 2);
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		Division(state, ScriptWorld.Pol, 4);
		CQuietFronts.Refresh(state);
		Assert.False(CQuietFronts.IsBarred(germany, 4));
		Division(state, ScriptWorld.Pol, 4);
		CQuietFronts.Refresh(state);
		Assert.True(CQuietFronts.IsBarred(germany, 4));
	}

	[Fact]
	public void A_province_the_country_or_its_friend_holds_is_never_barred()
	{
		CGameState state = World("always = yes");
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		state.Province(4).Controller = ScriptWorld.Ger;
		CQuietFronts.Refresh(state);
		Assert.False(CQuietFronts.IsBarred(germany, 4));
	}

	[Fact]
	public void A_unit_on_its_way_in_is_stood_down_as_the_front_falls_quiet()
	{
		CGameState state = World("always = yes");
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		CUnit going = Division(state, ScriptWorld.Ger, 3);
		CMovement.SetPath(going, new[] { 4 }, clear: true);
		CUnit elsewhere = Division(state, ScriptWorld.Ger, 3);
		CMovement.SetPath(elsewhere, new[] { 2 }, clear: true);
		CQuietFronts.Refresh(state);
		CQuietFronts.CallBack(state, germany);
		CCommand halt = Assert.IsType<CCancelMovementCommand>(Assert.Single(state.Outbox));
		halt.Execute(state);
		Assert.Empty(going.Path);
		Assert.Equal(new[] { 2 }, elsewhere.Path);
	}

	private static CAgent Agent(CGameState state)
	{
		// The agent of a line at 3, facing 4.
		var headquarters = new CUnit(EUnitKind.Theatre, ScriptWorld.Ger) { Id = ++_nextId, Location = 1 };
		var agent = new CAgent(ScriptWorld.Ger, 1) { Unit = headquarters };
		agent.Area.Add(3);
		agent.FrontProvinces.Add(4);
		agent.Positions.Add(new CPosition(3, 10_000));
		return agent;
	}

	[Fact]
	public void The_line_facing_a_limited_front_takes_the_limit_and_the_rest_is_surplus()
	{
		CGameState state = World("always = yes");
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		CAgent agent = Agent(state);
		for (int count = 0; count < 5; count++)
		{
			agent.Committed.Add(Division(state, ScriptWorld.Ger, 3));
			// As many enemies, or the line would put no more there of itself.
			Division(state, ScriptWorld.Pol, 4);
		}
		// The control: a quiet front of no limit.
		CQuietFronts.Refresh(state);
		Assert.Equal(CQuietFronts.NoLimit, CQuietFronts.LimitAt(state, germany, state.Province(3)));
		Assert.Equal(0, CQuietFronts.Surplus(state, germany, agent));
		Assert.Null(CQuietFronts.NextOverLimit(state, germany, agent));

		state.QuietFronts[0].MaxDivisions = 2;
		CQuietFronts.Refresh(state);
		Assert.Equal(2, CQuietFronts.LimitAt(state, germany, state.Province(3)));
		Assert.Equal(3, CQuietFronts.Surplus(state, germany, agent));
		// The most worn goes first, and one held back is surplus still, so that it is not called up again.
		agent.Committed[3].SubUnits[0].Organisation = CFixedPoint.FromInt(5);
		CUnit worn = agent.Committed[3];
		Assert.Same(worn, CQuietFronts.NextOverLimit(state, germany, agent));
		agent.Committed.Remove(worn);
		agent.HeldBack.Add(worn);
		worn.IsHeldBack = true;
		Assert.Equal(3, CQuietFronts.Surplus(state, germany, agent));
		Assert.True(CQuietFronts.IsHeldWithout(state, germany, worn));
	}

	[Fact]
	public void A_front_of_no_limit_leaves_the_reserve_as_it_is_without_the_file()
	{
		// A theatre of a few divisions keeps no reserve: one held back and fit again is called up. A limit keeps it.
		foreach (int most in new[] { 0, 1 })
		{
			CGameState state = World("always = yes");
			state.QuietFronts[0].MaxDivisions = most;
			CCountry germany = state.Country(ScriptWorld.Ger)!;
			CAgent agent = Agent(state);
			agent.FrontierAtWar = true;
			for (int count = 0; count < 2; count++)
			{
				agent.Land.Add(Division(state, ScriptWorld.Ger, 3));
				Division(state, ScriptWorld.Pol, 4);
			}
			agent.Land[1].IsHeldBack = true;
			CQuietFronts.Refresh(state);
			CCommitment.Run(state, germany, agent);
			Assert.Equal(most, agent.HeldBack.Count);
		}
	}

	[Fact]
	public void The_limit_is_lifted_by_a_battle_and_by_a_front_that_is_not_quiet()
	{
		CGameState state = World("always = yes");
		state.QuietFronts[0].MaxDivisions = 2;
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		CQuietFronts.Refresh(state);
		var battle = new OpenHOI3.Sim.Combat.CCombat(3);
		state.Combats.Add(battle);
		Assert.Equal(CQuietFronts.NoLimit, CQuietFronts.LimitAt(state, germany, state.Province(3)));
		state.Combats.Remove(battle);
		Assert.Equal(2, CQuietFronts.LimitAt(state, germany, state.Province(3)));
		// A neutral beside it leaves the limit; an enemy no entry names lifts it.
		state.Province(2).Controller = null;
		Assert.Equal(2, CQuietFronts.LimitAt(state, germany, state.Province(3)));
		state.Province(2).Controller = ScriptWorld.Pol;
		Assert.Equal(CQuietFronts.NoLimit, CQuietFronts.LimitAt(state, germany, state.Province(3)));
	}

	[Fact]
	public void The_file_reads_regions_and_provinces_and_reports_the_rest()
	{
		CScriptContext context = ScriptFixture.Context();
		CGameState state = ScriptWorld.State();
		List<CQuietFront> read = CQuietFrontReader.ReadFile(ScriptFixture.Parse(@"
			line = {
				no_attack_into = sudetenland
				no_attack_into = 4
				no_attack_into = 2
				trigger = { faction = axis }
				unless_defenders_below = 10
				max_divisions = 4
			}
			wrong = {
				no_attack_into = nowhere
				no_attack_into = 5
				no_atack_into = 4
			}", context), state, context);
		CQuietFront line = Assert.Single(read);
		Assert.Equal(new[] { 1, 2, 4 }, line.Provinces);
		Assert.Single(line.Trigger.Children);
		Assert.Equal(10, line.UnlessDefendersBelow);
		Assert.Equal(4, line.MaxDivisions);
		// A region nobody has, a sea, a key misspelt - and so an entry of no province.
		Assert.Equal(2, ScriptFixture.Of(context, EScriptProblem.UnknownName).Length);
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey));
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.WrongShape));
	}
}
