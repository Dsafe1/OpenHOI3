using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Tests.Sim;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What an enhanced game's restructuring window holds and says (<c>docs/mechanics/restructure.md</c>, section 6): its two
/// lists, the template put together in it, the number of units, and its texts. A division holds four brigades.
/// </summary>
public class RestructureWindowTests
{
	private static readonly CCountryTag Ger = new("GER");
	private const int Berlin = 1;
	private const int Potsdam = 2;
	private const int Dessau = 3;
	private static readonly CTerrain Plains = new("plains", isWater: false, default);
	private const string HqGroup = "division_hq_unit_type";
	private const string InfantryGroup = "infantry_unit_type";

	private static readonly CSubUnitType Staff = Type("staff_brigade", 1, group: HqGroup, priority: 20);
	private static readonly CSubUnitType GuardStaff = Type("guard_staff_brigade", 2, group: HqGroup, priority: 22);
	private static readonly CSubUnitType Infantry = Type("infantry_brigade", 3, group: InfantryGroup, priority: 10);
	private static readonly CSubUnitType Artillery = Type("artillery_brigade", 4, priority: 5);
	private static readonly CSubUnitType Engineer = Type("engineer_brigade", 5, priority: 5);
	private static readonly CSubUnitType Destroyer = Type("destroyer", 6, EUnitBranch.Naval);

	private static CSubUnitType Type(string key, int index, EUnitBranch branch = EUnitBranch.Land, string group = "", int priority = 0)
	{
		var type = new CSubUnitType(key, branch) { UnitGroup = group, DatabaseIndex = index };
		type.Stats.Values.Set(CSubUnitType.Priority, CFixedPoint.FromInt(priority));
		return type;
	}

