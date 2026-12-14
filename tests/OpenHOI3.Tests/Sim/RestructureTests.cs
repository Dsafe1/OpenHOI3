using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Multiplayer;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// An enhanced game's restructuring of several units into units of one template, against
/// <c>docs/mechanics/restructure.md</c>: which units, what may be moved, how many a template can be made of, the plan,
/// its carrying out and the order. Berlin and Potsdam are Germany's; a division holds four brigades.
/// </summary>
public class RestructureTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private const int Berlin = 1;
	private const int Potsdam = 2;
	private const int Posen = 3;
	private const int Spandau = 4;
	private static readonly CTerrain Plains = new("plains", isWater: false, default);
	private const string HqGroup = "division_hq_unit_type";
	private const string InfantryGroup = "infantry_unit_type";

	private static readonly CSubUnitType Staff = Type("staff_brigade", group: HqGroup, priority: 20);
	private static readonly CSubUnitType GuardStaff = Type("guard_staff_brigade", group: HqGroup, priority: 20);
	private static readonly CSubUnitType Infantry = Type("infantry_brigade", group: InfantryGroup, priority: 10);
	private static readonly CSubUnitType Artillery = Type("artillery_brigade", priority: 5);
	private static readonly CSubUnitType Headquarters = Type("hq_brigade", priority: 30, buildable: false);
	private static readonly CSubUnitType Destroyer = Type("destroyer", EUnitBranch.Naval);
	private static readonly CSubUnitType Cruiser = Type("light_cruiser", EUnitBranch.Naval);
	private static readonly CSubUnitType Fighter = Type("fighter", EUnitBranch.Air);

	private static CSubUnitType Type(string key, EUnitBranch branch = EUnitBranch.Land, string group = "", int priority = 0,
		bool buildable = true)
	{
		var type = new CSubUnitType(key, branch) { UnitGroup = group };
		type.Stats.Values.Set(CSubUnitType.Priority, CFixedPoint.FromInt(priority));
		if (!buildable)
		{
			type.Flags[CUnitAvailability.IsBuildable] = false;
		}
		return type;
	}

	private static CGameState State(out CCountry germany, bool enhanced = true)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", AutoAssignLeaders = false };
		var poland = new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" };
		var types = new Dictionary<string, CSubUnitType>(StringComparer.OrdinalIgnoreCase);
		foreach (CSubUnitType type in new[] { Staff, GuardStaff, Infantry, Artillery, Headquarters, Destroyer, Cruiser, Fighter })
		{
			types[type.Key] = type;
		}
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				// Round Berlin: Posen to the east, Potsdam to the south, Spandau to the west behind an edge nothing passes.
				new CProvince(Berlin, "Berlin", isSea: false)
				{
					Owner = Ger, Controller = Ger, Terrain = Plains,
					Edges = new[]
					{
						Edge(Spandau, EProvinceEdgeKind.Impassable, bearing: 0), Edge(Potsdam, EProvinceEdgeKind.Plain, bearing: 750),
						Edge(Posen, EProvinceEdgeKind.Plain, bearing: 500),
					},
				},
				new CProvince(Potsdam, "Potsdam", isSea: false)
				{
					Owner = Ger, Controller = Ger, Terrain = Plains, Edges = new[] { Edge(Berlin, EProvinceEdgeKind.Plain, bearing: 250) },
				},
				new CProvince(Posen, "Posen", isSea: false)
				{
					Owner = Pol, Controller = Pol, Terrain = Plains, Edges = new[] { Edge(Berlin, EProvinceEdgeKind.Plain, bearing: 0) },
				},
				new CProvince(Spandau, "Spandau", isSea: false) { Owner = Ger, Controller = Ger, Terrain = Plains },
			},
			new[] { germany, poland }, CTestRoads.With())
		{
			SubUnitTypes = types,
			CombinedArmsGroups = new[]
			{
				new CCombinedArmsGroup(HqGroup, isBase: true, CFixedPoint.Zero),
				new CCombinedArmsGroup(InfantryGroup, isBase: false, CFixedPoint.Parse("0.1")),
			},
		};
		state.Defines.Set(CManpower.MilitarySection, CUnitAvailability.BrigadesInDivision, CFixedPoint.FromInt(4));
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state.Paved();
	}

	private static CProvinceEdge Edge(int to, EProvinceEdgeKind kind, int bearing)
	{
		return new CProvinceEdge(to, kind, 0, CFixedPoint.One) { Bearing = bearing };
	}

	private static CUnit Unit(CGameState state, CCountry country, EUnitKind kind, int province, params CSubUnitType[] brigades)
	{
		var unit = new CUnit(kind, country.Tag) { Id = ++state.LastUnitId, Location = province, Name = $"Unit {state.LastUnitId}" };
		foreach (CSubUnitType type in brigades)
		{
			var brigade = new CSubUnit(type) { Id = ++state.LastUnitId, Unit = unit, Name = type.Key };
			brigade.Stats.CopyFrom(type.Stats);
			unit.AddSubUnit(brigade);
		}
		country.Units.Add(unit);
		return unit;
	}

	private static CLeader Lead(CGameState state, CUnit unit, int id)
	{
		var leader = new CLeader(id) { Skill = 2, Rank = 1, Name = $"Leader {id}" };
		CLeaders.SetLeader(state, unit, leader, false, false);
		return leader;
	}

	private static string[] Keys(CUnit unit) => unit.SubUnits.Select(brigade => brigade.Type.Key).ToArray();

	private static CRestructureSlot[] Slots(params object[] places)
	{
		return places.Select(place => place is CSubUnitType type ? CRestructureSlot.Of(type) : CRestructureSlot.OfGroup((string)place))
			.ToArray();
	}

	[Fact]
	public void Three_or_more_idle_units_of_one_branch_standing_together_may_be_restructured_in_an_enhanced_game()
	{
		CGameState state = State(out CCountry germany);
		CUnit first = Unit(state, germany, EUnitKind.Division, Berlin, Infantry, Infantry);
		CUnit second = Unit(state, germany, EUnitKind.Division, Berlin, Infantry);
		CUnit third = Unit(state, germany, EUnitKind.Division, Berlin, Artillery);
		CUnit corps = Unit(state, germany, EUnitKind.Corps, Berlin, Headquarters, Infantry);
		CUnit away = Unit(state, germany, EUnitKind.Division, Potsdam, Infantry);
		CUnit fleet = Unit(state, germany, EUnitKind.Navy, Berlin, Destroyer);

		Assert.True(CRestructure.MayRestructure(state, new[] { first, second, third }));
		// A corps is a land unit as a division is.
		Assert.True(CRestructure.MayRestructure(state, new[] { first, second, corps }));
		Assert.False(CRestructure.MayRestructure(state, new[] { first, second }));           // two: the original's window
		Assert.False(CRestructure.MayRestructure(state, new[] { first, second, away }));     // apart
		Assert.False(CRestructure.MayRestructure(state, new[] { first, second, fleet }));    // two branches
		Assert.False(CRestructure.MayRestructure(state, new[] { first, second, second }));   // one named twice
		third.Path.Add(Potsdam);
		Assert.False(CRestructure.MayRestructure(state, new[] { first, second, third }));    // on its way
		third.Path.Clear();
		third.AttackDelay = CFixedPoint.One;
		Assert.False(CRestructure.MayRestructure(state, new[] { first, second, third }));    // an attack delay
		third.AttackDelay = CFixedPoint.Zero;
		third.Lender = Pol;
		Assert.False(CRestructure.MayRestructure(state, new[] { first, second, third }));    // on loan
		third.Lender = null;
		third.Transport = fleet;
		Assert.False(CRestructure.MayRestructure(state, new[] { first, second, third }));    // aboard a fleet
		third.Transport = null;
		Assert.True(CRestructure.MayRestructure(state, new[] { first, second, third }));

		// A faithful game has no restructuring.
		CGameState faithful = State(out CCountry other, enhanced: false);
		var units = new[]
		{
			Unit(faithful, other, EUnitKind.Division, Berlin, Infantry), Unit(faithful, other, EUnitKind.Division, Berlin, Infantry),
			Unit(faithful, other, EUnitKind.Division, Berlin, Infantry),
		};
		Assert.False(CRestructure.MayRestructure(faithful, units));
	}

	[Fact]
	public void A_headquarters_first_brigade_and_a_type_not_buildable_are_not_in_the_pool()
	{
		CGameState state = State(out CCountry germany);
		CUnit corps = Unit(state, germany, EUnitKind.Corps, Berlin, Headquarters, Infantry, Artillery);
		// A division whose first brigade is of a headquarters' group: it is a brigade like any other.
		CUnit division = Unit(state, germany, EUnitKind.Division, Berlin, Staff, Infantry);
		CUnit held = Unit(state, germany, EUnitKind.Division, Berlin, Headquarters, Infantry);

		List<CSubUnit> pool = CRestructure.Pool(new[] { corps, division, held });
		Assert.Equal(new[] { "infantry_brigade", "artillery_brigade", "staff_brigade", "infantry_brigade", "infantry_brigade" },
			pool.Select(brigade => brigade.Type.Key));
	}

	[Fact]
	public void The_most_units_of_a_template_is_what_the_scarcest_place_allows_a_groups_places_sharing_with_its_types()
	{
		CGameState state = State(out CCountry germany);
		var units = new[]
		{
			Unit(state, germany, EUnitKind.Division, Berlin, Staff, Infantry, Infantry, Artillery),
			Unit(state, germany, EUnitKind.Division, Berlin, GuardStaff, Infantry, Infantry),
			Unit(state, germany, EUnitKind.Division, Berlin, Staff, Infantry, Infantry, Infantry),
		};
		// Three staffs of the group, seven infantry, one artillery.
		Assert.Equal(0, CRestructure.Most(units, Array.Empty<CRestructureSlot>()));
		Assert.Equal(7, CRestructure.Most(units, Slots(Infantry)));
		Assert.Equal(3, CRestructure.Most(units, Slots(Infantry, Infantry)));
		Assert.Equal(3, CRestructure.Most(units, Slots(HqGroup, Infantry, Infantry)));
		Assert.Equal(1, CRestructure.Most(units, Slots(HqGroup, Infantry, Artillery)));
		// A place for the guard's staff by its type and one for any staff: three staffs make one such unit, not two.
		Assert.Equal(1, CRestructure.Most(units, Slots(GuardStaff, HqGroup)));
		Assert.Equal(1, CRestructure.Most(units, Slots(HqGroup, HqGroup)));
		Assert.Equal(0, CRestructure.Most(units, Slots(Cruiser)));

		Assert.True(CRestructure.MayForm(state, germany, units, Slots(HqGroup, Infantry, Infantry), 3));
		Assert.False(CRestructure.MayForm(state, germany, units, Slots(HqGroup, Infantry, Infantry), 4));     // not enough
		Assert.False(CRestructure.MayForm(state, germany, units, Slots(HqGroup, Infantry, Infantry), 0));
		Assert.False(CRestructure.MayForm(state, germany, units, Slots(Infantry, Infantry, Infantry, Infantry, Infantry), 1));   // five in a division of four
		Assert.False(CRestructure.MayForm(state, germany, units, Slots(Headquarters), 1));                    // a type that may not move
	}

	[Fact]
	public void The_units_that_hold_most_of_the_template_become_it_and_keep_their_names_and_leaders()
	{
		CGameState state = State(out CCountry germany);
		CUnit mixed = Unit(state, germany, EUnitKind.Division, Berlin, Artillery, Artillery, Infantry);
		CUnit near = Unit(state, germany, EUnitKind.Division, Berlin, Staff, Infantry, Infantry, Infantry);
		CUnit guard = Unit(state, germany, EUnitKind.Division, Berlin, GuardStaff, Infantry, Artillery);
		CUnit spare = Unit(state, germany, EUnitKind.Division, Berlin, Infantry, Infantry);
		CLeader nearLeader = Lead(state, near, 1);
		CLeader guardLeader = Lead(state, guard, 2);
		CLeader mixedLeader = Lead(state, mixed, 3);
		var units = new[] { mixed, near, guard, spare };
		CRestructureSlot[] template = Slots(HqGroup, Infantry, Infantry, Artillery);

		Assert.Equal(2, CRestructure.Most(units, template));
		CRestructurePlan plan = CRestructure.Plan(state, germany, units, template, 2);
		// The two that hold three of the four places each; the first selected holds two and is passed over.
		Assert.Equal(new[] { near, guard }, plan.Kept);
		Assert.Equal(2, plan.Formed);
		Assert.Equal(0, plan.Made);
		Assert.Equal(0, plan.Emptied);
		Assert.Equal(4, plan.LeftOver);   // twelve brigades, eight in the template
		Assert.Equal(2, plan.Moved);

		var order = new CRestructureCommand(Ger, units.Select(unit => unit.Id), template, 2);
		Assert.True(order.MayExecute(state));
		order.Execute(state);

		Assert.Equal(new[] { "staff_brigade", "infantry_brigade", "infantry_brigade", "artillery_brigade" }, Keys(near));
		Assert.Equal(new[] { "guard_staff_brigade", "infantry_brigade", "infantry_brigade", "artillery_brigade" }, Keys(guard));
		Assert.Same(nearLeader, near.Leader);
		Assert.Same(guardLeader, guard.Leader);
		Assert.Equal("Unit 5", near.Name);
		// Two moves in all: the infantry the second had too many of is the third's missing one - what a template unit does
		// not need is taken before anything of another unit's - and the artillery comes from the first.
		Assert.Equal(new[] { "infantry_brigade", "artillery_brigade" }, Keys(mixed));
		Assert.Same(mixedLeader, mixed.Leader);
		Assert.Equal(new[] { "infantry_brigade", "infantry_brigade" }, Keys(spare));
		Assert.All(units, unit => Assert.False(unit.IsRemoved));
		Assert.All(units, unit => Assert.All(unit.SubUnits, brigade => Assert.Same(unit, brigade.Unit)));
	}

	[Fact]
	public void More_units_than_were_selected_are_made_and_a_unit_left_with_nothing_goes()
	{
		CGameState state = State(out CCountry germany);
		CUnit first = Unit(state, germany, EUnitKind.Division, Berlin, Infantry, Infantry, Infantry, Infantry);
		CUnit second = Unit(state, germany, EUnitKind.Division, Berlin, Infantry, Infantry, Infantry, Infantry);
		CUnit third = Unit(state, germany, EUnitKind.Division, Berlin, Infantry, Infantry, Artillery);
		var units = new[] { first, second, third };

		// Ten infantry as five units of two: the three selected and two made.
		CRestructurePlan plan = CRestructure.Plan(state, germany, units, Slots(Infantry, Infantry), 5);
		Assert.Equal(new[] { first, second, third }, plan.Kept);
		Assert.Equal(3, plan.Made);   // two of the template and one for the artillery nobody has room for
		Assert.Equal(1, plan.LeftOver);

		int before = germany.AllUnits().Count();
		new CRestructureCommand(Ger, units.Select(unit => unit.Id), Slots(Infantry, Infantry), 5).Execute(state);
		List<CUnit> all = germany.AllUnits().Where(unit => !unit.IsRemoved).ToList();
		Assert.Equal(before + 3, all.Count);
		Assert.Equal(5, all.Count(unit => Keys(unit).SequenceEqual(new[] { "infantry_brigade", "infantry_brigade" })));
		Assert.Single(all, unit => Keys(unit).SequenceEqual(new[] { "artillery_brigade" }));
		Assert.All(all, unit => Assert.Equal(Berlin, unit.Location));
		Assert.All(all, unit => Assert.Equal(EUnitKind.Division, unit.Kind));

		// Three units of one infantry each made one unit of three: two selected units are left with nothing and go.
		CGameState other = State(out CCountry country);
		CUnit a = Unit(other, country, EUnitKind.Division, Berlin, Infantry);
		CUnit b = Unit(other, country, EUnitKind.Division, Berlin, Infantry);
		CUnit c = Unit(other, country, EUnitKind.Division, Berlin, Infantry);
		CLeader leader = Lead(other, b, 1);
		CRestructurePlan merge = CRestructure.Plan(other, country, new[] { a, b, c }, Slots(Infantry, Infantry, Infantry), 1);
		Assert.Equal(2, merge.Emptied);
		Assert.Equal(0, merge.Made);
		new CRestructureCommand(Ger, new[] { a.Id, b.Id, c.Id }, Slots(Infantry, Infantry, Infantry), 1).Execute(other);
		Assert.Equal(3, a.SubUnits.Count);
		Assert.True(b.IsRemoved);
		Assert.True(c.IsRemoved);
		// The emptied unit's leader is free again.
		Assert.Null(leader.Unit);
	}

	[Fact]
	public void A_corps_gives_what_it_holds_beyond_its_headquarters_and_is_never_one_of_the_templates_units()
	{
		CGameState state = State(out CCountry germany);
		CUnit corps = Unit(state, germany, EUnitKind.Corps, Berlin, Headquarters, Staff, Infantry, Infantry);
		CUnit first = Unit(state, germany, EUnitKind.Division, Berlin, Infantry);
		CUnit second = Unit(state, germany, EUnitKind.Division, Berlin, Artillery, Artillery);
		CLeader general = Lead(state, corps, 1);
		var units = new[] { corps, first, second };
		CRestructureSlot[] template = Slots(HqGroup, Infantry, Infantry, Infantry);

		CRestructurePlan plan = CRestructure.Plan(state, germany, units, template, 1);
		Assert.Equal(new[] { first }, plan.Kept);
		new CRestructureCommand(Ger, units.Select(unit => unit.Id), template, 1).Execute(state);
		Assert.Equal(new[] { "staff_brigade", "infantry_brigade", "infantry_brigade", "infantry_brigade" }, Keys(first));
		// The corps keeps its headquarters and its commander.
		Assert.Equal(new[] { "hq_brigade" }, Keys(corps));
		Assert.Same(general, corps.Leader);
		Assert.Equal(new[] { "artillery_brigade", "artillery_brigade" }, Keys(second));
	}

	[Fact]
	public void A_staff_kept_for_any_staffs_place_is_given_up_where_another_unit_asks_for_its_type()
	{
		CGameState state = State(out CCountry germany);
		// The template wants the guard's staff by type and any staff beside it. The first unit holds both guard's staffs
		// and keeps the second for "any staff" - until the second unit, which has none, asks for one by type.
		CUnit first = Unit(state, germany, EUnitKind.Division, Berlin, GuardStaff, GuardStaff);
		CUnit second = Unit(state, germany, EUnitKind.Division, Berlin, Staff, Staff);
		CUnit third = Unit(state, germany, EUnitKind.Division, Berlin, Infantry);
		var units = new[] { first, second, third };
		CRestructureSlot[] template = Slots(GuardStaff, HqGroup);

		Assert.Equal(2, CRestructure.Most(units, template));
		CRestructurePlan plan = CRestructure.Plan(state, germany, units, template, 2);
		Assert.Equal(new[] { first, second }, plan.Kept);
		Assert.Equal(2, plan.Moved);
		new CRestructureCommand(Ger, units.Select(unit => unit.Id), template, 2).Execute(state);
		Assert.Equal(new[] { "guard_staff_brigade", "staff_brigade" }, Keys(first));
		Assert.Equal(new[] { "staff_brigade", "guard_staff_brigade" }, Keys(second));
		Assert.Equal(new[] { "infantry_brigade" }, Keys(third));
	}

	[Fact]
	public void Fleets_have_no_limit_and_what_is_left_over_goes_to_one_unit()
	{
		CGameState state = State(out CCountry germany);
		CUnit first = Unit(state, germany, EUnitKind.Navy, Berlin, Cruiser, Destroyer, Destroyer, Destroyer, Destroyer, Destroyer);
		CUnit second = Unit(state, germany, EUnitKind.Navy, Berlin, Cruiser, Cruiser);
		CUnit third = Unit(state, germany, EUnitKind.Navy, Berlin, Destroyer);
		var units = new[] { first, second, third };
		CRestructureSlot[] template = Slots(Cruiser, Destroyer, Destroyer);

		Assert.Equal(3, CRestructure.Most(units, template));
		// A group is a land unit's alone.
		Assert.False(CRestructure.MayForm(state, germany, units, Slots(HqGroup), 1));
		new CRestructureCommand(Ger, units.Select(unit => unit.Id), template, 3).Execute(state);
		Assert.All(units, unit => Assert.Equal(1, unit.SubUnits.Count(ship => ship.Type == Cruiser)));
		Assert.All(units, unit => Assert.Equal(2, unit.SubUnits.Count(ship => ship.Type == Destroyer)));
		Assert.All(units, unit => Assert.False(unit.IsRemoved));

		// Two of them of one cruiser alone: every destroyer of the two is over, and goes to the third fleet.
		new CRestructureCommand(Ger, units.Select(unit => unit.Id), Slots(Cruiser), 2).Execute(state);
		Assert.Equal(new[] { 1, 1, 7 }, units.Select(unit => unit.SubUnits.Count).OrderBy(count => count));
		Assert.Equal(germany.AllUnits().Count(unit => !unit.IsRemoved), units.Length);
	}

	[Fact]
	public void The_order_is_its_countrys_travels_as_it_is_and_is_refused_whole_where_it_cannot_be_done()
	{
		CGameState state = State(out CCountry germany);
		CUnit first = Unit(state, germany, EUnitKind.Division, Berlin, Staff, Infantry, Infantry);
		CUnit second = Unit(state, germany, EUnitKind.Division, Berlin, Infantry, Infantry);
		CUnit third = Unit(state, germany, EUnitKind.Division, Berlin, Staff, Artillery);
		int[] ids = { first.Id, second.Id, third.Id };
		CRestructureSlot[] template = Slots(HqGroup, Infantry, Infantry);

		var order = new CRestructureCommand(Ger, ids, template, 2);
		Assert.True(COrderCheck.MayGive(order, Ger));
		Assert.False(COrderCheck.MayGive(order, Pol));

		// Too many, a unit that is not there and another country's units are refused, and nothing is changed.
		Assert.False(new CRestructureCommand(Ger, ids, template, 3).MayExecute(state));
		Assert.False(new CRestructureCommand(Ger, new[] { first.Id, second.Id, 9999 }, template, 1).MayExecute(state));
		Assert.False(new CRestructureCommand(Pol, ids, template, 1).MayExecute(state));
		new CRestructureCommand(Ger, ids, template, 3).Execute(state);
		Assert.Equal(new[] { "staff_brigade", "infantry_brigade", "infantry_brigade" }, Keys(first));
		Assert.Equal(new[] { "staff_brigade", "artillery_brigade" }, Keys(third));

		// Written for the wire - and so for a recording - and read back, it does what it did.
		CCommand sent = CWire.Read(CWire.Write(order), state);
		Assert.IsType<CRestructureCommand>(sent);
		Assert.True(sent.MayExecute(state));
		sent.Execute(state);
		Assert.Equal(new[] { "staff_brigade", "infantry_brigade", "infantry_brigade" }, Keys(first));
		// The second holds two of the three places and the third one, so the second takes the third's staff.
		Assert.Equal(new[] { "staff_brigade", "infantry_brigade", "infantry_brigade" }, Keys(second));
		Assert.Equal(new[] { "artillery_brigade" }, Keys(third));

		// A faithful game refuses it.
		CGameState faithful = State(out CCountry other, enhanced: false);
		int[] theirs =
		{
			Unit(faithful, other, EUnitKind.Division, Berlin, Infantry, Infantry).Id,
			Unit(faithful, other, EUnitKind.Division, Berlin, Infantry).Id,
			Unit(faithful, other, EUnitKind.Division, Berlin, Infantry).Id,
		};
		Assert.False(new CRestructureCommand(Ger, theirs, Slots(Infantry), 1).MayExecute(faithful));
	}

	[Fact]
	public void The_units_formed_are_sent_to_a_neighbour_as_a_move_order_sends_them_and_the_others_stay()
	{
		CGameState state = State(out CCountry germany);
		CUnit first = Unit(state, germany, EUnitKind.Division, Berlin, Staff, Infantry, Infantry);
		CUnit second = Unit(state, germany, EUnitKind.Division, Berlin, Infantry, Infantry);
		CUnit third = Unit(state, germany, EUnitKind.Division, Berlin, Staff, Artillery);
		var units = new[] { first, second, third };
		int[] ids = { first.Id, second.Id, third.Id };
		CRestructureSlot[] template = Slots(HqGroup, Infantry, Infantry);

		// Offered: Potsdam alone. Posen is Poland's, where Germany may not go, and nothing passes to Spandau.
		Assert.Equal(new[] { Potsdam }, CRestructure.Destinations(state, germany, units).Select(province => province.Id));
		Assert.True(CRestructure.IsNeighbour(state, units, Posen));
		Assert.False(CRestructure.IsNeighbour(state, units, Spandau));
		Assert.False(CRestructure.IsNeighbour(state, units, Berlin));

		// A province that is no neighbour, or none of the game's: refused whole.
		Assert.False(new CRestructureCommand(Ger, ids, template, 1, Spandau).MayExecute(state));
		Assert.False(new CRestructureCommand(Ger, ids, template, 1, 99).MayExecute(state));
		Assert.False(new CRestructureCommand(Ger, ids, template, 1, -1).MayExecute(state));

		// A neighbour the units may not enter: formed all the same, and nobody goes.
		var toPosen = new CRestructureCommand(Ger, ids, template, 1, Posen);
		Assert.True(toPosen.MayExecute(state));
		toPosen.Execute(state);
		Assert.All(units, unit => Assert.False(unit.IsMoving));

		// To Potsdam, written for the wire and read back: the two of the template go, the third stays.
		CCommand sent = CWire.Read(CWire.Write(new CRestructureCommand(Ger, ids, template, 2, Potsdam)), state);
		Assert.True(sent.MayExecute(state));
		sent.Execute(state);
		Assert.Equal(new[] { "staff_brigade", "infantry_brigade", "infantry_brigade" }, Keys(second));
		Assert.Equal(Potsdam, first.Path[^1]);
		Assert.Equal(Potsdam, second.Path[^1]);
		Assert.Equal(new[] { "artillery_brigade" }, Keys(third));
		Assert.False(third.IsMoving);
		Assert.Equal(Berlin, first.Location);
	}

	[Fact]
	public void A_unit_made_for_the_template_is_sent_too_and_air_units_are_sent_nowhere()
	{
		CGameState state = State(out CCountry germany);
		CUnit first = Unit(state, germany, EUnitKind.Division, Berlin, Infantry, Infantry, Artillery);
		CUnit second = Unit(state, germany, EUnitKind.Division, Berlin, Infantry);
		CUnit third = Unit(state, germany, EUnitKind.Division, Berlin, Infantry);
		int[] ids = { first.Id, second.Id, third.Id };

		// Four of one infantry brigade: the three selected and one made; the artillery is over and goes to a unit made for it.
		new CRestructureCommand(Ger, ids, Slots(Infantry), 4, Potsdam).Execute(state);
		List<CUnit> all = germany.AllUnits().Where(unit => !unit.IsRemoved).ToList();
		Assert.Equal(5, all.Count);
		Assert.Equal(4, all.Count(unit => unit.IsMoving && unit.Path[^1] == Potsdam && Keys(unit).SequenceEqual(new[] { "infantry_brigade" })));
		Assert.Single(all, unit => !unit.IsMoving && Keys(unit).SequenceEqual(new[] { "artillery_brigade" }));

		// Air units: no neighbour is theirs, none is offered, and an order naming one is refused.
		CSubUnitType wing = Fighter;
		CUnit[] air =
		{
			Unit(state, germany, EUnitKind.Air, Berlin, wing, wing), Unit(state, germany, EUnitKind.Air, Berlin, wing),
			Unit(state, germany, EUnitKind.Air, Berlin, wing),
		};
		Assert.Empty(CRestructure.Destinations(state, germany, air));
		Assert.False(CRestructure.IsNeighbour(state, air, Potsdam));
		Assert.False(new CRestructureCommand(Ger, air.Select(unit => unit.Id), Slots(wing), 2, Potsdam).MayExecute(state));
		Assert.True(new CRestructureCommand(Ger, air.Select(unit => unit.Id), Slots(wing), 2).MayExecute(state));
	}

	private const int Kiel = 1;
	private const int Hamburg = 2;
	private const int KielBay = 3;
	private const int Baltic = 4;

	/// <summary>
	/// Kiel, a port of Germany's that opens onto Kiel Bay and touches the Baltic too, with Hamburg inland beside it; and
	/// a destroyer that sails and has a range.
	/// </summary>
	private static CGameState SeaState(out CCountry germany, out CSubUnitType destroyer)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", AutoAssignLeaders = false };
		destroyer = new CSubUnitType("destroyer", EUnitBranch.Naval);
		destroyer.Stats.Values.Set(CMovementSpeed.MaximumSpeed, CFixedPoint.FromInt(20));
		destroyer.Stats.Values.Set(CUnitOrders.Range, CFixedPoint.FromInt(1000));
		var navalBase = new CBuilding(0, "naval_base", 10, "", CFixedPoint.Zero);
		var defines = new CDefines();
		defines.Set(CManpower.MilitarySection, CMovementSpeed.NavalSpeedModifier, CFixedPoint.Parse("0.5"));
		var kiel = new CProvince(Kiel, "Kiel", isSea: false)
		{
			Owner = Ger, Controller = Ger, CentreX = 10, CentreY = 10, PortSea = KielBay, SeaIndex = 0,
			Edges = new[]
			{
				Edge(Hamburg, EProvinceEdgeKind.Plain, bearing: 750), Edge(KielBay, EProvinceEdgeKind.Plain, bearing: 250),
				Edge(Baltic, EProvinceEdgeKind.Plain, bearing: 500),
			},
		};
		kiel.SetBuildingLevel(navalBase, CFixedPoint.FromInt(2));
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				kiel,
				new CProvince(Hamburg, "Hamburg", isSea: false)
				{
					Owner = Ger, Controller = Ger, CentreX = 10, CentreY = 0, Edges = new[] { Edge(Kiel, EProvinceEdgeKind.Plain, bearing: 250) },
				},
				new CProvince(KielBay, "Kiel Bay", isSea: true)
				{
					CentreX = 10, CentreY = 20, SeaIndex = 1,
					Edges = new[] { Edge(Kiel, EProvinceEdgeKind.Plain, bearing: 750), Edge(Baltic, EProvinceEdgeKind.Plain, bearing: 500) },
				},
				new CProvince(Baltic, "Baltic", isSea: true)
				{
					CentreX = 40, CentreY = 20, SeaIndex = 2,
					Edges = new[] { Edge(KielBay, EProvinceEdgeKind.Plain, bearing: 0), Edge(Kiel, EProvinceEdgeKind.Plain, bearing: 0) },
				},
			},
			new[] { germany }, buildings: new[] { navalBase }, defines: defines)
		{
			MapWidth = 1000,
			SubUnitTypes = new Dictionary<string, CSubUnitType>(StringComparer.OrdinalIgnoreCase) { [destroyer.Key] = destroyer },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		return state;
	}

	[Fact]
	public void Fleets_in_a_port_are_offered_the_sea_it_opens_onto_and_the_ones_formed_put_to_sea()
	{
		CGameState state = SeaState(out CCountry germany, out CSubUnitType destroyer);
		CUnit first = Unit(state, germany, EUnitKind.Navy, Kiel, destroyer, destroyer, destroyer);
		CUnit second = Unit(state, germany, EUnitKind.Navy, Kiel, destroyer);
		CUnit third = Unit(state, germany, EUnitKind.Navy, Kiel, destroyer);
		var fleets = new[] { first, second, third };
		foreach (CUnit fleet in fleets)
		{
			fleet.Base = Kiel;
		}

		// Out of a port a fleet steps only into the sea the port opens onto: not inland, and not into the other sea it touches.
		Assert.Equal(new[] { KielBay }, CRestructure.Destinations(state, germany, fleets).Select(province => province.Id));

		new CRestructureCommand(Ger, fleets.Select(fleet => fleet.Id), Slots(destroyer, destroyer), 2, KielBay).Execute(state);
		Assert.Equal(new[] { 2, 2, 1 }, fleets.Select(fleet => fleet.SubUnits.Count));
		Assert.Equal(KielBay, first.Path[^1]);
		Assert.Equal(KielBay, second.Path[^1]);
		Assert.False(third.IsMoving);
	}
}
