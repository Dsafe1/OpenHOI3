using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The AI's unit agents, against <c>docs/mechanics/agents.md</c>: an agent made with its theatre and bound by the pass,
/// commands made a level at a time and filled five to a command, a new command's brigade and name, fleets and air groups
/// split and merged, the stances, the area of operations, the objectives, a unit's power and the aircraft wanted.
/// Germany, in the axis and run by the AI, owns 1 to 12 in a row; Poland owns 21 to 30, 21 beside 12; Holland 31 and 32,
/// 31 beside 1. Every province is fully roaded.
/// </summary>
public class AgentTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Hol = new("HOL");

	private static CSubUnitType Type(string key, EUnitBranch branch, params (string Stat, int Value)[] stats)
	{
		var type = new CSubUnitType(key, branch);
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(10));
		type.Stats.Values.Set(CSubUnitType.DefaultOrganisation, CFixedPoint.FromInt(30));
		type.Stats.Values.Set(CSubUnitStats.BuildCostManpower, CFixedPoint.FromInt(1));
		foreach ((string stat, int value) in stats)
		{
			type.Stats.Values.Set(stat, CFixedPoint.FromInt(value));
		}
		return type;
	}

	/// <summary>The types with more air types beside them, a mod's own among them.</summary>
	private static Dictionary<string, CSubUnitType> WithAirTypes(Dictionary<string, CSubUnitType> types, string[] more)
	{
		foreach (string key in more)
		{
			types[key] = Type(key, EUnitBranch.Air);
		}
		return types;
	}

	private static CGameState World(bool withRebels = false, params string[] moreAirTypes)
	{
		CCountry Country(CCountryTag tag, int capital) => new()
		{
			Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = capital, Manpower = CFixedPoint.FromInt(100),
		};
		CCountry germany = Country(Ger, 6);
		germany.Faction = "axis";
		var countries = new List<CCountry> { germany, Country(Pol, 25), Country(Hol, 32) };
		if (withRebels)
		{
			// The rebels are a country with no land of its own and no capital.
			countries.Add(Country(new CCountryTag(OpenHOI3.Sim.Revolts.CRebelFactions.Rebels), 0));
		}
		var neighbours = new Dictionary<int, List<int>>();
		void Join(int a, int b)
		{
			(neighbours.TryGetValue(a, out List<int>? fromA) ? fromA : neighbours[a] = new List<int>()).Add(b);
			(neighbours.TryGetValue(b, out List<int>? fromB) ? fromB : neighbours[b] = new List<int>()).Add(a);
		}
		for (int id = 1; id < 12; id++)
		{
			Join(id, id + 1);
		}
		for (int id = 21; id < 30; id++)
		{
			Join(id, id + 1);
		}
		Join(12, 21);
		Join(1, 31);
		Join(31, 32);
		var provinces = new List<CProvince>();
		for (int id = 0; id <= 32; id++)
		{
			CCountryTag? owner = id switch
			{
				>= 1 and <= 12 => Ger,
				>= 21 and <= 30 => Pol,
				31 or 32 => Hol,
				_ => null,
			};
			provinces.Add(new CProvince(id, $"p{id}", isSea: false)
			{
				Owner = owner,
				Controller = owner,
				Neighbours = neighbours.GetValueOrDefault(id)?.ToArray() ?? System.Array.Empty<int>(),
				CentreX = id * 10,
				Points = id == 25 ? 5 : 0,
			});
		}
		TestRoads.Pave(provinces);
		foreach (CProvince province in provinces)
		{
			province.Modifier.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Infrastructure, CFixedPoint.One);
		}
		var fascism = new CIdeologyGroup("fascism", 200000, 200000) { Faction = "axis" };
		var democracy = new CIdeologyGroup("democracy", 0, -146000) { Faction = "allies" };
		var state = new CGameState(new CDate(1936, 1, 1), provinces.ToArray(), countries.ToArray(), buildings: new[] { TestRoads.Infra })
		{
			IdeologyGroups = new[] { fascism, democracy },
			MapWidth = 100000,
			SubUnitTypes = WithAirTypes(new Dictionary<string, CSubUnitType>
			{
				[CTheatreHeadquarters.HqBrigade] = Type(CTheatreHeadquarters.HqBrigade, EUnitBranch.Land),
				["infantry_brigade"] = Type("infantry_brigade", EUnitBranch.Land, ("soft_attack", 3), ("defensiveness", 5),
					("toughness", 3), ("softness", 1)),
				["destroyer"] = Type("destroyer", EUnitBranch.Naval),
				["battleship"] = Type("battleship", EUnitBranch.Naval),
				["interceptor"] = Type("interceptor", EUnitBranch.Air),
				["tactical_bomber"] = Type("tactical_bomber", EUnitBranch.Air),
			}, moreAirTypes),
			NameTexts = new CUnitNameTexts
			{
				NamedTheatre = "$PROV$ HQ", Theatre = "$NUM$$ORDER$ Theatre", Brigade = "$NUM$$ORDER$ $TYPE$ Brigade",
				Corps = "$NUM$$ORDER$ Corps", Army = "$NUM$$ORDER$ Army", ArmyGroup = "$NUM$$ORDER$ Army Group",
				Navy = "$NUM$$ORDER$ Navy", Air = "$NUM$$ORDER$ Air wing", Ordinals = new[] { "th", "st", "nd", "rd" },
			},
		};
		NumberTypes(state);
		return state;
	}

	/// <summary>The types numbered as the loader numbers them: in the byte order of their names, capitals first.</summary>
	private static void NumberTypes(CGameState state)
	{
		int place = 0;
		foreach (CSubUnitType type in state.SubUnitTypes.Values.OrderBy(type => type.Key, System.StringComparer.Ordinal))
		{
			type.DatabaseIndex = ++place;
		}
	}

	private static int _nextId = 1000;

	private static CUnit Unit(CGameState state, EUnitKind kind, int location, string typeKey, int brigades = 1, CUnit? parent = null)
	{
		CCountry germany = state.Country(Ger)!;
		var unit = new CUnit(kind, Ger) { Id = ++_nextId, Location = location, Name = $"u{_nextId}" };
		if (kind is EUnitKind.Navy or EUnitKind.Air)
		{
			unit.Base = location;
		}
		for (int index = 0; index < brigades; index++)
		{
			var brigade = new CSubUnit(state.SubUnitTypes[typeKey]) { Id = ++_nextId, Unit = unit };
			CUnits.RebuildStats(brigade);
			brigade.Strength = CFixedPoint.FromInt(10);
			brigade.Organisation = CFixedPoint.FromInt(30);
			unit.SubUnits.Add(brigade);
		}
		if (parent is null)
		{
			germany.Units.Add(unit);
		}
		else
		{
			unit.Parent = parent;
			parent.Children.Add(unit);
		}
		state.ForgetPositions();
		return unit;
	}

	/// <summary>The theatre's agent, bound to a theatre-level unit standing at 4 that the theatre adopts.</summary>
	private static (CAgent Agent, CUnit Headquarters) Bound(CGameState state)
	{
		CCountry germany = state.Country(Ger)!;
		state.LastUnitId = 5000;
		CUnit headquarters = Unit(state, EUnitKind.Theatre, 4, CTheatreHeadquarters.HqBrigade);
		CTheatreBuilder.Build(state, germany);
		CAgent agent = Assert.Single(germany.UnitAi.Agents);
		CAgents.BindAndAttachOrphans(state, germany);
		Assert.Same(headquarters, agent.Unit);
		Drain(state);
		return (agent, headquarters);
	}

	/// <summary>Every command posted executed, and those they post, in order.</summary>
	private static void Drain(CGameState state)
	{
		while (state.Outbox.Count > 0)
		{
			var posted = state.Outbox.ToList();
			state.Outbox.Clear();
			foreach (CCommand command in posted)
			{
				if (command.MayExecute(state))
				{
					command.Execute(state);
				}
			}
		}
	}

	// ---- the agents

	[Fact]
	public void The_expeditions_pass_lends_a_unit_on_a_friends_land_and_an_enhanced_games_define_stops_the_lending_alone()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		// Holland is Germany's puppet and in its faction: a friend whose land Germany may operate in. No way leads there
		// from Germany's, so it is no part of the land Germany's theatre looks after.
		state.Country(Hol)!.Faction = "axis";
		state.Country(Hol)!.Overlord = Ger;
		foreach ((int from, int to) in new[] { (1, 31), (31, 1) })
		{
			CProvince province = state.Province(from);
			province.Neighbours = province.Neighbours.Where(neighbour => neighbour != to).ToArray();
			province.Edges = province.Edges.Where(edge => edge.To != to).ToArray();
		}
		state.ForgetPositions();
		(CAgent agent, _) = Bound(state);
		// A German division on Holland's land, outside Germany's theatre; and one Poland lent Germany, in Germany, where
		// Poland - no friend - may not operate.
		CUnit abroad = Unit(state, EUnitKind.Division, 31, "infantry_brigade", 2);
		CUnit onLoan = Unit(state, EUnitKind.Division, 5, "infantry_brigade", 2);
		onLoan.Lender = Pol;
		foreach (CUnit unit in new[] { abroad, onLoan })
		{
			if (!agent.Land.Contains(unit))
			{
				agent.Land.Add(unit);
			}
			// On the committed lists and held back too, as the commitment of the agent's sort leaves them.
			agent.Committed.Add(unit);
			agent.CommittedAtFirst.Add(unit);
			agent.HeldBack.Add(unit);
		}
		state.Outbox.Clear();
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(),
			new[] { OpenHOI3.Sim.Rules.EChoice.AiLendsNoUnits }));

		CAiExpeditions.Run(state, germany, agent);

		// The unit on loan is sent home all the same; the one abroad stays Germany's.
		Assert.Single(state.Outbox.OfType<CSendExpeditionCommand>());
		AssertOffEveryList(agent, onLoan);
		Assert.Contains(abroad, agent.Land);
		Assert.Contains(abroad, agent.CommittedAtFirst);

		// Nor is it lent without the choice while a prepared front is lined up in Holland's land (moving.md, section 11.8).
		state.Outbox.Clear();
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		germany.UnitAi.HostLands.Add(Hol);
		CAiExpeditions.Run(state, germany, agent);
		Assert.Empty(state.Outbox.OfType<CSendExpeditionCommand>());
		germany.UnitAi.HostLands.Clear();

		// Without either - the original's - it is lent to Holland.
		CAiExpeditions.Run(state, germany, agent);
		Assert.Single(state.Outbox.OfType<CSendExpeditionCommand>());
		AssertOffEveryList(agent, abroad);
	}

	[Fact]
	public void A_unit_gone_home_from_an_expedition_is_forgotten_by_every_agent_of_every_country()
	{
		// The original tells every agent (expeditions.md, section 6): the host's, the lender's and anybody else's.
		CGameState state = World();
		CCountry poland = state.Country(Pol)!;
		(CAgent hosts, _) = Bound(state);
		var lenders = new CAgent(Pol, 0);
		var others = new CAgent(Hol, 0);
		poland.UnitAi.Agents.Add(lenders);
		state.Country(Hol)!.UnitAi.Agents.Add(others);
		CUnit onLoan = Unit(state, EUnitKind.Division, 5, "infantry_brigade", 2);
		onLoan.Lender = Pol;
		poland.LentUnits.Add(onLoan);
		foreach (CAgent agent in new[] { hosts, lenders, others })
		{
			if (!agent.Land.Contains(onLoan))
			{
				agent.Land.Add(onLoan);
			}
			agent.Committed.Add(onLoan);
			agent.CommittedAtFirst.Add(onLoan);
			agent.HeldBack.Add(onLoan);
		}

		OpenHOI3.Sim.Agreements.CExpeditions.Return(state, onLoan);

		Assert.Equal(Pol, onLoan.Owner);
		foreach (CAgent agent in new[] { hosts, lenders, others })
		{
			AssertOffEveryList(agent, onLoan);
		}

		// An air unit off its two lists and a fleet off its two; a list of another kind's untouched.
		var wing = new CUnit(EUnitKind.Air, Ger);
		var fleet = new CUnit(EUnitKind.Navy, Ger);
		others.Air.Add(wing);
		others.AirTransports.Add(wing);
		others.Fleets.Add(fleet);
		others.TransportFleets.Add(fleet);
		others.Land.Add(fleet);
		CAgents.Forget(others, wing);
		CAgents.Forget(others, fleet);
		Assert.Empty(others.Air);
		Assert.Empty(others.AirTransports);
		Assert.Empty(others.Fleets);
		Assert.Empty(others.TransportFleets);
		Assert.Single(others.Land);
	}

	/// <summary>
	/// A unit given back or lent is off all six of the agent's land lists, as the original erases it: left on the committed
	/// ones, the pass would mark another country's unit while that country's own pass ran beside it.
	/// </summary>
	private static void AssertOffEveryList(CAgent agent, CUnit unit)
	{
		Assert.DoesNotContain(unit, agent.Land);
		Assert.DoesNotContain(unit, agent.Committed);
		Assert.DoesNotContain(unit, agent.CommittedAtFirst);
		Assert.DoesNotContain(unit, agent.NonDivisions);
		Assert.DoesNotContain(unit, agent.HeldBack);
		Assert.DoesNotContain(unit, agent.Airborne);
	}

	[Fact]
	public void A_theatre_gets_an_unbound_agent_and_the_pass_binds_it_and_switches_its_plan_on()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		Unit(state, EUnitKind.Theatre, 4, CTheatreHeadquarters.HqBrigade);
		CTheatreBuilder.Build(state, germany);
		CAgent agent = Assert.Single(germany.UnitAi.Agents);
		Assert.Null(agent.Unit);
		Assert.True(agent.AreaDirty);

		CAgents.BindAndAttachOrphans(state, germany);
		Assert.NotNull(agent.Unit);
		Drain(state);
		Assert.True(agent.Unit!.Plan.Active);
		// Its area, set as it is bound: the fronts against Poland and Holland, both front-worthy and the theatre cold.
		Assert.Equal(new[] { 12, 1 }, agent.Unit.Plan.Area);
	}

	[Fact]
	public void A_top_level_unit_is_attached_under_its_theatre_once_every_agent_has_posted_its_plan()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		CUnit stray = Unit(state, EUnitKind.Division, 7, "infantry_brigade");
		CAgents.BindAndAttachOrphans(state, germany);
		Drain(state);
		Assert.Null(stray.Parent);

		agent.PlanPosted = true;
		CAgents.BindAndAttachOrphans(state, germany);
		Drain(state);
		Assert.Same(headquarters, stray.Parent);
	}

	[Fact]
	public void The_gate_sorts_every_top_level_unit_under_the_theatre_it_stands_in_and_ends_the_pass()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		CUnit headquarters = Unit(state, EUnitKind.Theatre, 4, CTheatreHeadquarters.HqBrigade);
		CTheatreBuilder.Build(state, germany);
		CUnit army = Unit(state, EUnitKind.Army, 9, CTheatreHeadquarters.HqBrigade);
		CUnit division = Unit(state, EUnitKind.Division, 8, "infantry_brigade", parent: army);
		CUnit fleet = Unit(state, EUnitKind.Navy, 3, "destroyer");
		CTheatreSort.Sort(state, germany);
		Drain(state);
		// The army and the fleet, at the top, go under the headquarters; the division keeps its army, which stands in the
		// same theatre.
		Assert.Same(headquarters, army.Parent);
		Assert.Same(headquarters, fleet.Parent);
		Assert.Same(army, division.Parent);
	}

	// ---- commands made and filled

	[Fact]
	public void Nine_divisions_want_three_corps_made_over_them_and_the_next_day_an_army_over_those()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		for (int index = 0; index < 9; index++)
		{
			Unit(state, EUnitKind.Division, 2 + index % 5, "infantry_brigade", parent: headquarters);
		}
		CSubordinates.Sort(state, germany, agent);
		CCommandLadder.Organise(state, germany, agent);
		Assert.Equal(3, state.Outbox.OfType<CCreateHigherCommand>().Count());
		Drain(state);

		List<CUnit> corps = headquarters.Children.Where(u => u.Kind == EUnitKind.Corps).ToList();
		Assert.Equal(new[] { "1st Corps", "2nd Corps", "3rd Corps" }, corps.Select(c => c.Name));
		CSubUnit brigade = Assert.Single(corps[0].SubUnits);
		// A twentieth of its strength, and three ids taken for each.
		Assert.Equal(CFixedPoint.Parse("0.5"), brigade.Strength);
		Assert.Equal(corps[0].Id + 1, brigade.Id);
		Assert.Equal(corps[1].Id, corps[0].Id + 3);

		CSubordinates.Sort(state, germany, agent);
		CCommandLadder.Organise(state, germany, agent);
		Drain(state);
		CUnit army = Assert.Single(headquarters.Children, u => u.Kind == EUnitKind.Army);
		Assert.Equal("1st Army", army.Name);
	}

	[Fact]
	public void A_new_command_brings_its_days_out_of_the_stockpile_and_holds_no_level_of_its_countrys_technology()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		CSubUnitType type = state.SubUnitTypes[CTheatreHeadquarters.HqBrigade];
		type.Stats.Values.Set(CUnitSupply.SupplyStatistic, CFixedPoint.One);
		type.Technologies.Add(new OpenHOI3.Sim.Research.CTechnology("mass_assault", 12, new OpenHOI3.Sim.Modifiers.CModifier("mass_assault")));
		germany.TechnologyLevels["mass_assault"] = 2;
		state.Defines.Set(OpenHOI3.Sim.Supply.CSupplyFigures.Military, OpenHOI3.Sim.Supply.CSupplyDay.PoolDays, CFixedPoint.FromInt(15));
		(CAgent _, CUnit headquarters) = Bound(state);
		CUnit division = Unit(state, EUnitKind.Division, 2, "infantry_brigade", parent: headquarters);
		state.Province(6).Pool[OpenHOI3.Sim.Economy.EGoods.Supplies] = CFixedPoint.FromInt(100);

		var command = new CCreateHigherCommand(state, Ger, division.Id);
		Assert.True(command.MayExecute(state));
		command.Execute(state);

		// A twentieth of a brigade using one a day, fifteen days of it out of the capital's pool into the division's
		// province, at no level of mass_assault.
		CUnit corps = division.Parent!;
		Assert.Equal(EUnitKind.Corps, corps.Kind);
		Assert.Equal(0, Assert.Single(corps.SubUnits).TechnologyLevels.GetValueOrDefault("mass_assault"));
		Assert.Equal(CFixedPoint.Parse("0.75"), state.Province(2).Pool[OpenHOI3.Sim.Economy.EGoods.Supplies]);
		Assert.Equal(CFixedPoint.Parse("99.25"), state.Province(6).Pool[OpenHOI3.Sim.Economy.EGoods.Supplies]);
	}

	[Fact]
	public void A_division_goes_under_the_nearest_corps_with_room_for_five()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		CUnit near = Unit(state, EUnitKind.Corps, 10, CTheatreHeadquarters.HqBrigade, parent: headquarters);
		CUnit far = Unit(state, EUnitKind.Corps, 2, CTheatreHeadquarters.HqBrigade, parent: headquarters);
		var divisions = new List<CUnit>();
		for (int index = 0; index < 6; index++)
		{
			divisions.Add(Unit(state, EUnitKind.Division, 11, "infantry_brigade", parent: headquarters));
		}
		CSubordinates.Sort(state, germany, agent);
		CCommandLadder.Organise(state, germany, agent);
		Drain(state);
		// Five fill the nearer; the sixth goes to the other.
		Assert.Equal(5, near.Children.Count);
		Assert.Single(far.Children);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_corps_over_its_room_sheds_nobody_and_a_division_ashore_elsewhere_keeps_its_corps_with_front_sectors(bool chosen)
	{
		CGameState state = World();
		if (chosen)
		{
			state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>(), new[] { EChoice.FrontSectors }));
		}
		CCountry germany = state.Country(Ger)!;
		(CUnit first, CUnit second) = TwoTheatres(state);
		CAgent agent = germany.UnitAi.Agents[0];
		CUnit corps = Unit(state, EUnitKind.Corps, 4, CTheatreHeadquarters.HqBrigade, parent: first);
		Unit(state, EUnitKind.Corps, 5, CTheatreHeadquarters.HqBrigade, parent: first);
		for (int index = 0; index < 7; index++)
		{
			Unit(state, EUnitKind.Division, 5, "infantry_brigade", parent: corps);
		}
		CSubordinates.Sort(state, germany, agent);
		CCommandLadder.Organise(state, germany, agent);
		Drain(state);
		Assert.Equal(chosen, corps.Children.Count == 7);

		// One of them in the other theatre: the sort takes it from its corps, and with the choice leaves it.
		CUnit away = corps.Children[0];
		away.Location = 11;
		state.ForgetPositions();
		CTheatreSort.Sort(state, germany);
		Drain(state);
		Assert.Same(chosen ? corps : second, away.Parent);
	}

	[Fact]
	public void A_unit_the_sealift_means_for_somewhere_and_one_under_such_a_unit_keep_their_commander()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		CUnit corps = Unit(state, EUnitKind.Corps, 10, CTheatreHeadquarters.HqBrigade, parent: headquarters);
		CUnit bound = Unit(state, EUnitKind.Division, 11, "infantry_brigade", parent: headquarters);
		bound.SealiftTarget = 25;
		CUnit army = Unit(state, EUnitKind.Army, 11, CTheatreHeadquarters.HqBrigade, parent: headquarters);
		army.SealiftTarget = 25;
		CUnit under = Unit(state, EUnitKind.Corps, 11, CTheatreHeadquarters.HqBrigade, parent: army);
		CUnit free = Unit(state, EUnitKind.Division, 11, "infantry_brigade", parent: headquarters);
		CSubordinates.Sort(state, germany, agent);
		CCommandLadder.Organise(state, germany, agent);
		Drain(state);
		// FINDINGS-liveread.md, section 82: Italy's 2nd Army and 2a Armata, each with a target, stayed under the theatre.
		Assert.Same(headquarters, bound.Parent);
		Assert.Same(army, under.Parent);
		// A command under such a unit still takes others: the nearest, in the division's own province.
		Assert.Same(under, free.Parent);
		Assert.Empty(corps.Children);
	}

	// ---- fleets and air groups

	[Fact]
	public void A_fleet_over_its_screens_sheds_the_first_into_fleets_of_one()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		CUnit fleet = Unit(state, EUnitKind.Navy, 3, "destroyer", 6, parent: headquarters);
		var first = fleet.SubUnits.Take(2).ToList();
		CSubordinates.Sort(state, germany, agent);
		CFleetRegroup.Run(state, germany, agent);
		Drain(state);

		Assert.Equal(4, fleet.SubUnits.Count);
		List<CUnit> made = headquarters.Children.Where(u => u.Kind == EUnitKind.Navy && !ReferenceEquals(u, fleet)).ToList();
		Assert.Equal(new[] { "1st Navy", "2nd Navy" }, made.Select(f => f.Name));
		Assert.Equal(first, made.Select(f => Assert.Single(f.SubUnits)));
		Assert.All(made, f => Assert.Equal(3, f.Base));
	}

	/// <summary>
	/// A ship of a type that is not buildable, or of a fleet on loan, is refused its new fleet, which stands empty; with the
	/// fix unbuildable_ships_transfer the first goes and no fleet is made for the second.
	/// </summary>
	[Theory]
	[InlineData(false, false)]
	[InlineData(true, false)]
	[InlineData(false, true)]
	[InlineData(true, true)]
	public void The_split_leaves_no_empty_fleet_with_the_fix(bool fix, bool lent)
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(
			fix ? new OpenHOI3.Sim.Rules.EFix[0] : new[] { OpenHOI3.Sim.Rules.EFix.UnbuildableShipsTransfer }));
		(CAgent agent, CUnit headquarters) = Bound(state);
		CUnit fleet = Unit(state, EUnitKind.Navy, 3, "destroyer", 5, parent: headquarters);
		if (lent)
		{
			fleet.Lender = new CCountryTag("ITA");
		}
		else
		{
			state.SubUnitTypes["destroyer"].Flags[CUnitAvailability.IsBuildable] = false;
		}
		CSubordinates.Sort(state, germany, agent);
		CFleetRegroup.Run(state, germany, agent);
		Drain(state);

		List<CUnit> made = headquarters.Children.Where(u => u.Kind == EUnitKind.Navy && !ReferenceEquals(u, fleet)).ToList();
		Assert.Equal(fix && !lent ? 4 : 5, fleet.SubUnits.Count);
		Assert.Equal(fix && lent ? 0 : 1, made.Count);
		Assert.Equal(fix ? 0 : 1, made.Count(u => u.SubUnits.Count == 0));
	}

	[Fact]
	public void A_lone_capital_ship_is_ordered_to_join_a_screen_and_is_merged_into_it_on_arrival()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		state.SubUnitTypes["battleship"].Flags["capital"] = true;
		CUnit battleship = Unit(state, EUnitKind.Navy, 3, "battleship", parent: headquarters);
		CUnit destroyer = Unit(state, EUnitKind.Navy, 3, "destroyer", parent: headquarters);
		CSubordinates.Sort(state, germany, agent);
		CFleetRegroup.Run(state, germany, agent);
		Assert.Single(state.Outbox.OfType<CJoinUnitCommand>());
		Drain(state);
		Assert.Equal(EUnitOrder.JoinFleet, battleship.Order);

		Assert.False(CJoinOrders.RunHour(state, germany, battleship));
		Assert.True(battleship.IsRemoved);
		Assert.Equal(2, destroyer.SubUnits.Count);
	}

	[Fact]
	public void An_interceptor_beside_a_tactical_bomber_is_walked_first_and_given_an_air_unit_of_its_own()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		CUnit group = Unit(state, EUnitKind.Air, 3, "interceptor", parent: headquarters);
		var bomber = new CSubUnit(state.SubUnitTypes["tactical_bomber"]) { Id = ++_nextId, Unit = group };
		CUnits.RebuildStats(bomber);
		bomber.Strength = CFixedPoint.FromInt(10);
		bomber.Organisation = CFixedPoint.FromInt(30);
		group.SubUnits.Add(bomber);
		CSubordinates.Sort(state, germany, agent);
		CAirRegroup.Run(state, germany, agent, force: true, new HashSet<CUnit>(), agent.Air);
		Drain(state);
		CUnit made = Assert.Single(headquarters.Children, u => u.Kind == EUnitKind.Air && !ReferenceEquals(u, group));
		Assert.Same(group.SubUnits.Count == 1 ? group.SubUnits[0] : null, bomber);
		Assert.Equal("interceptor", Assert.Single(made.SubUnits).Type.Key);
		Assert.Equal("1st Air wing", made.Name);
	}

	[Fact]
	public void A_mods_own_wing_is_joined_to_strategic_bombers_and_split_again_but_not_in_an_enhanced_game()
	{
		// The original's merge has no rule for a type that is none of its eight; its split has one.
		int Joins(bool enhanced)
		{
			// A strategic bomber, and a light bomber that is none of the original's eight air types: a mod's own.
			CGameState state = World(false, "strategic_bomber", "light_bomber");
			if (enhanced)
			{
				state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
			}
			CCountry germany = state.Country(Ger)!;
			(CAgent agent, CUnit headquarters) = Bound(state);
			CUnit light = Unit(state, EUnitKind.Air, 3, "light_bomber", parent: headquarters);
			CUnit heavy = Unit(state, EUnitKind.Air, 3, "strategic_bomber", parent: headquarters);
			CSubordinates.Sort(state, germany, agent);
			CAirRegroup.Run(state, germany, agent, force: true, new HashSet<CUnit>(), agent.Air);
			int joins = state.Outbox.OfType<CJoinUnitCommand>().Count();
			if (joins > 0)
			{
				// Joined, the light bomber stands beside a strategic one, which the split does not allow: out it goes.
				state.Outbox.Clear();
				CSubUnit wing = light.SubUnits[0];
				light.SubUnits.Clear();
				wing.Unit = heavy;
				heavy.SubUnits.Add(wing);
				CAirRegroup.Run(state, germany, agent, force: true, new HashSet<CUnit>(), new[] { heavy });
				Assert.Single(state.Outbox.OfType<CTransferSubUnitCommand>());
			}
			return joins;
		}

		Assert.Equal(1, Joins(enhanced: false));
		Assert.Equal(0, Joins(enhanced: true));
	}

	[Fact]
	public void An_air_unit_put_under_an_agent_asks_it_to_regroup_and_a_division_does_not()
	{
		CGameState state = World();
		(CAgent agent, CUnit headquarters) = Bound(state);
		agent.RegroupAirPending = false;
		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade");
		Assert.True(CAgentUnits.Attach(state, division, headquarters));
		Assert.False(agent.RegroupAirPending);
		CUnit group = Unit(state, EUnitKind.Air, 3, "tactical_bomber");
		Assert.True(CAgentUnits.Attach(state, group, headquarters));
		Assert.True(agent.RegroupAirPending);
	}

	[Fact]
	public void A_unit_put_under_the_commander_it_has_goes_last_and_tells_the_agent()
	{
		CGameState state = World();
		(CAgent agent, CUnit headquarters) = Bound(state);
		CUnit group = Unit(state, EUnitKind.Air, 3, "tactical_bomber");
		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade");
		CAgentUnits.Attach(state, group, headquarters);
		CAgentUnits.Attach(state, division, headquarters);
		agent.ReplanSubordinates = false;
		agent.RegroupAirPending = false;

		Assert.True(CAgentUnits.Attach(state, group, headquarters));

		Assert.Same(group, headquarters.Children[^1]);
		Assert.Single(headquarters.Children, group);
		Assert.True(agent.ReplanSubordinates);
		Assert.True(agent.RegroupAirPending);
	}

	[Fact]
	public void At_peace_a_worn_group_at_its_base_is_still_ordered_to_join_another()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		CUnit worn = Unit(state, EUnitKind.Air, 3, "tactical_bomber", parent: headquarters);
		CUnit other = Unit(state, EUnitKind.Air, 3, "tactical_bomber", parent: headquarters);
		worn.SubUnits[0].Organisation = CFixedPoint.FromInt(1);
		other.SubUnits[0].Organisation = CFixedPoint.FromInt(1);
		CSubordinates.Sort(state, germany, agent);
		agent.RegroupAirPending = true;
		CAirBody.Run(state, germany, agent, full: false);
		Assert.Single(state.Outbox.OfType<CJoinUnitCommand>());
	}

	// ---- the plan

	[Fact]
	public void At_peace_a_plan_with_an_area_is_prepared_and_air_and_naval_offensive()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		CPlanStances.Update(state, germany, force: true);
		Drain(state);
		Assert.Equal(CUnitPlan.Prepare, headquarters.Plan.Stance);
		Assert.Equal(CUnitPlan.Offensive, headquarters.Plan.AirStance);
		Assert.Equal(CUnitPlan.Offensive, headquarters.Plan.NavalStance);
		Assert.True(germany.UnitAi.StancesSettled);
	}

	[Fact]
	public void A_theatre_build_marks_the_theatre_agent_of_a_friend_fighting_beside_it_whose_headquarters_it_can_reach()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		CCountry holland = state.Country(Hol)!;
		Bound(state);
		var hq = new CUnit(EUnitKind.Theatre, Hol) { Id = ++_nextId, Location = 32, Name = "Den Haag HQ" };
		var brigade = new CSubUnit(state.SubUnitTypes[CTheatreHeadquarters.HqBrigade]) { Id = ++_nextId, Unit = hq };
		CUnits.RebuildStats(brigade);
		hq.SubUnits.Add(brigade);
		holland.Units.Add(hq);
		state.ForgetPositions();
		CTheatreBuilder.Build(state, holland);
		CAgent dutch = Assert.Single(holland.UnitAi.Agents);
		CAgents.BindAndAttachOrphans(state, holland);
		Drain(state);
		Assert.Same(hq, dutch.Unit);

		// At peace with nobody beside it: nothing.
		dutch.AreaDirty = false;
		CTheatreBuilder.Build(state, germany);
		Assert.False(dutch.AreaDirty);

		// Fighting Poland beside Germany, and reached by Germany's headquarters overland (FINDINGS-liveread.md, section 83).
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Attackers.Add(Hol);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		CTheatreBuilder.Build(state, germany);
		Assert.True(dutch.AreaDirty);
	}

	[Fact]
	public void A_country_at_war_hears_the_requests_of_those_fighting_beside_it_outside_its_faction()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		// Holland, in no faction, fights Poland beside Germany; Poland's own request is an enemy's and goes unheard.
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Attackers.Add(Hol);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.AlliedObjectives.Set(Ger, Hol, 25, true);
		state.AlliedObjectives.Set(Ger, Pol, 26, true);
		state.AlliedObjectives.Set(Ger, Hol, 27, true);

		CPlanObjectives.RebuildPriorityProvinces(state, germany);
		Assert.Equal(new[] { 25, 27 }, germany.UnitAi.PriorityProvinces);

		// At peace nothing is heard.
		state.Wars.Clear();
		CPlanObjectives.RebuildPriorityProvinces(state, germany);
		Assert.Empty(germany.UnitAi.PriorityProvinces);
	}

	[Fact]
	public void An_area_opened_by_a_priority_province_is_cut_to_the_ground_near_it()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		(CAgent agent, _) = Bound(state);
		var network = OpenHOI3.Sim.Supply.CSupplyNetworks.Refresh(state);
		var german = network.AreaOf(10)!;
		Assert.All(new[] { 8, 9, 11, 12 }, id => Assert.Same(german, network.AreaOf(id)));
		Assert.Contains(network.AreaOf(25)!, german.Neighbours);
		var recorded = new List<OpenHOI3.Sim.Supply.CSupplyArea> { german };

		// Beside the recorded area and the enemy's: the three nearest of the area kept, the rest of it in the area dropped.
		germany.UnitAi.PriorityProvinces.Add(25);
		agent.Area.Clear();
		agent.Area.AddRange(new[] { 8, 9, 10, 11, 12 });
		CAgentArea.PruneByPriority(state, network, germany, agent, recorded);
		Assert.Equal(new[] { 10, 11, 12 }, agent.Area);

		// In the recorded area: everything within 100 of it - a pixel being four - whoever holds it.
		germany.UnitAi.PriorityProvinces.Clear();
		germany.UnitAi.PriorityProvinces.Add(9);
		agent.Area.Clear();
		agent.Area.AddRange(new[] { 8, 9, 10, 11, 12 });
		CAgentArea.PruneByPriority(state, network, germany, agent, recorded);
		Assert.Equal(new[] { 8, 9, 10, 11 }, agent.Area);
	}

	[Fact]
	public void A_hot_theatre_aims_at_every_province_with_points_beyond_its_front_at_twenty_a_point()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		(CAgent agent, CUnit headquarters) = Bound(state);
		Assert.True(CAgents.TheatreOf(state, germany, agent)!.IsHot);
		CPlanObjectives.Generate(state, germany, agent);
		Drain(state);
		CObjective objective = Assert.Single(headquarters.Plan.Objectives);
		Assert.Equal(new CObjective(25, 100), objective);
		Assert.True(agent.FrontierAtWar);
	}

	[Fact]
	public void A_frontier_beside_the_rebels_land_is_at_war_for_a_country_at_peace()
	{
		CGameState quiet = World(withRebels: true);
		(CAgent idle, _) = Bound(quiet);
		CAgentArea.Set(quiet, quiet.Country(Ger)!, idle);
		Assert.False(idle.FrontierAtWar);

		// The rebels hold a province inside the country: no war was declared, and the frontier is at war all the same.
		CGameState state = World(withRebels: true);
		CProvinceHands.SetController(state, state.Province(8), new CCountryTag(OpenHOI3.Sim.Revolts.CRebelFactions.Rebels));
		(CAgent agent, _) = Bound(state);
		CAgentArea.Set(state, state.Country(Ger)!, agent);
		Assert.Contains(7, agent.Area);
		Assert.Contains(9, agent.Area);
		Assert.True(agent.FrontierAtWar);
	}

	[Fact]
	public void A_neighbours_threat_is_its_fear_of_the_country_and_with_the_fix_the_countrys_fear_of_a_hostile_neighbour()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		CCountry holland = state.Country(Hol)!;
		// Holland fears Germany at the top of the scale; Germany fears Holland a little and antagonises it.
		holland.Strategy.Threat.Add(Ger, 400, 0);
		germany.Strategy.Threat.Add(Hol, 150, 0);
		germany.Strategy.Antagonize.Add(Hol, 30, 0);

		// The original reads Holland's fear of Germany, Germany's antagonism added where asked.
		Assert.Equal(400, CHostileThreat.Of(state, germany, Hol, withAntagonism: false));
		Assert.Equal(430, CHostileThreat.Of(state, germany, Hol, withAntagonism: true));

		// The fix: Germany's own fear, and nothing while Holland does not antagonise Germany back.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		Assert.Equal(0, CHostileThreat.Of(state, germany, Hol, withAntagonism: true));
		holland.Strategy.Antagonize.Add(Ger, 20, 0);
		Assert.Equal(150, CHostileThreat.Of(state, germany, Hol, withAntagonism: false));
		Assert.Equal(180, CHostileThreat.Of(state, germany, Hol, withAntagonism: true));

		// Never a friend's: Holland in Germany's faction.
		holland.Faction = "axis";
		Assert.Equal(0, CHostileThreat.Of(state, germany, Hol, withAntagonism: true));

		// The game without the fix keeps the original's.
		holland.Faction = "";
		state.Rules.Set(OpenHOI3.Sim.Rules.EFix.HostileThreat, false);
		Assert.Equal(430, CHostileThreat.Of(state, germany, Hol, withAntagonism: true));
	}

	/// <summary>A German fleet of one transport, carrying 120.</summary>
	private static CUnit Transports(CGameState state)
	{
		var ship = new CSubUnitType("transport_ship", EUnitBranch.Naval);
		ship.Stats.Values.Set("transport_capability", CFixedPoint.FromInt(120));
		var fleet = new CUnit(EUnitKind.Navy, Ger) { Id = ++_nextId, Location = 1, Base = 1, Name = "transports" };
		var hull = new CSubUnit(ship) { Id = ++_nextId, Unit = fleet };
		CUnits.RebuildStats(hull);
		fleet.SubUnits.Add(hull);
		state.Country(Ger)!.Units.Add(fleet);
		state.ForgetPositions();
		return fleet;
	}

	/// <summary>How many orders to go somewhere the pass posted; the outbox emptied and the unit unbound, as a new pass finds it.</summary>
	private static int Sent(CGameState state, CUnit unit)
	{
		int sent = state.Outbox.Count(command => command is CMoveUnitCommand or CSetUnitOrderCommand);
		state.Outbox.Clear();
		unit.AiBound = -1;
		return sent;
	}

	[Fact]
	public void The_recall_walks_a_stranded_unit_home_and_the_fix_leaves_one_the_ai_moves_by_sea()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		CCountry holland = state.Country(Hol)!;
		// Holland lets Germany pass, and is no ground Germany may widen its fronts into: a division there is stranded.
		CGameState.Status(germany, holland).HasMilitaryAccess = true;
		CUnit division = Unit(state, EUnitKind.Division, 31, "infantry_brigade");
		division.SealiftTarget = 12;
		Assert.False(CTrespassing.Is(state, germany, division));

		// The original's: sent home, a sealift target or none.
		CStrandedRecall.Run(state, germany);
		Assert.Equal(1, Sent(state, division));
		Assert.Equal(12, division.SealiftTarget);

		// The fix, with no transport in the country: the sealift does not run, so the target says nothing - sent home.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		CStrandedRecall.Run(state, germany);
		Assert.Equal(1, Sent(state, division));

		// With one: a unit holding a sealift target is the sealift's, and is passed over.
		Transports(state);
		CStrandedRecall.Run(state, germany);
		Assert.Equal(0, Sent(state, division));

		// With no target it is recalled again - unless an invasion still under way has it in its land force.
		division.SealiftTarget = 0;
		CStrandedRecall.Run(state, germany);
		Assert.Equal(1, Sent(state, division));
		var invasion = new CInvasion(Ger, 25);
		invasion.LandForce.Add(division);
		germany.UnitAi.Invasions.Add(invasion);
		CStrandedRecall.Run(state, germany);
		Assert.Equal(0, Sent(state, division));
		invasion.IsFinished = true;
		CStrandedRecall.Run(state, germany);
		Assert.Equal(1, Sent(state, division));

		// The game without the fix keeps the original's.
		division.SealiftTarget = 12;
		state.Rules.Set(OpenHOI3.Sim.Rules.EFix.RecallSparesShipped, false);
		CStrandedRecall.Run(state, germany);
		Assert.Equal(1, Sent(state, division));
	}

	[Fact]
	public void A_trespasser_with_a_sealift_target_is_recalled_only_to_a_friends_ground_and_loses_the_target()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		CCountry holland = state.Country(Hol)!;
		// No leave to be in Holland: a trespasser. The place found is Germany's own province beside it.
		CUnit division = Unit(state, EUnitKind.Division, 31, "infantry_brigade");
		division.SealiftTarget = 12;
		Assert.True(CTrespassing.Is(state, germany, division));

		Assert.True(CStrandedRecall.IsAFriends(state, germany, 1));
		Assert.False(CStrandedRecall.IsAFriends(state, germany, 21));
		Assert.False(CStrandedRecall.IsAFriends(state, germany, 0));

		CStrandedRecall.Run(state, germany);
		Assert.Equal(0, division.SealiftTarget);
		Assert.Single(state.Outbox.OfType<CSetAiParamCommand>());
		Assert.Equal(1, Sent(state, division));

		// With every province of Germany's held by Poland, no friend, the place found is the capital and not a friend's:
		// the trespasser is left where it stands with its target. The fix changes nothing for a trespasser.
		for (int id = 1; id <= 12; id++)
		{
			state.Province(id).Controller = Pol;
		}
		OpenHOI3.Sim.Supply.CSupplyNetworks.Refresh(state);
		division.SealiftTarget = 12;
		CStrandedRecall.Run(state, germany);
		Assert.Equal(12, division.SealiftTarget);
		Assert.Empty(state.Outbox);
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		Transports(state);
		CStrandedRecall.Run(state, germany);
		Assert.Equal(12, division.SealiftTarget);
		Assert.Empty(state.Outbox);

		// The holder a friend - of one faction - it is sent and its target taken away.
		state.Country(Pol)!.Faction = "axis";
		Assert.True(CStrandedRecall.IsAFriends(state, germany, 6));
		CStrandedRecall.Run(state, germany);
		Assert.Equal(0, division.SealiftTarget);
		Assert.Single(state.Outbox.OfType<CSetAiParamCommand>());
	}

	[Fact]
	public void A_land_brigade_is_worth_its_attacks_a_tenth_of_its_defences_and_two_less_its_softness()
	{
		CGameState state = World();
		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade");
		// (3 + (5 + 3)/10) x (2 - 1) = 3.8; at 10 strength and 30 organisation, (10000/100) x 3800/1000 x (30000/100)/1000.
		Assert.Equal(3800, CUnitPower.Value(division.SubUnits[0]));
		Assert.Equal(100 * 3800 / 1000 * 300 / 1000, CUnitPower.Of(division));
	}

	[Fact]
	public void A_plans_wants_are_counted_in_the_order_of_the_types_database()
	{
		CGameState state = World();
		Assert.Equal(5, CAircraftWants.IndexOf(state, ENamedType.Interceptor));
		var plan = new CUnitPlan();
		CAircraftWants.Pad(state, plan);
		Assert.Equal(7, plan.Min.Count);
	}

	[Fact]
	public void What_a_played_plan_wants_is_what_its_theatre_asks_for_where_names_with_capitals_come_first()
	{
		CGameState state = World();
		// Two whose names in capitals would stand after the infantry's, and in byte order stand before everything.
		var types = (Dictionary<string, CSubUnitType>)state.SubUnitTypes;
		types["JAP_unique_hq"] = Type("JAP_unique_hq", EUnitBranch.Land);
		types["USA_unique_hq"] = Type("USA_unique_hq", EUnitBranch.Land);
		NumberTypes(state);
		CCountry germany = state.Country(Ger)!;
		state.Played.Add(Ger);
		(CAgent agent, CUnit headquarters) = Bound(state);
		headquarters.Plan.Active = true;
		agent.InvasionBrigadeNeed = 2;

		CPlayedForceWants.Update(state, germany, agent);
		Drain(state);

		int[] needs = CPlanWants.Needed(state, headquarters, null)!;
		CSubUnitType wanted = Assert.Single(state.SubUnitTypes.Values, type => needs[type.DatabaseIndex] > 0);
		Assert.Equal("infantry_brigade", wanted.Key);
	}

	// ---- a landed unit hung under a theatre's headquarters (moving.md, section 15)

	/// <summary>Germany's bound theatre and a second one of its own over 10 to 12, headed at 11.</summary>
	private static (CUnit First, CUnit Second) TwoTheatres(CGameState state)
	{
		(_, CUnit first) = Bound(state);
		CUnit second = Unit(state, EUnitKind.Theatre, 11, CTheatreHeadquarters.HqBrigade);
		CTheatre made = CTheatreProvinces.New(state, Ger);
		made.Headquarters = second.Id;
		state.Country(Ger)!.Strategy.Theatres.Add(made);
		foreach (int province in new[] { 10, 11, 12 })
		{
			CTheatreProvinces.Add(state, made, province);
		}
		return (first, second);
	}

	private static CAttachUnitCommand? Posted(CGameState state)
	{
		return state.Outbox.OfType<CAttachUnitCommand>().SingleOrDefault();
	}

	[Fact]
	public void A_unit_come_ashore_in_another_of_its_countrys_theatres_is_hung_under_that_ones_headquarters()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CUnit first, CUnit second) = TwoTheatres(state);
		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade", 2, parent: first);

		CLandedUnits.HangUnder(state, germany, division, 11);
		Assert.IsType<CAttachUnitCommand>(Posted(state));
		Drain(state);
		Assert.Same(second, division.Parent);

		// Ashore in the theatre it is in already, nothing is posted.
		CLandedUnits.HangUnder(state, germany, division, 12);
		Assert.Null(Posted(state));
	}

	[Fact]
	public void A_unit_with_no_theatre_over_it_or_of_a_country_the_ai_does_not_run_is_left_where_it_is()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CUnit first, _) = TwoTheatres(state);
		CUnit alone = Unit(state, EUnitKind.Division, 3, "infantry_brigade", 2);
		CLandedUnits.HangUnder(state, germany, alone, 11);
		Assert.Null(Posted(state));

		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade", 2, parent: first);
		germany.UnitAi.RunsUnits = false;
		CLandedUnits.HangUnder(state, germany, division, 11);
		Assert.Null(Posted(state));
	}

	[Fact]
	public void On_an_enemys_beach_the_theatre_of_the_first_own_land_beside_it_takes_the_unit()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		(CUnit first, CUnit second) = TwoTheatres(state);
		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade", 2, parent: first);

		// Poland's 21 is beside Germany's 12, of the second theatre.
		CLandedUnits.HangUnder(state, germany, division, 21);
		Drain(state);
		Assert.Same(second, division.Parent);
	}

	[Fact]
	public void An_invasions_unit_come_ashore_in_its_embarkation_ports_area_is_left_alone()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CUnit first, _) = TwoTheatres(state);
		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade", 2, parent: first);
		CUnit fleet = Unit(state, EUnitKind.Navy, 11, "destroyer");
		var invasion = new CInvasion(Ger, 21) { EmbarkationPort = 5 };
		invasion.Add(fleet);

		// Germany's 1 to 12 are one area: off at 11, as the port's, nothing is posted.
		CSealiftArrival.OnUnloaded(state, fleet, division, 11);
		Assert.Null(Posted(state));
		// With no embarkation port, the unit is hung under the second theatre.
		invasion.EmbarkationPort = 0;
		CSealiftArrival.OnUnloaded(state, fleet, division, 11);
		Assert.NotNull(Posted(state));
	}

	[Fact]
	public void A_garrison_holding_the_target_it_was_shipped_with_keeps_its_mark_ashore_only_under_garrisons_by_sea()
	{
		CGameState state = World();
		(CUnit first, _) = TwoTheatres(state);
		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade", 2, parent: first);
		CUnit fleet = Unit(state, EUnitKind.Navy, 11, "destroyer", parent: first);
		void Land(bool garrison, int target)
		{
			division.IsGarrison = garrison;
			division.IsHeldBack = true;
			division.SealiftTarget = target;
			CSealiftArrival.OnUnloaded(state, fleet, division, 11);
			state.Outbox.Clear();
		}

		// The original's: every unit's marks are cleared as it gets off.
		Land(garrison: true, target: 11);
		Assert.False(division.IsGarrison);
		Assert.False(division.IsHeldBack);

		// The fix: the garrison the split shipped keeps its mark, so the sealift does not take it back the hour it lands.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>(), new[] { OpenHOI3.Sim.Rules.EChoice.GarrisonsBySea }));
		Land(garrison: true, target: 11);
		Assert.True(division.IsGarrison);
		Assert.False(division.IsHeldBack);
		// One let go of its target on the way - released, or put off at a port it was not bound for - is as any unit.
		Land(garrison: true, target: 0);
		Assert.False(division.IsGarrison);
		// And nothing is marked that was not.
		Land(garrison: false, target: 11);
		Assert.False(division.IsGarrison);

		// Without the fix, the original's again.
		state.Rules.Set(OpenHOI3.Sim.Rules.EChoice.GarrisonsBySea, false);
		Land(garrison: true, target: 11);
		Assert.False(division.IsGarrison);
	}

	// ---- a prepared war holding invasions back (moving.md, section 16)

	[Fact]
	public void A_prepared_war_on_a_neighbour_holds_invasions_back_but_a_great_powers_on_a_lesser_one_only_for_a_month()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		Assert.False(CInvasionPlanner.HeldBackByPreparedWar(state, germany));

		// Poland borders Germany. Germany no great power: held back.
		OpenHOI3.Sim.Ai.CWarTargets.Prepare(state, germany, Pol, 0, null, false);
		Assert.True(CInvasionPlanner.HeldBackByPreparedWar(state, germany));

		// A great power preparing war on a lesser one: held back until a month after it was prepared, on 1 February.
		germany.BaseIc = 101;
		Assert.True(CInvasionPlanner.HeldBackByPreparedWar(state, germany));
		state.SetClock(new CDate(1936, 2, 1).DayNumber * (long)CGameState.HoursPerDay - 1);
		Assert.True(CInvasionPlanner.HeldBackByPreparedWar(state, germany));
		state.SetClock(new CDate(1936, 2, 1).DayNumber * (long)CGameState.HoursPerDay);
		Assert.False(CInvasionPlanner.HeldBackByPreparedWar(state, germany));

		// Against another great power, held back however long.
		state.Country(Pol)!.BaseIc = 101;
		Assert.True(CInvasionPlanner.HeldBackByPreparedWar(state, germany));
	}

	[Fact]
	public void A_units_fitness_for_an_enemys_coast_is_its_strength_share_by_its_types_weight_and_a_quarter_of_its_brigades()
	{
		CGameState state = World();
		// Two infantry brigades whole: 1 x 50 x 0.5.
		CUnit division = Unit(state, EUnitKind.Division, 3, "infantry_brigade", 2);
		Assert.Equal(25f, CUnitRatings.Fitness(state, division));
		// At half strength, half that.
		foreach (CSubUnit brigade in division.SubUnits)
		{
			brigade.Strength = CFixedPoint.FromInt(5);
		}
		Assert.Equal(12.5f, CUnitRatings.Fitness(state, division));
		// Any other type: 22 less its transport weight, by its amphibious attack and one - here 22 x 0.25.
		CUnit other = Unit(state, EUnitKind.Navy, 3, "destroyer");
		Assert.Equal(5.5f, CUnitRatings.Fitness(state, other));
	}

	[Fact]
	public void The_humans_delegated_ai_counts_a_front_on_land_beside_an_objective_where_the_ai_counts_none()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		// Holland, Germany's puppet and so no front-worthy enemy of it, holds 31 beside Germany's 1.
		state.Country(Hol)!.Overlord = Ger;
		(CAgent agent, CUnit headquarters) = Bound(state);
		var network = OpenHOI3.Sim.Supply.CSupplyNetworks.Refresh(state);
		OpenHOI3.Sim.Supply.CSupplyArea own = network.AreaOf(1)!;
		Assert.False(OpenHOI3.Sim.Theatres.CFrontWorthy.Is(state, germany, Hol));
		agent.FrontProvinces.Clear();
		agent.FrontProvinces.Add(31);
		headquarters.Plan.Objectives.Add(new CObjective(32, 1));

		long ai = CPlanPowers.NeedOf(state, germany, agent, own);
		germany.UnitAi.RunsUnits = false;
		long human = CPlanPowers.NeedOf(state, germany, agent, own);
		// The AI passes 31 over; the human's delegated AI counts it, Holland's area holding the plan's objective.
		Assert.True(human > ai, $"human {human}, ai {ai}");
	}

	[Fact]
	public void A_withdrawing_plan_holds_a_province_or_the_friendly_neighbour_it_falls_back_on()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		var network = OpenHOI3.Sim.Supply.CSupplyNetworks.Refresh(state);
		Assert.All(new[] { 10, 11, 12 }, id => Assert.NotEqual(id, network.DepotOf(id)));
		agent.Area.Clear();
		agent.Area.AddRange(new[] { 10, 11, 12 });

		// 10 has one friendly neighbour outside, 9, no stronger than itself: it holds itself. 11 falls back on the first
		// inside, 10, a position already; 12, beside Poland, on 11.
		CHoldPositions.Rebuild(state, germany, agent);
		Assert.Equal(new[] { 10, 11 }, agent.HoldPositions.ConvertAll(p => p.Province));
		Assert.All(agent.HoldPositions, p => Assert.Equal(50_000, p.Score));

		// Forts behind it: 10 falls back on 9.
		state.Province(9).Modifier.Set(OpenHOI3.Sim.Combat.CCombatModifiers.FortLevel, CFixedPoint.FromInt(2));
		CHoldPositions.Rebuild(state, germany, agent);
		Assert.Equal(new[] { 9, 10, 11 }, agent.HoldPositions.ConvertAll(p => p.Province));

		// At Withdraw the line and the coverage take them: none is exposed, so the front is held whole with no division.
		headquarters.Plan.Stance = CUnitPlan.Withdraw;
		Assert.Same(agent.HoldPositions, agent.LinePositions);
		agent.Committed.Clear();
		CFrontCoverage.Update(state, germany, agent);
		Assert.Equal(1000, agent.Coverage);
		headquarters.Plan.Stance = CUnitPlan.Defensive;
		Assert.Same(agent.Positions, agent.LinePositions);
	}

	[Fact]
	public void A_played_countrys_plan_wants_the_brigades_its_need_calls_for_and_takes_its_powers()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		state.Played.Add(Ger);
		(CAgent agent, CUnit headquarters) = Bound(state);
		agent.InvasionBrigadeNeed = 2;
		long need = CPlanPowers.Need(state, germany, agent, out long theirs);

		CPlayedForceWants.Update(state, germany, agent);
		Drain(state);

		// No naval share: a shortage of 1.5. No mountain or plains, and no garrison type: every brigade is infantry.
		int infantry = CAircraftWants.IndexOf(state, ENamedType.InfantryBrigade);
		Assert.Equal(2 + (int)System.Math.Round(need * 1.5 * 3.0, System.MidpointRounding.ToEven), headquarters.Plan.Min[infantry]);
		Assert.Equal(theirs, headquarters.Plan.TheirPower);
	}

	[Fact]
	public void An_AI_plan_wants_transport_planes_for_its_airborne_and_strategic_bombers_for_its_targets()
	{
		CGameState state = World(false, "strategic_bomber", "multi_role");
		var types = (Dictionary<string, CSubUnitType>)state.SubUnitTypes;
		types["paratrooper_brigade"] = Type("paratrooper_brigade", EUnitBranch.Land, ("transport_weight", 5));
		types["transport_plane"] = Type("transport_plane", EUnitBranch.Air, ("transport_capability", 10));
		NumberTypes(state);
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		// Two airborne divisions, 15 and 10 of weight: 25 over a capacity of 10 is 2.5, rounded to even.
		foreach (int brigades in new[] { 3, 2 })
		{
			CUnit airborne = Unit(state, EUnitKind.Division, 3, "paratrooper_brigade", brigades);
			agent.Land.Add(airborne);
			agent.Airborne.Add(airborne);
		}
		// Local IC 300 and crude oil 150 is 1.5 over 300, rounded to even; halved with an operations area, 0.75.
		CProvince target = state.Province(25);
		target.Modifier.Set(OpenHOI3.Sim.Economy.CIndustrialCapacity.ProvinceLocalIc, CFixedPoint.FromInt(300));
		target.CurrentProducing[OpenHOI3.Sim.Economy.EGoods.CrudeOil] = CFixedPoint.FromInt(150);
		agent.StrategicTargets.Add(25);
		agent.Area.Clear();

		CAircraftWants.Update(state, germany, agent);
		Drain(state);

		Assert.Equal(2, headquarters.Plan.Min[CAircraftWants.IndexOf(state, ENamedType.TransportPlane)]);
		Assert.Equal(2, headquarters.Plan.Min[CAircraftWants.IndexOf(state, ENamedType.StrategicBomber)]);
		// No tactical want and no fleets: half the two transport planes.
		Assert.Equal(1, headquarters.Plan.Min[CAircraftWants.IndexOf(state, ENamedType.MultiRole)]);

		agent.Area.Add(3);
		CAircraftWants.Update(state, germany, agent);
		Drain(state);
		Assert.Equal(1, headquarters.Plan.Min[CAircraftWants.IndexOf(state, ENamedType.StrategicBomber)]);

		// No airborne unit: no transport plane, whatever may carry.
		agent.Airborne.Clear();
		CAircraftWants.Update(state, germany, agent);
		Drain(state);
		Assert.Equal(0, headquarters.Plan.Min[CAircraftWants.IndexOf(state, ENamedType.TransportPlane)]);
	}

	// ---- what the theatres are short of, for the production script (ministers.md, section 4)

	/// <summary>A headquarters' plan made the AI's own, wanting the given count of each type.</summary>
	private static void Wants(CGameState state, CUnit headquarters, params (string Key, int Count)[] wanted)
	{
		headquarters.Plan.Active = true;
		headquarters.Plan.Min.Clear();
		headquarters.Plan.Min.AddRange(new int[state.SubUnitTypes.Count + 1]);
		foreach ((string key, int count) in wanted)
		{
			headquarters.Plan.Min[state.SubUnitTypes[key].DatabaseIndex] = count;
		}
	}

	[Fact]
	public void The_theatres_needs_are_each_agents_shortfall_added_in_turn_and_held_at_nought()
	{
		CGameState state = World();
		CCountry germany = state.Country(Ger)!;
		(CAgent agent, CUnit headquarters) = Bound(state);
		Unit(state, EUnitKind.Division, 3, "infantry_brigade", 1, parent: headquarters);
		// Three interceptors and two infantry brigades wanted; one infantry brigade and the headquarters' own brigade had.
		Wants(state, headquarters, ("interceptor", 3), ("infantry_brigade", 2));
		Dictionary<CSubUnitType, int> needs = OpenHOI3.Sim.Economy.CProductionAi.TheatreNeeds(state, germany);
		Assert.Equal(3, needs[state.SubUnitTypes["interceptor"]]);
		Assert.Equal(1, needs[state.SubUnitTypes["infantry_brigade"]]);
		// One more than wanted is no need, not a need below nought.
		Assert.Equal(0, needs[state.SubUnitTypes[CTheatreHeadquarters.HqBrigade]]);

		// A second theatre with two interceptors it does not want: after the first, its surplus takes from the need.
		CUnit other = Unit(state, EUnitKind.Theatre, 11, CTheatreHeadquarters.HqBrigade);
		Unit(state, EUnitKind.Air, 11, "interceptor", 2, parent: other);
		Wants(state, other);
		var second = new CAgent(Ger, 99) { Unit = other };
		germany.UnitAi.Agents.Add(second);
		needs = OpenHOI3.Sim.Economy.CProductionAi.TheatreNeeds(state, germany);
		Assert.Equal(1, needs[state.SubUnitTypes["interceptor"]]);

		// Before the first, there is no need yet for it to take from, and the first's is whole.
		germany.UnitAi.Agents.Remove(second);
		germany.UnitAi.Agents.Insert(0, second);
		needs = OpenHOI3.Sim.Economy.CProductionAi.TheatreNeeds(state, germany);
		Assert.Equal(3, needs[state.SubUnitTypes["interceptor"]]);
		Assert.Same(headquarters, agent.Unit);
	}
}