	private static CGameState State(out CCountry germany)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", AutoAssignLeaders = false };
		var types = new Dictionary<string, CSubUnitType>(StringComparer.OrdinalIgnoreCase);
		foreach (CSubUnitType type in new[] { Staff, GuardStaff, Infantry, Artillery, Engineer, Destroyer })
		{
			types[type.Key] = type;
		}
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				// Potsdam lies to the south of Berlin and Dessau to the east; the edges are given the other way round.
				new CProvince(Berlin, "Berlin", isSea: false)
				{
					Owner = Ger, Controller = Ger, Terrain = Plains,
					Edges = new[]
					{
						new CProvinceEdge(Potsdam, EProvinceEdgeKind.Plain, 0, CFixedPoint.One) { Bearing = 750 },
						new CProvinceEdge(Dessau, EProvinceEdgeKind.Plain, 0, CFixedPoint.One) { Bearing = 500 },
					},
				},
				new CProvince(Potsdam, "Potsdam", isSea: false) { Owner = Ger, Controller = Ger, Terrain = Plains },
				new CProvince(Dessau, "Dessau", isSea: false) { Owner = Ger, Controller = Ger, Terrain = Plains },
			},
			new[] { germany }, CTestRoads.With())
		{
			SubUnitTypes = types,
			CombinedArmsGroups = new[]
			{
				new CCombinedArmsGroup(HqGroup, isBase: true, CFixedPoint.Zero),
				new CCombinedArmsGroup(InfantryGroup, isBase: false, CFixedPoint.Parse("0.1")),
			},
		};
		state.Defines.Set(CManpower.MilitarySection, CUnitAvailability.BrigadesInDivision, CFixedPoint.FromInt(4));
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		return state.Paved();
	}

	private static CUnit Unit(CGameState state, CCountry country, EUnitKind kind, params CSubUnitType[] brigades)
	{
		var unit = new CUnit(kind, country.Tag) { Id = ++state.LastUnitId, Location = Berlin, Name = $"Unit {state.LastUnitId}" };
		foreach (CSubUnitType type in brigades)
		{
			var brigade = new CSubUnit(type) { Id = ++state.LastUnitId, Unit = unit, Name = type.Key };
			brigade.Stats.CopyFrom(type.Stats);
			unit.AddSubUnit(brigade);
		}
		country.Units.Add(unit);
		return unit;
	}

	private static CRestructureDesign Design(out CGameState state, bool grouped)
	{
		state = State(out CCountry germany);
		var units = new[]
		{
			Unit(state, germany, EUnitKind.Division, Staff, Infantry, Infantry, Artillery),
			Unit(state, germany, EUnitKind.Division, GuardStaff, Infantry, Infantry, Engineer),
			Unit(state, germany, EUnitKind.Division, Staff, Infantry, Artillery),
		};
		return new CRestructureDesign(state, germany, units, grouped);
	}

	private static string Localise(string key) => key switch
	{
		"infantry_brigade" => "Infantry",
		"staff_brigade" => "Staff",
		"guard_staff_brigade" => "Guard Staff",
		HqGroup => "Division HQ",
		CRestructureText.AddTipKey => "Click to add",
		CRestructureText.SummaryKey => "$FORMED$ formed, $KEPT$ kept, $NEW$ new, $MOVED$ moved, $LEFT$ left, $SPARE$ spare, $EMPTIED$ emptied, $MADE$ made",
		CRestructureText.NoSummaryKey => "Nothing yet",
		CRestructureText.StayKey => "Stay here",
		_ => key,
	};

	[Fact]
	public void The_left_list_has_a_line_a_type_by_priority_and_one_line_for_a_base_group_where_they_are_grouped()
	{
		CRestructureDesign plain = Design(out _, grouped: false);
		List<CRestructureRow> rows = plain.Available();
		// The highest priority first, equals in the order the game holds the types.
		Assert.Equal(new[] { "guard_staff_brigade", "staff_brigade", "infantry_brigade", "artillery_brigade", "engineer_brigade" },
			rows.Select(row => row.Slot.Type!.Key));
		Assert.Equal(new[] { 1, 2, 5, 2, 1 }, rows.Select(row => row.Have));
		// Coloured by the combined arms group, counted from one; nought for a type in none.
		Assert.Equal(new[] { 1, 1, 2, 0, 0 }, rows.Select(row => row.GroupNumber));

		CRestructureDesign grouped = Design(out _, grouped: true);
		rows = grouped.Available();
		Assert.Equal(4, rows.Count);
		Assert.True(rows[0].Slot.IsGroup);
		Assert.Equal(HqGroup, rows[0].Slot.Group);
		Assert.Equal(3, rows[0].Have);
		// The group's line is made of its types, the highest priority first, whose counter stands for the line.
		Assert.Equal(new[] { ("guard_staff_brigade", 1), ("staff_brigade", 2) }, rows[0].Types.Select(pair => (pair.Type.Key, pair.Count)));
		Assert.Same(GuardStaff, rows[0].Shown);
		Assert.Equal("Division HQ", CRestructureText.Name(Localise, rows[0].Slot));
		Assert.Equal("Infantry", CRestructureText.Name(Localise, rows[1].Slot));
		// The infantry's group is no base group: its types keep their own lines.
		Assert.Same(Infantry, rows[1].Slot.Type);
	}

	[Fact]
	public void A_line_is_added_while_the_template_has_room_and_there_is_enough_for_one_unit()
	{
		CRestructureDesign design = Design(out _, grouped: true);
		CRestructureSlot staff = CRestructureSlot.OfGroup(HqGroup);
		CRestructureSlot infantry = CRestructureSlot.Of(Infantry);
		CRestructureSlot engineer = CRestructureSlot.Of(Engineer);

		Assert.Equal(0, design.Count);
		Assert.False(design.MayExecute);
		Assert.Null(design.Plan());
		Assert.Equal("Nothing yet", CRestructureText.Summary(Localise, design.Plan()));

		Assert.True(design.Add(staff));
		Assert.True(design.Add(infantry));
		// As many as there is enough for, until the player says a number.
		Assert.Equal(3, design.Most);
		Assert.Equal(3, design.Count);
		Assert.True(design.Add(infantry));
		Assert.Equal(2, design.Count);
		// One engineer in all: a second cannot be added.
		Assert.True(design.Add(engineer));
		Assert.False(design.MayAdd(engineer));
		Assert.Equal(1, design.Count);
		// Four places are a division's most.
		Assert.False(design.MayAdd(infantry));
		Assert.Equal("4/4", CRestructureText.Size(design));

		Assert.True(design.Remove(engineer));
		Assert.False(design.Remove(engineer));
		Assert.Equal(2, design.Count);
		Assert.Equal("2/2", CRestructureText.Units(design));
		Assert.Equal("3/4", CRestructureText.Size(design));

		// The lists say it: the template's own lines, and how many the units to form take of what there is.
		List<CRestructureRow> template = design.TemplateRows();
		Assert.Equal(new[] { "1", "2" }, template.Select(CRestructureText.Each));
		List<CRestructureRow> available = design.Available();
		Assert.Equal(new[] { "2/3", "4/5", "2", "1" }, available.Select(row => CRestructureText.Count(row, design.Count)));
		// A base group and the infantry's group: the infantry's ten in a hundred.
		Assert.Equal("10%", CRestructureText.CombinedArms(design));
	}

	[Fact]
	public void The_number_follows_what_there_is_enough_for_until_it_is_chosen_and_is_then_held_within_it()
	{
		CRestructureDesign design = Design(out _, grouped: true);
		design.Add(CRestructureSlot.Of(Infantry));
		Assert.Equal(5, design.Count);
		design.SetCount(2);
		Assert.Equal(2, design.Count);
		design.SetCount(9);
		Assert.Equal(5, design.Count);
		design.SetCount(0);
		Assert.Equal(1, design.Count);
		design.SetCount(4);
		// A second infantry in the template: five are enough for two, and the chosen four is held to that.
		design.Add(CRestructureSlot.Of(Infantry));
		Assert.Equal(2, design.Count);
		design.ToMost();
		design.Remove(CRestructureSlot.Of(Infantry));
		Assert.Equal(5, design.Count);
	}

	[Fact]
	public void Grouping_turns_a_types_place_into_its_groups_and_ungrouping_takes_the_groups_places_out()
	{
		CRestructureDesign design = Design(out _, grouped: false);
		design.Add(CRestructureSlot.Of(GuardStaff));
		design.Add(CRestructureSlot.Of(Infantry));
		Assert.Equal(1, design.Most);

		design.Grouped = true;
		Assert.Equal(new[] { CRestructureSlot.OfGroup(HqGroup), CRestructureSlot.Of(Infantry) }, design.Template);
		Assert.Equal(3, design.Most);

		design.Grouped = false;
		Assert.Equal(new[] { CRestructureSlot.Of(Infantry) }, design.Template);
	}

	[Fact]
	public void The_order_is_the_templates_and_the_summary_says_what_it_would_do()
	{
		CRestructureDesign design = Design(out CGameState state, grouped: true);
		design.Add(CRestructureSlot.OfGroup(HqGroup));
		design.Add(CRestructureSlot.Of(Infantry));
		design.Add(CRestructureSlot.Of(Infantry));
		Assert.True(design.MayExecute);

		CRestructurePlan plan = design.Plan()!;
		// The first two hold the three places already; eleven brigades, six in the template. Each of the two has one
		// brigade beyond the template, and the third unit has room for one of them: the other gets a unit made for it.
		Assert.Equal("2 formed, 2 kept, 0 new, 2 moved, 5 left, 1 spare, 0 emptied, 1 made", CRestructureText.Summary(Localise, plan));

		CRestructureCommand order = design.Order()!;
		Assert.True(order.MayExecute(state));
		order.Execute(state);
		Assert.Equal(new[] { 3, 3, 4 }, design.Units.Select(unit => unit.SubUnits.Count));
	}

	[Fact]
	public void A_groups_line_lists_its_types_and_a_line_takes_its_groups_colour_where_the_mod_has_one()
	{
		CRestructureDesign design = Design(out _, grouped: true);
		List<CRestructureRow> rows = design.Available();
		CTooltip group = CRestructureText.RowTooltip(Localise, rows[0], CRestructureText.AddTipKey);
		Assert.Equal("Click to add\n1 Guard Staff\n2 Staff", group.Text);
		CTooltip type = CRestructureText.RowTooltip(Localise, rows[1], CRestructureText.AddTipKey);
		Assert.Equal("Click to add", type.Text);

		// A built-in button that has its colour of a sprite: the same picture in the colour of that sprite's name with the
		// group's number after it, where there is such a sprite - the builder's line for the group.
		string button = new CBuiltInSprite("row", 270, 23, null, ColourOf: "GFX_row").Name;
		Assert.Equal("openhoi_builtin:row:270:23:@GFX_row", button);
		Assert.Equal("openhoi_builtin:row:270:23:@GFX_row2", CRestructureText.RowSprite(button, 2, name => name == "GFX_row2"));
		Assert.Null(CRestructureText.RowSprite(button, 3, name => name == "GFX_row2"));
		Assert.Null(CRestructureText.RowSprite(button, 0, _ => true));
		// One with a colour of its own, or none, has nothing to number and keeps its picture.
		Assert.Null(CRestructureText.RowSprite(new CBuiltInSprite("row", 270, 23, null).Name, 2, _ => true));
		// A sprite of a file: its name and the number, as the brigade builder's lines.
		Assert.Equal("GFX_row2", CRestructureText.RowSprite("GFX_row", 2, name => name == "GFX_row2"));
		Assert.Null(CRestructureText.RowSprite("GFX_row", 3, name => name == "GFX_row2"));
	}

	[Fact]
	public void Fleets_have_no_groups_and_no_limit_to_a_templates_places()
	{
		CGameState state = State(out CCountry germany);
		var fleets = new[]
		{
			Unit(state, germany, EUnitKind.Navy, Destroyer, Destroyer, Destroyer, Destroyer, Destroyer, Destroyer),
			Unit(state, germany, EUnitKind.Navy, Destroyer),
			Unit(state, germany, EUnitKind.Navy, Destroyer),
		};
		var design = new CRestructureDesign(state, germany, fleets, grouped: true);
		Assert.False(design.IsLand);
		for (int ship = 0; ship < 8; ship++)
		{
			Assert.True(design.Add(CRestructureSlot.Of(Destroyer)));
		}
		Assert.False(design.MayAdd(CRestructureSlot.Of(Destroyer)));
		Assert.Equal(1, design.Count);
	}

	[Fact]
	public void The_province_the_units_formed_go_to_is_stepped_round_the_compass_with_staying_among_the_choices()
	{
		CRestructureDesign design = Design(out CGameState state, grouped: true);
		Assert.True(design.OffersDestination);
		// From the north by the east: Dessau before Potsdam, whatever order the edges are held in.
		Assert.Equal(new[] { Dessau, Potsdam }, design.Destinations().Select(province => province.Id));
		Assert.Null(design.Destination);
		Assert.Equal("Stay here", CRestructureText.Destination(Localise, design));

		design.StepDestination(forward: true);
		Assert.Equal("Dessau", CRestructureText.Destination(Localise, design));
		design.StepDestination(forward: true);
		Assert.Equal("Potsdam", CRestructureText.Destination(Localise, design));
		design.StepDestination(forward: true);
		Assert.Null(design.Destination);
		design.StepDestination(forward: false);
		Assert.Equal(Potsdam, design.Destination!.Id);

		// The order names it, and the units of the template are sent there.
		design.Add(CRestructureSlot.OfGroup(HqGroup));
		design.Add(CRestructureSlot.Of(Infantry));
		design.Add(CRestructureSlot.Of(Infantry));
		design.Order()!.Execute(state);
		Assert.Equal(new[] { true, true, false }, design.Units.Select(unit => unit.IsMoving));
		Assert.Equal(Potsdam, design.Units[0].Path[^1]);

		// The window that comes up for what is left takes the choice of the one before, where its units may be sent there;
		// a province that is none of theirs is staying.
		Assert.Equal(Potsdam, new CRestructureDesign(state, state.Country(Ger)!, design.Units, grouped: true, Potsdam).Destination!.Id);
		Assert.Null(new CRestructureDesign(state, state.Country(Ger)!, design.Units, grouped: true, Berlin).Destination);
		Assert.Null(new CRestructureDesign(state, state.Country(Ger)!, design.Units, grouped: true, 99).Destination);

		// A province the units may no longer step into is let go of as the window is written.
		state.Province(Potsdam).Controller = new CCountryTag("POL");
		state.Province(Potsdam).Owner = new CCountryTag("POL");
		design.Refresh();
		Assert.Null(design.Destination);

		// Air units are offered none.
		CGameState other = State(out CCountry germany);
		var wing = new CSubUnitType("fighter", EUnitBranch.Air);
		var air = new[] { Unit(other, germany, EUnitKind.Air, wing), Unit(other, germany, EUnitKind.Air, wing), Unit(other, germany, EUnitKind.Air, wing) };
		var airDesign = new CRestructureDesign(other, germany, air, grouped: true);
		Assert.False(airDesign.OffersDestination);
		Assert.Empty(airDesign.Destinations());
		airDesign.StepDestination(forward: true);
		Assert.Null(airDesign.Destination);
	}
}
