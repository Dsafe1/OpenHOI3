using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The player's own order and groups of fleets and air units, against <c>docs/mechanics/outliner.md</c>, section 10.
/// Germany has the fleets 1 to 4 and the air units 11 and 12.
/// </summary>
public class OutlinerLayoutTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static CGameState State(out CCountry germany, bool enhanced = true)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Kiel", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { germany });
		foreach (int id in new[] { 1, 2, 3, 4 })
		{
			germany.Units.Add(new CUnit(EUnitKind.Navy, Ger) { Id = id, Location = 1, Base = 1, Name = "Fleet " + id });
		}
		foreach (int id in new[] { 11, 12 })
		{
			germany.Units.Add(new CUnit(EUnitKind.Air, Ger) { Id = id, Location = 1, Base = 1, Name = "JG " + id });
		}
		state.LastUnitId = 12;
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state;
	}

	/// <summary>The command given as a recording plays it back: written out and read again first.</summary>
	private static bool Do(CGameState state, EOutlinerChange change, int subject = 0, string name = "", COutlinerPlace place = default,
		EUnitKind kind = EUnitKind.Navy, int[]? units = null)
	{
		using var buffer = new MemoryStream();
		using (var writer = new Utf8JsonWriter(buffer))
		{
			CCommandCodec.Write(writer, new CArrangeOutlinerCommand(Ger, kind, change, subject, name, place, units));
		}
		using JsonDocument document = JsonDocument.Parse(buffer.ToArray());
		CCommand command = CCommandCodec.Read(document.RootElement, state);
		if (!command.MayExecute(state))
		{
			return false;
		}
		command.Execute(state);
		return true;
	}

	/// <summary>The list as text: a unit's number, a group's name with its units, a closed one's in round brackets.</summary>
	private static string Text(COutlinerLayout layout) => string.Join(" ", layout.Items.Select(item => item.Group is not { } group
		? item.Unit.ToString()
		: group.Name + (group.IsOpen ? "[" : "(") + string.Join(" ", group.Units) + (group.IsOpen ? "]" : ")")));

	[Fact]
	public void A_unit_goes_before_another_and_last_where_none_is_named()
	{
		CGameState state = State(out CCountry germany);

		Assert.True(Do(state, EOutlinerChange.MoveUnit, 3, place: new COutlinerPlace(BeforeUnit: 1)));
		Assert.Equal("3 1 2 4", Text(germany.NavalLayout));
		Do(state, EOutlinerChange.MoveUnit, 1);
		Assert.Equal("3 2 4 1", Text(germany.NavalLayout));
		Do(state, EOutlinerChange.MoveUnit, 2, place: new COutlinerPlace(BeforeUnit: 2));        // before itself: stays
		Assert.Equal("3 2 4 1", Text(germany.NavalLayout));
		Do(state, EOutlinerChange.MoveUnit, 99, place: new COutlinerPlace(BeforeUnit: 3));       // nothing of the country's
		Assert.Equal("3 2 4 1", Text(germany.NavalLayout));
		// The other list is not touched, nor are the units.
		Assert.Empty(germany.AirLayout.Items);
		Assert.Equal(new[] { 1, 2, 3, 4, 11, 12 }, germany.Units.Select(unit => unit.Id));
	}

	[Fact]
	public void A_group_is_made_at_the_top_filled_moved_renamed_closed_and_taken_away_with_its_units_left_in_its_place()
	{
		CGameState state = State(out CCountry germany);
		COutlinerLayout layout = germany.NavalLayout;

		Do(state, EOutlinerChange.AddGroup, name: "Raiders");
		Assert.Equal("Raiders[] 1 2 3 4", Text(layout));
		int raiders = layout.Items[0].Group!.Id;
		Do(state, EOutlinerChange.MoveUnit, 2, place: new COutlinerPlace(raiders));
		Do(state, EOutlinerChange.MoveUnit, 4, place: new COutlinerPlace(raiders, BeforeUnit: 2));
		Assert.Equal("Raiders[4 2] 1 3", Text(layout));
		Do(state, EOutlinerChange.AddGroup, name: "North Sea");
		int north = layout.Items[0].Group!.Id;
		Assert.NotEqual(raiders, north);
		Do(state, EOutlinerChange.MoveUnit, 4, place: new COutlinerPlace(north));                // from one group into the other
		Do(state, EOutlinerChange.MoveGroup, north, place: new COutlinerPlace(BeforeUnit: 3));
		Assert.Equal("Raiders[2] 1 North Sea[4] 3", Text(layout));
		Do(state, EOutlinerChange.MoveGroup, north, place: new COutlinerPlace(BeforeGroup: raiders));
		Do(state, EOutlinerChange.RenameGroup, north, "Nordsee");
		Do(state, EOutlinerChange.CloseGroup, north);
		Assert.Equal("Nordsee(4) Raiders[2] 1 3", Text(layout));
		Do(state, EOutlinerChange.OpenGroup, north);
		Do(state, EOutlinerChange.MoveUnit, 4, place: new COutlinerPlace(BeforeUnit: 3));        // out of its group
		Assert.Equal("Nordsee[] Raiders[2] 1 4 3", Text(layout));
		Do(state, EOutlinerChange.DeleteGroup, raiders);
		Assert.Equal("Nordsee[] 2 1 4 3", Text(layout));
	}

	[Fact]
	public void Several_units_go_together_and_keep_the_order_the_list_has_them_in()
	{
		CGameState state = State(out CCountry germany);
		COutlinerLayout layout = germany.NavalLayout;
		Do(state, EOutlinerChange.AddGroup, name: "Raiders");
		int raiders = layout.Items[0].Group!.Id;

		Do(state, EOutlinerChange.MoveUnit, units: new[] { 4, 2 }, place: new COutlinerPlace(raiders));
		Assert.Equal("Raiders[2 4] 1 3", Text(layout));
		// From a group and from the list, before one that stays.
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 3, 4 }, place: new COutlinerPlace(BeforeUnit: 1));
		Assert.Equal("Raiders[2] 4 3 1", Text(layout));
		// Before one of themselves: before the first after it that stays, or last.
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 4, 1 }, place: new COutlinerPlace(BeforeUnit: 4));
		Assert.Equal("Raiders[2] 4 1 3", Text(layout));
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 4, 3 }, place: new COutlinerPlace(BeforeUnit: 3));
		Assert.Equal("Raiders[2] 1 4 3", Text(layout));
		// And in a group.
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 1, 4, 3 }, place: new COutlinerPlace(raiders, BeforeUnit: 2));
		Assert.Equal("Raiders[1 4 3 2]", Text(layout));
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 1, 3 }, place: new COutlinerPlace(raiders, BeforeUnit: 3));
		Assert.Equal("Raiders[4 1 3 2]", Text(layout));
		// Before a group, past one of themselves that stands before it.
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 4, 1, 2 }, place: new COutlinerPlace(BeforeGroup: raiders));
		Assert.Equal("4 1 2 Raiders[3]", Text(layout));
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 4, 3 }, place: new COutlinerPlace(BeforeGroup: raiders));
		Assert.Equal("1 2 4 3 Raiders[]", Text(layout));
	}

	[Fact]
	public void A_group_is_sorted_by_name_and_by_size()
	{
		CGameState state = State(out CCountry germany);
		foreach ((int id, string name, int ships) in new[] { (1, "JG 132", 2), (2, "JG 26", 1), (3, "jg 3", 2), (4, "Alpha", 1) })
		{
			CUnit unit = germany.Units.First(unit => unit.Id == id);
			unit.Name = name;
			for (int ship = 0; ship < ships; ship++)
			{
				unit.SubUnits.Add(new CSubUnit(new CSubUnitType("destroyer", EUnitBranch.Naval)) { Unit = unit });
			}
		}
		Do(state, EOutlinerChange.AddGroup, name: "All");
		int all = germany.NavalLayout.Items[0].Group!.Id;
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 1, 2, 3, 4 }, place: new COutlinerPlace(all));

		Do(state, EOutlinerChange.SortGroupByName, all);
		Assert.Equal("All[4 3 2 1]", Text(germany.NavalLayout));
		Do(state, EOutlinerChange.SortGroupBySize, all);
		Assert.Equal("All[3 1 4 2]", Text(germany.NavalLayout));
		Assert.False(Do(state, EOutlinerChange.SortGroupByName, all + 1));
	}

	[Theory]
	[InlineData("JG 26", "JG 132", -1)]
	[InlineData("JG 132", "jg 132", 0)]
	[InlineData("U 007", "U 7", 0)]
	[InlineData("U 7", "U 7b", -1)]
	[InlineData("2. Flotte", "10. Flotte", -1)]
	[InlineData("", "A", -1)]
	[InlineData("B", "A 9", 1)]
	public void Names_are_ordered_with_their_numbers_by_value(string first, string second, int order)
	{
		Assert.Equal(order, Math.Sign(CUnitNameOrder.Instance.Compare(first, second)));
		Assert.Equal(-order, Math.Sign(CUnitNameOrder.Instance.Compare(second, first)));
	}

	[Fact]
	public void A_section_is_closed_and_opened_and_a_new_group_opens_it()
	{
		CGameState state = State(out CCountry germany);
		Assert.True(germany.NavalLayout.IsUntouched);
		Assert.True(Do(state, EOutlinerChange.CloseSection));
		Assert.False(germany.NavalLayout.IsOpen);
		Assert.True(germany.AirLayout.IsUntouched);
		Do(state, EOutlinerChange.OpenSection);
		Assert.True(germany.NavalLayout.IsOpen);
		Do(state, EOutlinerChange.CloseSection);
		Do(state, EOutlinerChange.AddGroup, name: "Raiders");
		Assert.True(germany.NavalLayout.IsOpen);
	}

	/// <summary>Headquarters 21 over the fleets 1, 3 and the air unit 11, and 22 over fleet 4: fleet 2 has none.</summary>
	private static CGameState Commanded(out CCountry germany)
	{
		CGameState state = State(out germany);
		CCountry country = germany;
		foreach ((int id, int[] under) in new[] { (21, new[] { 1, 3, 11 }), (22, new[] { 4 }) })
		{
			var above = new CUnit(EUnitKind.Corps, Ger) { Id = id, Location = 1, Base = 1, Name = "HQ " + id };
			foreach (int unit in under)
			{
				Put(country, unit, above);
			}
			country.Units.Add(above);
		}
		return state;
	}

	private static void Put(CCountry country, int unit, CUnit above)
	{
		CUnit moved = Unit(country, unit);
		(moved.Parent?.Children ?? country.Units).Remove(moved);
		moved.Parent = above;
		above.Children.Add(moved);
	}

	private static CUnit Unit(CCountry country, int id)
	{
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.Id == id)
			{
				return unit;
			}
		}
		throw new ArgumentException("no unit " + id);
	}

	/// <summary>The list of headquarters as text, a headquarters by its number.</summary>
	private static string Commands(COutlinerLayout layout) => string.Join(" ", layout.Headquarters.Items.Select(item =>
		item.Group is not { } group ? item.Unit.ToString()
		: group.Id + (group.IsOpen ? "[" : "(") + string.Join(" ", group.Units) + (group.IsOpen ? "]" : ")")));

	[Fact]
	public void The_section_is_shown_by_headquarters_and_in_groups_again_and_each_list_keeps_its_own_order()
	{
		CGameState state = Commanded(out CCountry germany);
		COutlinerLayout layout = germany.NavalLayout;
		Do(state, EOutlinerChange.AddGroup, name: "Raiders");
		string groups = Text(layout);

		Assert.True(Do(state, EOutlinerChange.ShowHeadquarters));
		Assert.True(layout.ByHeadquarters);
		Assert.False(germany.AirLayout.ByHeadquarters);
		Assert.True(Do(state, EOutlinerChange.MoveGroup, 22, place: new COutlinerPlace(BeforeGroup: 21)));
		Assert.Equal("2 22[4] 21[1 3]", Commands(layout));
		Assert.True(Do(state, EOutlinerChange.CloseGroup, 21));
		Assert.Equal("2 22[4] 21(1 3)", Commands(layout));
		Assert.Equal(groups, Text(layout));

		Assert.True(Do(state, EOutlinerChange.ShowGroups));
		Assert.False(layout.ByHeadquarters);
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 3 }, place: new COutlinerPlace(layout.Items[0].Group!.Id));
		Assert.Equal("2 22[4] 21(1 3)", Commands(layout));
	}

	[Fact]
	public void Under_headquarters_units_move_among_their_own_alone_and_keep_their_commander()
	{
		CGameState state = Commanded(out CCountry germany);
		Do(state, EOutlinerChange.ShowHeadquarters);
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 3 }, place: new COutlinerPlace(21, BeforeUnit: 1));
		Assert.Equal("2 21[3 1] 22[4]", Commands(germany.NavalLayout));
		// One of another headquarters, and one of none, stay where they are.
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 3, 4, 2 }, place: new COutlinerPlace(21));
		Assert.Equal("2 21[1 3] 22[4]", Commands(germany.NavalLayout));
		Do(state, EOutlinerChange.MoveUnit, units: new[] { 1, 2 }, place: default);
		Assert.Equal("21[1 3] 22[4] 2", Commands(germany.NavalLayout));
		Assert.Equal(21, Unit(germany, 1).Parent!.Id);
		Assert.Null(Unit(germany, 2).Parent);
	}

	[Fact]
	public void Headquarters_are_sorted_under_but_not_made_renamed_or_deleted()
	{
		CGameState state = Commanded(out CCountry germany);
		Unit(germany, 1).Name = "Z";
		Do(state, EOutlinerChange.ShowHeadquarters);
		Assert.True(Do(state, EOutlinerChange.SortGroupByName, 21));
		Assert.Equal("2 21[3 1] 22[4]", Commands(germany.NavalLayout));
		Assert.False(Do(state, EOutlinerChange.AddGroup, name: "Raiders"));
		Assert.False(Do(state, EOutlinerChange.RenameGroup, 21, "Raiders"));
		Assert.False(Do(state, EOutlinerChange.DeleteGroup, 21));
		Assert.False(Do(state, EOutlinerChange.CloseGroup, 23));
		// 22 has no air unit, so the air units' section has it not.
		Do(state, EOutlinerChange.ShowHeadquarters, kind: EUnitKind.Air);
		Assert.True(Do(state, EOutlinerChange.CloseGroup, 21, kind: EUnitKind.Air));
		Assert.False(Do(state, EOutlinerChange.CloseGroup, 22, kind: EUnitKind.Air));
		Assert.Equal("HQ 21", Unit(germany, 21).Name);
	}

	[Fact]
	public void The_list_follows_the_command_as_it_changes()
	{
		CGameState state = Commanded(out CCountry germany);
		COutlinerLayout layout = germany.NavalLayout;
		Do(state, EOutlinerChange.ShowHeadquarters);
		Do(state, EOutlinerChange.MoveGroup, 22, place: new COutlinerPlace(BeforeUnit: 2));
		Assert.Equal("22[4] 2 21[1 3]", Commands(layout));

		Put(germany, 1, Unit(germany, 22));
		Put(germany, 2, Unit(germany, 21));
		layout.Headquarters.BringUpToDate(germany);
		Assert.Equal("22[4 1] 21[3 2]", Commands(layout));
		// A headquarters with nothing left under it is gone from the list, and one with something again is last.
		Put(germany, 1, Unit(germany, 21));
		Put(germany, 4, Unit(germany, 21));
		layout.Headquarters.BringUpToDate(germany);
		Assert.Equal("21[3 2 1 4]", Commands(layout));
		// A fleet under a fleet is that one's, and not a headquarters' of its own.
		Put(germany, 4, Unit(germany, 3));
		Assert.Null(COutlinerLayout.HeadquartersOf(Unit(germany, 4)));
	}

	[Fact]
	public void What_cannot_be_done_is_refused()
	{
		CGameState state = State(out CCountry germany);
		Assert.False(Do(state, EOutlinerChange.AddGroup, name: "  "));
		Assert.False(Do(state, EOutlinerChange.AddGroup, name: "\"§"));
		Assert.False(Do(state, EOutlinerChange.RenameGroup, 1, "Raiders"));
		Assert.False(Do(state, EOutlinerChange.MoveGroup, 1));
		Assert.False(Do(state, EOutlinerChange.AddGroup, name: "Armies", kind: EUnitKind.Division));
		Assert.True(Do(state, EOutlinerChange.AddGroup, name: new string('a', 60)));
		Assert.Equal(COutlinerGroup.MostCharacters, germany.NavalLayout.Items[0].Group!.Name.Length);

		CGameState faithful = State(out _, enhanced: false);
		Assert.False(Do(faithful, EOutlinerChange.AddGroup, name: "Raiders"));
	}

	[Fact]
	public void A_new_unit_comes_last_and_one_gone_is_left_out_at_the_next_change()
	{
		CGameState state = State(out CCountry germany);
		Do(state, EOutlinerChange.MoveUnit, 4, place: new COutlinerPlace(BeforeUnit: 1));
		germany.Units.RemoveAll(unit => unit.Id == 2);
		germany.Units.Insert(0, new CUnit(EUnitKind.Navy, Ger) { Id = 20, Location = 1 });
		Do(state, EOutlinerChange.AddGroup, name: "Raiders");
		Assert.Equal("Raiders[] 4 1 3 20", Text(germany.NavalLayout));
	}

	[Fact]
	public void A_unit_made_out_of_another_joins_its_group_and_out_of_one_in_none_does_not()
	{
		CGameState state = State(out CCountry germany);
		Do(state, EOutlinerChange.AddGroup, name: "Raiders");
		int raiders = germany.NavalLayout.Items[0].Group!.Id;
		Do(state, EOutlinerChange.MoveUnit, 2, place: new COutlinerPlace(raiders));
		Do(state, EOutlinerChange.MoveUnit, 3, place: new COutlinerPlace(raiders));

		new CCreateUnitCommand(Ger, 0, EUnitKind.Navy, 1, 1, 0, madeFrom: 2).Execute(state);
		new CCreateUnitCommand(Ger, 0, EUnitKind.Navy, 1, 1, 0, madeFrom: 1).Execute(state);
		new CCreateUnitCommand(Ger, 0, EUnitKind.Navy, 1, 1, 0).Execute(state);
		Assert.Equal("Raiders[2 13 3] 1 4", Text(germany.NavalLayout));

		// And by the split of a unit.
		CUnit fleet = germany.Units.First(unit => unit.Id == 3);
		var type = new CSubUnitType("destroyer", EUnitBranch.Naval);
		for (int ship = 0; ship < 3; ship++)
		{
			fleet.SubUnits.Add(new CSubUnit(type) { Id = 100 + ship, Unit = fleet, Name = "Z" + ship });
		}
		CUnitSplit.Split(state, germany, fleet);
		List<int> made = germany.Units.Where(unit => unit.Id > 15).Select(unit => unit.Id).ToList();
		Assert.Equal(2, made.Count);
		Assert.Equal(new[] { 2, 13, 3 }.Concat(made).Order(), germany.NavalLayout.Group(raiders)!.Units.Order());
	}
}
