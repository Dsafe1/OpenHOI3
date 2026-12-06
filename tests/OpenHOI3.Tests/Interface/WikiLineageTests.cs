using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A unit's lineage, battle honours, assignments, war diary and month by month; a fleet's patrols; a battle's opposing
/// forces; a province's rulers, units, worst day and edit war; a siege; and the lists of places
/// (<c>docs/mechanics/wiki.md</c>, section 4) - each from rows of the record written here.
/// </summary>
public class WikiLineageTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		"POL" => "Poland",
		"POL_ADJ" => "Polish",
		"infantry_brigade" => "Infantry",
		"artillery_brigade" => "Artillery",
		"destroyer" => "Destroyers",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Berlin, Warszawa (10 victory points), Poznan, the Baltic and Kiel; Germany and Poland. The record begun on 1 September
	/// 1939, its rows written by the test.
	/// </summary>
	private sealed class Game
	{
		public readonly CGameState State;
		public readonly long Start;
		private readonly CPlaythrough _record;

		public Game()
		{
			State = new CGameState(new CDate(1939, 9, 1),
				new[]
				{
					new CProvince(0, "", isSea: false),
					new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
					new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol, Points = 10 },
					new CProvince(3, "Poznan", isSea: false) { Owner = Pol, Controller = Pol },
					new CProvince(4, "Baltic Sea", isSea: true),
					new CProvince(5, "Kiel", isSea: false) { Owner = Ger, Controller = Ger },
				},
				new[]
				{
					new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
					new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				});
			State.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
			State.Playthrough.Start(State);
			_record = State.Playthrough;
			Start = State.TotalHours;
		}

		public int Of(string text) => _record.Texts.Of(text);

		public void Row(string table, long hour, params int[] figures) => _record.TableNamed(table)!.Add(hour, figures);

		public long Day(int days, int hour = 0) => Start + days * CGameState.HoursPerDay + hour;

		/// <summary>An engagement of land at a province: started, its sides' countries, ended with a winner, and its units.</summary>
		public void Land(int number, int province, long from, long to, int winner, params (int Unit, string Owner, int Side, int Dealt, int Lost)[] units)
		{
			Row("battle_started", from, number, (int)ECombatKind.Land, province, 10_000, 10_000, 0, 10_000, 0, 0, 0, 1, 0, 0);
			foreach (string tag in units.Select(u => u.Owner).Distinct())
			{
				Row("battle_country", to, number, Of(tag), units.First(u => u.Owner == tag).Side);
			}
			Row("battle_ended", to, number, (int)ECombatKind.Land, province, 0, 0, winner, 0, 0, 0, 0, 10_000, 0);
			foreach (var u in units)
			{
				Row("battle_unit", to, number, u.Unit, Of(u.Owner), u.Side, 0, (int)(u.Dealt * CBattleDamage.Fine), 0, 0, 0, u.Lost);
			}
		}

		public CWikiPage Page(EWikiKind kind, string id) => new CWiki(Localise).Page(State, new CWikiAddress(kind, id))!;
	}

	/// <summary>
	/// A German corps (10) under an army (11), a division made on day 2 under the corps (20), moved under the army on day 30
	/// and back on day 33, renamed, given a brigade, attacking Warszawa from Poznan twice and lost there in a pocket; a
	/// Polish division (30) at Warszawa; a German fleet (40) at Kiel that puts to sea and comes back.
	/// </summary>
	private static Game Poland()
	{
		var g = new Game();
		int ger = g.Of("GER"), pol = g.Of("POL");
		g.Row("unit_created", g.Start, 11, ger, (int)EUnitKind.Army, 1, g.Of("hq_brigade"), g.Of("4. Armee"), 0);
		g.Row("unit_created", g.Start, 10, ger, (int)EUnitKind.Corps, 1, g.Of("hq_brigade"), g.Of("II. Armeekorps"), 11);
		g.Row("unit_created", g.Start, 30, pol, (int)EUnitKind.Division, 2, g.Of("infantry_brigade"), g.Of("1 Dywizja"), 0);
		g.Row("unit_created", g.Start, 40, ger, (int)EUnitKind.Navy, 5, g.Of("destroyer"), g.Of("Zerstörerflottille"), 0);
		g.Row("unit_created", g.Day(2, 10), 20, ger, (int)EUnitKind.Division, 1, g.Of("infantry_brigade"), g.Of("3. Infanterie-Division"), 10);
		foreach ((int unit, int owner, string type) in new[] { (10, ger, "hq_brigade"), (11, ger, "hq_brigade"), (30, pol, "infantry_brigade"), (40, ger, "destroyer") })
		{
			g.Row("brigade_created", g.Start, unit * 10, unit, owner, g.Of(type), g.Of($"Brigade {unit}"));
		}
		g.Row("brigade_created", g.Day(2, 10), 200, 20, ger, g.Of("infantry_brigade"), g.Of("Brigade 200"));
		// Its road: to Poznan on day 3, two moves in one hour apart.
		g.Row("unit_moved", g.Day(3, 4), 20, 3);
		g.Row("unit_month", g.Day(30), 20, ger, 3000, 3, 0, 0, 0, 0);
		g.Row("unit_month", g.Day(61), 20, ger, 2500, 2, 0, 0, 0, 0);
		// Under the army for three days, then the corps again: the corps' stay one.
		g.Row("unit_parent", g.Day(30, 1), 20, 10, 11);
		g.Row("unit_parent", g.Day(33, 1), 20, 11, 10);
		g.Row("brigade_created", g.Day(35, 5), 201, 20, ger, g.Of("artillery_brigade"), g.Of("Brigade 201"));
		g.Row("unit_renamed", g.Day(36), 20, g.Of("3. Panzer-Division"));
		// Two battles at Warszawa, more than a month apart: lost on day 6, won on day 40 - Warszawa taken in the hour the
		// second ended.
		g.Land(1, 2, g.Day(4), g.Day(6, 6), 2, (20, "GER", 1, 5, 400), (30, "POL", 2, 4, 500));
		g.Land(2, 2, g.Day(38), g.Day(40, 12), 1, (20, "GER", 1, 9, 300), (30, "POL", 2, 3, 900));
		g.Row("province_controller", g.Day(40, 12), 2, pol, ger);
		g.Row("unit_moved", g.Day(40, 13), 20, 2);
		// Warszawa changes hands four times more within the month, German at the last: an edit war.
		g.Row("province_controller", g.Day(43), 2, ger, pol);
		g.Row("province_controller", g.Day(46), 2, pol, ger);
		g.Row("province_controller", g.Day(49), 2, ger, pol);
		g.Row("province_controller", g.Day(52), 2, pol, ger);
		// A pocket at Warszawa formed on day 56 and the division lost in it on day 100, with another German unit that day.
		g.Row("pocket_started", g.Day(63), 1, ger, pol, 0, 2, 1, 1, 10_000, 0, (int)g.Day(56));
		g.Row("unit_created", g.Day(60), 21, ger, (int)EUnitKind.Division, 2, g.Of("infantry_brigade"), g.Of("Wachtruppe"), 0);
		g.Row("brigade_created", g.Day(60), 210, 21, ger, g.Of("infantry_brigade"), g.Of("Brigade 210"));
		g.Row("pocket_unit", g.Day(100), 1, 20, ger, (int)EUnitRemoval.NoRetreat, (int)g.Day(100));
		g.Row("unit_removed", g.Day(100), 20, ger, 2, (int)EUnitRemoval.NoRetreat, 0);
		g.Row("unit_removed", g.Day(100), 21, ger, 2, (int)EUnitRemoval.CutOff, 0);
		g.Row("pocket_ended", g.Day(100), 1, (int)EPocketEnd.Destroyed, 1, 0, 0);
		// The fleet: out of Kiel on day 5, through the Baltic, home on day 9.
		g.Row("unit_moved", g.Day(5, 8), 40, 4);
		g.Row("unit_moved", g.Day(9, 2), 40, 5);
		g.State.SetClock(g.Day(120));
		return g;
	}

	[Fact]
	public void The_lineage_gives_each_step_a_verb_of_one_table()
	{
		CWikiPage page = Poland().Page(EWikiKind.Unit, "20");
		CWikiSection lineage = page.Sections.Single(s => s.Heading == "Lineage");
		Assert.Equal(new[]
		{
			"Constituted 3 September 1939 at Berlin as the 3. Infanterie-Division, under the II. Armeekorps",
			"Redesignated 7 October 1939 as the 3. Panzer-Division",
			"Destroyed 10 December 1939 in the Warszawa pocket",
		}, lineage.Blocks[0].List!.Items.Select(Says));
		// The three days under the army are no assignment, and the corps' stay goes on through them.
		Assert.DoesNotContain(lineage.Blocks[0].List!.Items, i => Says(i).Contains("4. Armee"));
		// A unit of the start is in service at the start, never constituted.
		CWikiSection polish = Poland().Page(EWikiKind.Unit, "30").Sections.Single(s => s.Heading == "Lineage");
		Assert.Equal("In service at the start of the game as the 1 Dywizja, at Warszawa", Says(polish.Blocks[0].List!.Items[0]));
	}

	[Fact]
	public void Honours_are_the_battles_won_by_place_and_year_the_most_dealt_in_bold()
	{
		CWikiPage page = Poland().Page(EWikiKind.Unit, "20");
		CWikiSection honours = page.Sections.Single(s => s.Heading == "Battle honours");
		Assert.Equal("The 3. Panzer-Division won one battle honour. Honours in bold are emblazoned.", Says(honours.Blocks[0].Paragraph!));
		var line = honours.Blocks[1].Paragraph!;
		Assert.Equal("Outside any war: Warszawa 1939.", Says(line));
		CWikiRun honour = line.Single(r => r.Text == "Warszawa 1939");
		Assert.True(honour.Bold);
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, "2"), honour.Link);
		// The Polish division won the first battle, in which it dealt something too.
		CWikiSection polish = Poland().Page(EWikiKind.Unit, "30").Sections.Single(s => s.Heading == "Battle honours");
		Assert.Equal("Outside any war: Warszawa 1939.", Says(polish.Blocks[1].Paragraph!));
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, "1"), polish.Blocks[1].Paragraph!.Single(r => r.Text == "Warszawa 1939").Link);
	}

	[Fact]
	public void Assignments_hold_the_command_above_as_it_stood()
	{
		CWikiSection assignments = Poland().Page(EWikiKind.Unit, "20").Sections.Single(s => s.Heading == "Assignments");
		CWikiTable table = assignments.Blocks[0].Table!;
		Assert.Equal(new[] { "From", "To", "Days", "Corps", "Army" }, table.Columns.Select(c => c.Header));
		var row = table.Rows.Single().Cells.Select(Says).ToList();
		// The days between the two dates shown, 3 September to 10 December: 98, not whole spans of 24 hours (97).
		Assert.Equal(new[] { "3 Sep 1939", "10 Dec 1939", "98", "II. Armeekorps", "4. Armee" }, row);
	}

	[Fact]
	public void The_war_diary_tells_each_row_in_a_fixed_sentence_and_folds_the_quiet_days()
	{
		CWikiSection diary = Poland().Page(EWikiKind.Unit, "20").Sections.Single(s => s.Heading == "War diary");
		var september = diary.Blocks[0].Fold!;
		Assert.Equal(("September 1939", "five entries"), (september.Label, september.Count));
		var lines = september.Blocks[0].Timeline!.Entries.Select(e => (e.When, Says(e.Runs))).ToList();
		Assert.Equal(new[]
		{
			("3 September", "10:00, Berlin: raised."),
			("4 September", "04:00, Berlin: moved to Poznan."),
			("5–6 September", "at Poznan."),
			("7 September", "06:00, Poznan: attacked the Polish positions in the Battle of Warszawa; thrown back."),
			("8–30 September", "at Poznan."),
		}, lines);
		// October's men on the first head its month; the battle won there; and its end in the pocket.
		var october = diary.Blocks[1].Fold!;
		Assert.Equal("300 men on the 1st", diary.Blocks.Select(b => b.Fold).First(f => f!.Label == "October 1939")!.Count);
		Assert.Contains(diary.Blocks.Select(b => b.Fold!).Where(f => f is not null).SelectMany(f => f.Blocks[0].Timeline!.Entries), e => Says(e.Runs)
			== "12:00, Poznan: attacked the Polish positions in the Fall of Warszawa; broke through.");
		var last = diary.Blocks.Last(b => b.Fold is not null).Fold!;
		Assert.Equal("December 1939", last.Label);
		Assert.True(last.Open);
		Assert.False(october.Open);
		Assert.Equal("00:00, Warszawa: destroyed with no way to retreat in the Warszawa pocket.", Says(last.Blocks[0].Timeline!.Entries[^1].Runs));
	}

	[Fact]
	public void A_fleets_log_numbers_its_patrols()
	{
		CWikiSection log = Poland().Page(EWikiKind.Unit, "40").Sections.Single(s => s.Heading == "Log");
		Assert.Equal("Patrols", log.Blocks[0].Subheading);
		Assert.Equal("It has put to sea once.", Says(log.Blocks[1].Paragraph!));
		var row = log.Blocks[2].Table!.Rows.Single().Cells.Select(Says).ToList();
		Assert.Equal(new[] { "1", "6 Sep 1939", "Kiel", "10 Sep 1939", "Kiel", "5", "–" }, row);
	}

	[Fact]
	public void Months_track_men_losses_and_brigades_joined()
	{
		CWikiSection month = Poland().Page(EWikiKind.Unit, "20").Statistics.Single(s => s.Heading == "Strength, losses and brigades by month");
		var rows = month.Blocks[0].Table!.Rows.Select(r => r.Cells.Select(Says).ToList()).ToList();
		Assert.Equal(new[] { "October 1939", "300", "–", "Artillery", "–" }, rows.Single(r => r[0] == "October 1939"));
	}

	[Fact]
	public void A_battle_sets_out_the_opposing_forces_under_their_headquarters()
	{
		CWikiPage page = Poland().Page(EWikiKind.Battle, "1");
		CWikiSection forces = page.Sections.Single(s => s.Heading == "Opposing forces");
		CWikiTable table = forces.Blocks[0].Table!;
		Assert.Equal(new[] { "German", "Polish" }, table.Columns.Select(c => c.Header));
		var cells = table.Rows.Single().Cells;
		Assert.Equal("4. Armee\n\u00a0\u00a0\u00a0\u00a0• II. Armeekorps\n\u00a0\u00a0\u00a0\u00a0\u00a0\u00a0\u00a0\u00a0• 3. Panzer-Division", Says(cells[0]));
		Assert.Equal("1 Dywizja", Says(cells[1]));
	}

	[Fact]
	public void A_unit_is_listed_in_its_owners_camp_whatever_side_a_late_row_gives_it()
	{
		// A record written before 2026-12-05 gave a unit whose fire was settled after it had left a battle a second row, with
		// what it dealt then, on the defending side: the German division's at Poznan.
		Game g = Poland();
		g.Land(3, 3, g.Day(70), g.Day(71), 2, (20, "GER", 1, 5, 200), (30, "POL", 2, 4, 100), (20, "GER", 2, 1, 0));
		CWikiPage page = g.Page(EWikiKind.Battle, "3");
		var cells = page.Sections.Single(s => s.Heading == "Opposing forces").Blocks[0].Table!.Rows.Single().Cells;
		Assert.EndsWith("3. Panzer-Division", Says(cells[0]));
		Assert.Equal("1 Dywizja", Says(cells[1]));
		var order = page.Statistics.Single(s => s.Heading == "Order of battle").Blocks;
		Assert.Equal(new[] { "German", "Polish" }, order.Select(b => b.Subheading));
		Assert.Equal(new[] { "3. Panzer-Division" }, order[0].Table!.Rows.Select(r => Says(r.Cells[0])));
		Assert.Equal(new[] { "1 Dywizja" }, order[1].Table!.Rows.Select(r => Says(r.Cells[0])));
		// Both its rows read as the attackers'.
		var record = new CWikiRecord(g.State, new CWikiWords(Localise));
		CPlaythroughTable units = record.T("battle_unit");
		var rows = units.Where(CWikiRecord.C(units, "battle"), 3).Where(row => units[row, CWikiRecord.C(units, "unit")] == 20).ToList();
		Assert.Equal(2, rows.Count);
		Assert.All(rows, row => Assert.Equal((1, 1), (record.UnitSide(units, row), record.UnitCamp(units, row))));
	}

	[Fact]
	public void A_units_side_is_its_owners_for_a_row_apart_from_its_engagements_others_and_for_one_added_later()
	{
		// The sides are worked out for the whole table at once, an engagement's rows taken together where they follow one
		// another: a late row of engagement 3 written after engagement 4's, and one written after the sides were kept.
		Game g = Poland();
		g.Land(3, 3, g.Day(70), g.Day(71), 2, (20, "GER", 1, 5, 200), (30, "POL", 2, 4, 100));
		g.Land(4, 3, g.Day(72), g.Day(73), 1, (30, "POL", 1, 4, 100), (20, "GER", 2, 5, 200));
		g.Row("battle_unit", g.Day(73), 3, 20, g.Of("GER"), 2, 0, 0, 0, 0, 0, 0);
		var record = new CWikiRecord(g.State, new CWikiWords(Localise));
		CPlaythroughTable units = record.T("battle_unit");
		int battle = CWikiRecord.C(units, "battle"), unit = CWikiRecord.C(units, "unit");
		List<int> Rows(int engagement) => units.Where(battle, engagement).Where(row => units[row, unit] == 20).ToList();
		Assert.All(Rows(3), row => Assert.Equal(1, record.UnitSide(units, row)));
		Assert.All(Rows(4), row => Assert.Equal(2, record.UnitSide(units, row)));
		g.Row("battle_unit", g.Day(74), 3, 20, g.Of("GER"), 2, 0, 0, 0, 0, 0, 0);
		Assert.Equal(3, Rows(3).Count);
		Assert.All(Rows(3), row => Assert.Equal((1, 1), (record.UnitSide(units, row), record.UnitCamp(units, row))));
	}

	[Fact]
	public void A_province_has_its_owners_the_units_seen_there_and_its_worst_day()
	{
		CWikiPage page = Poland().Page(EWikiKind.Province, "2");
		Assert.Equal("Five times", Says(page.Infobox.Single(i => i.Label == "Changed hands").Value!));
		Assert.Equal("Poland", Says(page.Infobox.Single(i => i.Label == "Country").Value!));
		// Its owners and the units seen there are subsections of its history, under the record's years.
		CWikiSection history = page.Sections.Single(s => s.Heading == "History (1939)");
		Assert.DoesNotContain(page.Sections, s => s.Heading is "Rulers" or "Owners" or "Units" || s.Heading.StartsWith("Changes of hands", StringComparison.Ordinal));
		Assert.Equal(new[] { "Owners", "Units" }, history.Blocks.Select(b => b.Subheading).OfType<string>());
		List<CWikiBlock> Under(string heading) => history.Blocks.SkipWhile(b => b.Subheading != heading).Skip(1).TakeWhile(b => b.Subheading is null).ToList();
		// The capital's changes of hands told under its owners, over their table, its rule beside it.
		var owners = Under("Owners");
		Assert.StartsWith("Warszawa, the capital of Poland, has changed hands five times", Says(owners.First(b => b.Paragraph is not null && b.Hint is not null).Paragraph!));
		Assert.True(owners.FindIndex(b => b.Hint is not null && b.Paragraph is not null) < owners.FindIndex(b => b.Table is not null));
		var rulers = owners.Single(b => b.Table is not null).Table!.Rows.Select(r => r.Cells.Select(Says).ToList()).ToList();
		Assert.Equal(new[] { "Poland", "At the start", "11 Oct 1939", "40", "–", "–" }, rulers[0]);
		// Taken in the battle that ended in the hour it changed hands; the changes after, in none.
		Assert.Equal(new[] { "Germany", "11 Oct 1939", "14 Oct 1939", "2", "Poland", "Fall of Warszawa" }, rulers[1]);
		Assert.Equal("–", rulers[2][5]);
		Assert.Equal(new[] { "Germany", "23 Oct 1939", "present" }, rulers[5].Take(3));
		var units = Under("Units");
		Assert.Equal("The record saw three units at Warszawa. Its worst day was 10 December 1939, when two divisions were lost there. ", Says(units[0].Paragraph!));
		Assert.Equal(new[] { "1 Dywizja", "3. Panzer-Division", "Wachtruppe" }, units[1].Table!.Rows.Select(r => Says(r.Cells[0])));
		// The edit war, in its trivia alone.
		var trivia = page.Trivia.Single(s => s.Heading == "Notes");
		Assert.Equal("Between 11 October 1939 and 23 October 1939 Warszawa changed hands five times - by Wikipedia's lights, an edit war.",
			Says(trivia.Blocks[0].List!.Items.Single()));
		Assert.DoesNotContain("edit war", Says(page.Lead));
	}

	[Fact]
	public void A_place_held_in_a_pocket_a_month_or_more_is_a_siege_told_on_its_pockets_page()
	{
		Game g = Poland();
		// No page of its own: its pocket's lead tells it, last.
		CWikiPage pocket = g.Page(EWikiKind.Pocket, "1");
		Assert.EndsWith(" The siege of Warszawa, worth ten victory points, lasted 45 days, as long as the pocket.", Says(pocket.Lead));
		Assert.DoesNotContain(pocket.Hatnotes, h => Says(h).Contains("siege", StringComparison.Ordinal));
		// The province and the list of the longest point to the pocket.
		var pocketAddress = new CWikiAddress(EWikiKind.Pocket, "1");
		Assert.Contains(g.Page(EWikiKind.Province, "2").Hatnotes, h => Says(h) == "For the siege of 1939, see the Warszawa pocket."
			&& h.Any(run => run.Link == pocketAddress));
		var longest = g.Page(EWikiKind.List, "longest-sieges").Sections[0].Blocks[0].Table!.Rows.Single().Cells[1];
		Assert.Equal("Siege of Warszawa", Says(longest));
		Assert.Equal(pocketAddress, longest.Single().Link);
	}

	[Fact]
	public void The_address_a_sieges_page_had_leads_to_its_pocket_its_talk_too()
	{
		Game g = Poland();
		var pocketAddress = new CWikiAddress(EWikiKind.Pocket, "1");
		// Read as a redirect - a link or a tab a save kept from when a siege had a page - and never written.
		CWikiAddress old = CWikiAddress.Parse("wiki://Siege/1/")!.Value;
		Assert.Equal((pocketAddress, "siege/1"), old.Redirected());
		Assert.Equal(old, CWikiAddress.Parse(old.ToString()));
		Assert.Equal(old with { AsOfDay = new CDate(1939, 11, 1).DayNumber }, CWikiAddress.Parse("wiki://siege/1@1939-11-01"));
		Assert.Null(CWikiAddress.Parse("wiki://siege/"));
		CWikiPage page = new CWiki(Localise).Page(g.State, old)!;
		Assert.Equal(pocketAddress, page.Address);
		Assert.Equal("(Redirected from Siege of Warszawa)", Says(page.Hatnotes[0]));
		// A pocket that was no siege: its page, with no hatnote of a name it never had.
		Assert.DoesNotContain(new CWiki(Localise).Page(g.State, CWikiAddress.Parse("wiki://siege/99")!.Value)?.Hatnotes ?? new(),
			h => Says(h).StartsWith("(Redirected", StringComparison.Ordinal));
		// Its talk is the pocket's, where the notes kept under it are put as a save is read.
		Assert.Equal(pocketAddress, CWikiNotes.Subject(CWikiAddress.Parse("wiki://talk/siege/1")!.Value));
	}

	[Fact]
	public void The_lists_rank_places_fought_over_and_capitals_never_taken()
	{
		Game g = Poland();
		var fought = g.Page(EWikiKind.List, "most-fought-over").Sections[0].Blocks[0].Table!.Rows.Single().Cells.Select(Says).ToList();
		Assert.Equal(new[] { "1", "Warszawa", "Poland", "2", "5" }, fought);
		var capitals = g.Page(EWikiKind.List, "capitals-never-fell").Sections[0].Blocks[0].Table!.Rows.Select(r => Says(r.Cells[1])).ToList();
		Assert.Equal(new[] { "Berlin" }, capitals);
		var index = g.Page(EWikiKind.Lists, "").Sections[0].Blocks[0].List!.Items.Select(Says).ToList();
		Assert.Contains("List of the most fought-over places — led by Warszawa (2)", index);
	}
}
