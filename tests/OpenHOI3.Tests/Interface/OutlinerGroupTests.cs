using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// How the outliner lists the player's groups and where a dragged row lands, against
/// <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public class OutlinerGroupTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly EOutlinerSection[] All = Enum.GetValues<EOutlinerSection>();

	/// <summary>Fleets 1 to 5 of as many ships as their number, and the air units 11 and 12 of one wing.</summary>
	private static CGameState State(out CCountry germany)
	{
		germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		foreach (int id in new[] { 1, 2, 3, 4, 5, 11, 12 })
		{
			bool isAir = id > 10;
			var unit = new CUnit(isAir ? EUnitKind.Air : EUnitKind.Navy, Ger) { Id = id, Name = "Unit " + id };
			for (int part = 0; part < (isAir ? 1 : id); part++)
			{
				unit.SubUnits.Add(new CSubUnit(new CSubUnitType("part", isAir ? EUnitBranch.Air : EUnitBranch.Naval)) { Unit = unit });
			}
			germany.Units.Add(unit);
		}
		return new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) }, new[] { germany });
	}

	private static List<COutlinerRow> Rows(CGameState state, bool arranged = true) =>
		COutlinerContents.Gather(state, Ger, All, _ => false, arranged);

	private static string Text(IEnumerable<COutlinerRow> rows) => string.Join(" ", rows.Select(row => row.IsTitle ? row.Section.ToString()
		: row.IsGroup ? row.Group!.Name + ":" + row.Held!.Count + ":" + row.Held.Parts : (row.Group is null ? "" : ">") + row.Unit!.Id));

	/// <summary>
	/// The rows: 0 the title, 1 the open group A, 2 and 3 its units 4 and 2, 4 the unit 1, 5 the closed group B of 3,
	/// 6 the unit 5, 7 the air units' title, 8 and 9 the air units.
	/// </summary>
	private static CGameState Arranged(out CCountry germany)
	{
		CGameState state = State(out germany);
		COutlinerLayout layout = germany.NavalLayout;
		layout.Items.Add(new COutlinerItem(1));
		layout.AddGroup("A").Units.AddRange(new[] { 4, 2 });
		var closed = new COutlinerGroup(2, "B") { IsOpen = false };
		closed.Units.Add(3);
		layout.Items.Add(new COutlinerItem(0, closed));
		return state;
	}

	[Fact]
	public void Groups_come_in_the_players_order_with_their_totals_and_a_closed_ones_units_are_not_listed()
	{
		CGameState state = Arranged(out CCountry germany);
		Assert.Equal("NavalUnits A:2:6 >4 >2 1 B:1:3 5 AirUnits 11 12", Text(Rows(state)));
		// The original's list, without the mod's windows or in a faithful game.
		Assert.Equal("NavalUnits 1 2 3 4 5 AirUnits 11 12", Text(Rows(state, arranged: false)));
		// One gone is passed over and one the layout does not name comes last.
		germany.Units.RemoveAll(unit => unit.Id == 4);
		germany.Units.Insert(0, new CUnit(EUnitKind.Navy, Ger) { Id = 9 });
		Assert.Equal("NavalUnits A:1:2 >2 1 B:1:3 9 5 AirUnits 11 12", Text(Rows(state)));
	}

	[Fact]
	public void A_group_with_nothing_in_it_is_still_listed()
	{
		CGameState state = State(out CCountry germany);
		germany.Units.Clear();
		germany.AirLayout.AddGroup("JGs Europe");
		Assert.Equal("AirUnits JGs Europe:0:0", Text(Rows(state)));
	}

	[Fact]
	public void A_closed_section_is_its_title_with_its_units_counted()
	{
		CGameState state = Arranged(out CCountry germany);
		germany.NavalLayout.IsOpen = false;
		List<COutlinerRow> rows = Rows(state);
		Assert.Equal("NavalUnits AirUnits 11 12", Text(rows));
		Assert.True(rows[0].IsClosed);
		Assert.Equal((5, 15), (rows[0].Held!.Count, rows[0].Held!.Parts));
		Assert.False(rows[1].IsClosed);
		Assert.Equal("5 · 15", COutlinerGroupText.Count(rows[0].Held!));
		Assert.Null(COutlinerDrop.Find(rows, rows[2], 0, 0.5f));
		// The original's title has none of it.
		Assert.Equal(new COutlinerRow(EOutlinerSection.NavalUnits, IsTitle: true), Rows(state, arranged: false)[0]);
	}

	[Fact]
	public void The_rows_are_the_same_until_the_units_change()
	{
		CGameState state = Arranged(out CCountry germany);
		List<COutlinerRow> rows = Rows(state);
		Assert.Equal(rows, Rows(state));
		germany.NavalLayout.Items[^1].Group!.Units.Add(5);                    // into the closed group
		Assert.NotEqual(rows, Rows(state));
	}

	[Fact]
	public void A_closed_group_is_marked_for_a_unit_that_moves_and_before_that_for_one_that_fights()
	{
		CGameState state = Arranged(out CCountry germany);
		COutlinerUnits held = Rows(state).First(row => row.IsGroup).Held!;
		Assert.Equal(0, COutlinerGroupText.Mark(held));
		germany.Units.First(unit => unit.Id == 4).Path.Add(1);
		Assert.Equal(1, COutlinerGroupText.Mark(held));
		new CCombat(1).Attacker.Add(germany.Units.First(unit => unit.Id == 2));
		Assert.Equal(2, COutlinerGroupText.Mark(held));
		Assert.Equal((1, 1), (held.Moving, held.Fighting));
	}

	[Fact]
	public void Ctrl_adds_units_takes_out_those_all_selected_and_lets_another_kind_go()
	{
		State(out CCountry germany);
		CUnit Unit(int id) => germany.Units.First(unit => unit.Id == id);
		var selection = new CSelection();
		COutlinerSelection.Toggle(selection, new[] { Unit(1) }, Ger);
		COutlinerSelection.Toggle(selection, new[] { Unit(1), Unit(2) }, Ger);
		Assert.Equal(new[] { Unit(1), Unit(2) }, selection.Units);
		COutlinerSelection.Toggle(selection, new[] { Unit(1) }, Ger);
		Assert.Equal(new[] { Unit(2) }, selection.Units);
		COutlinerSelection.Toggle(selection, Array.Empty<CUnit>(), Ger);        // an empty group
		Assert.Equal(new[] { Unit(2) }, selection.Units);
		COutlinerSelection.Toggle(selection, new[] { Unit(11), Unit(12) }, Ger);
		Assert.Equal(new[] { Unit(11), Unit(12) }, selection.Units);
		COutlinerSelection.Toggle(selection, new[] { Unit(12), Unit(11) }, Ger);
		Assert.Empty(selection.Units);
	}

	[Theory]
	[InlineData(0, 0.5f, 0, 0, 1, 1, false, false)]        // the title: the top
	[InlineData(1, 0.1f, 0, 0, 1, 1, false, false)]        // the head of the group's row: before it
	[InlineData(1, 0.5f, 1, 0, 0, 1, false, true)]         // its middle: into it
	[InlineData(1, 0.9f, 1, 4, 0, 2, true, false)]         // its foot, open: first in it
	[InlineData(2, 0.2f, 1, 4, 0, 2, true, false)]
	[InlineData(2, 0.8f, 1, 2, 0, 3, true, false)]
	[InlineData(3, 0.8f, 1, 0, 0, 4, true, false)]         // under its last unit: last in it
	[InlineData(4, 0.2f, 0, 1, 0, 4, false, false)]        // over the next: out of it
	[InlineData(4, 0.8f, 0, 0, 2, 5, false, false)]
	[InlineData(5, 0.5f, 2, 0, 0, 5, false, true)]
	[InlineData(5, 0.9f, 0, 5, 0, 6, false, false)]        // the foot of a closed one: after it
	[InlineData(6, 0.9f, 0, 0, 0, 7, false, false)]        // the last: the end
	[InlineData(7, 0.5f, 0, 0, 0, 7, false, false)]        // the next section's title: the end
	public void A_dragged_unit_lands(int row, float part, int group, int beforeUnit, int beforeGroup, int line, bool inside, bool onGroup)
	{
		List<COutlinerRow> rows = Rows(Arranged(out _));
		Assert.Equal(new COutlinerDropTarget(new COutlinerPlace(group, beforeUnit, beforeGroup), line, inside, onGroup),
			COutlinerDrop.Find(rows, rows[6], row, part));
	}

	[Theory]
	[InlineData(1, 0.5f, 0, 1, 1)]          // the upper half of the open group and its units
	[InlineData(2, 0.9f, 1, 0, 4)]          // the lower
	[InlineData(5, 0.2f, 0, 2, 5)]
	[InlineData(5, 0.5f, 5, 0, 6)]
	[InlineData(6, 0.9f, 0, 0, 7)]
	public void A_dragged_group_lands_between_the_others_and_never_in_one(int row, float part, int beforeUnit, int beforeGroup, int line)
	{
		List<COutlinerRow> rows = Rows(Arranged(out _));
		Assert.Equal(new COutlinerDropTarget(new COutlinerPlace(0, beforeUnit, beforeGroup), line),
			COutlinerDrop.Find(rows, rows[5], row, part));
	}

	/// <summary>
	/// By headquarters, the rows: 0 the title, 1 the open headquarters 21, 2 and 3 its units 1 and 3, 4 the unit 2 under none,
	/// 5 the closed headquarters 22 of unit 4, 6 the unit 5 under none, 7 the air units' title.
	/// </summary>
	private static CGameState Commanded(out CCountry germany)
	{
		CGameState state = Arranged(out germany);
		foreach ((int id, int[] under) in new[] { (21, new[] { 1, 3 }), (22, new[] { 4 }) })
		{
			var above = new CUnit(EUnitKind.Corps, Ger) { Id = id, Name = "HQ " + id };
			foreach (int unit in under)
			{
				CUnit moved = germany.Units.First(other => other.Id == unit);
				germany.Units.Remove(moved);
				moved.Parent = above;
				above.Children.Add(moved);
			}
			germany.Units.Add(above);
		}
		COutlinerLayout list = germany.NavalLayout.Headquarters;
		germany.NavalLayout.ByHeadquarters = true;
		list.Items.Add(new COutlinerItem(0, new COutlinerGroup(21, "")));
		list.Items.Add(new COutlinerItem(2));
		list.Items.Add(new COutlinerItem(0, new COutlinerGroup(22, "") { IsOpen = false }));
		return state;
	}

	/// <summary>The rows without the land units, whose section the headquarters are in themselves.</summary>
	private static List<COutlinerRow> Fleets(CGameState state) => COutlinerContents.Gather(state, Ger,
		All.Where(section => section != EOutlinerSection.LandUnits).ToArray(), _ => false, arranged: true);

	[Fact]
	public void By_headquarters_the_rows_are_those_straight_above_the_units()
	{
		CGameState state = Commanded(out CCountry germany);
		List<COutlinerRow> rows = Fleets(state).Where(row => row.Section == EOutlinerSection.NavalUnits).ToList();
		Assert.Equal(new[] { "", "HQ 21", "HQ 21", "HQ 21", "", "HQ 22", "" }, rows.Select(row => row.GroupName));
		Assert.Equal(new[] { 0, 0, 1, 3, 2, 0, 5 }, rows.Select(row => row.Unit?.Id ?? 0));
		Assert.Equal((true, true, false), (rows[0].ByHeadquarters, rows[1].IsGroupOpen, rows[5].IsGroupOpen));
		Assert.Equal((2, 4), (rows[1].Held!.Count, rows[1].Held!.Parts));
		Assert.Equal(Rows(state), Rows(state));
		// The groups are as they were.
		germany.NavalLayout.ByHeadquarters = false;
		Assert.Equal(new[] { "A", "B" }, Rows(state).Where(row => row.IsGroup).Select(row => row.GroupName));
	}

	[Theory]
	[InlineData(1, 0.1f, 1, 2)]             // its headquarters' row: first
	[InlineData(1, 0.9f, 1, 2)]
	[InlineData(2, 0.2f, 1, 2)]
	[InlineData(2, 0.8f, 3, 3)]
	[InlineData(3, 0.8f, 0, 4)]             // under the last: last
	public void By_headquarters_a_dragged_unit_lands_among_its_own(int row, float part, int beforeUnit, int line)
	{
		List<COutlinerRow> rows = Fleets(Commanded(out _));
		Assert.Equal(new COutlinerDropTarget(new COutlinerPlace(21, beforeUnit), line, IsInside: true),
			COutlinerDrop.Find(rows, rows[2], row, part));
	}

	[Fact]
	public void By_headquarters_nothing_lands_under_another()
	{
		List<COutlinerRow> rows = Fleets(Commanded(out _));
		foreach (int row in new[] { 0, 4, 5, 6, 7 })
		{
			Assert.Null(COutlinerDrop.Find(rows, rows[2], row, 0.5f));
		}
		// A unit under none goes beside a headquarters and never into it, as a headquarters does.
		Assert.Equal(new COutlinerDropTarget(new COutlinerPlace(BeforeGroup: 21), 1), COutlinerDrop.Find(rows, rows[6], 1, 0.5f));
		Assert.Equal(new COutlinerDropTarget(new COutlinerPlace(BeforeUnit: 2), 4), COutlinerDrop.Find(rows, rows[6], 3, 0.5f));
		Assert.Equal(new COutlinerDropTarget(new COutlinerPlace(BeforeUnit: 2), 4), COutlinerDrop.Find(rows, rows[5], 3, 0.5f));
		Assert.Equal(new COutlinerDropTarget(default, 7), COutlinerDrop.Find(rows, rows[1], 7, 0f));
	}

	[Fact]
	public void Nothing_lands_in_another_section()
	{
		List<COutlinerRow> rows = Rows(Arranged(out _));
		Assert.Null(COutlinerDrop.Find(rows, rows[6], 8, 0.5f));
		Assert.Null(COutlinerDrop.Find(rows, rows[6], 10, 0f));
		Assert.Null(COutlinerDrop.Find(rows, rows[8], 3, 0.5f));
		Assert.Equal(new COutlinerDropTarget(default, 10), COutlinerDrop.Find(rows, rows[8], 10, 0f));
	}
}
