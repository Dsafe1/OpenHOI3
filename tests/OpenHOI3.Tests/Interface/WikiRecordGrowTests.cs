using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The record's indexes grown with the rows added since rather than made again (<see cref="CWikiRecord.GrowFrom"/>;
/// <c>docs/mechanics/wiki.md</c>, section 5, <i>The indexes grown with the record</i>): what a Wiki that grew them says,
/// and what they hold, set beside a Wiki that read the record whole, after each of a run of rows added.
/// </summary>
public class WikiRecordGrowTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Svk = new("SVK");

	private static long At(int month, int day, int hour = 0) => (long)new CDate(1939, month, day).DayNumber * CGameState.HoursPerDay + hour;

	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1939, 8, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Kutno", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(3, "Radom", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(4, "Lodz", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
				new CCountry { Tag = Svk, Name = "Slovakia", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss", new CDate(1939, 9, 1));
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.Start(state);
		Row(state, "war_started", At(9, 1), 1, Of(state, "GER"), Of(state, "POL"));
		Row(state, "war_side", At(9, 1), 1, Of(state, "GER"), 1, 1);
		Row(state, "war_side", At(9, 1), 1, Of(state, "POL"), 0, 1);
		Made(state, At(9, 1), 11, "GER", 1, "1. Panzer-Division");
		Made(state, At(9, 1), 12, "GER", 1, "2. Infanterie-Division");
		Made(state, At(9, 1), 21, "POL", 2, "Armia Poznan");
		state.SetClock(At(9, 5));
		return state;
	}

	private static int Of(CGameState state, string text) => state.Playthrough.Texts.Of(text);

	private static void Row(CGameState state, string table, long hour, params int[] figures) => state.Playthrough.TableNamed(table)!.Add(hour, figures);

	private static void Made(CGameState state, long hour, int unit, string owner, int province, string name)
	{
		Row(state, "unit_created", hour, unit, Of(state, owner), (int)EUnitKind.Division, province, Of(state, "infantry"), Of(state, name), 0);
		Row(state, "brigade_created", hour, unit * 10, unit, Of(state, owner), Of(state, "infantry_brigade"), Of(state, "Brigade " + unit));
	}

	private static void Began(CGameState state, long hour, int number, int province) =>
		Row(state, "battle_started", hour, number, (int)ECombatKind.Land, province, 30_000, 20_000, 0, 0, 0, 0, 0, 0, 0, 0);

	private static void Fought(CGameState state, long hour, int number, int province, int winner, params (string Tag, int Side, int Unit, int Leader, int Lost)[] sides)
	{
		foreach ((string tag, int side, _, _, _) in sides.DistinctBy(s => (s.Tag, s.Side)))
		{
			Row(state, "battle_country", hour, number, Of(state, tag), side);
		}
		foreach ((string tag, int side, int unit, int leader, int lost) in sides)
		{
			Row(state, "battle_unit", hour, number, unit, Of(state, tag), side, leader, lost * 2, lost, 0, 0, lost);
		}
		int attacker = sides.FirstOrDefault(s => s.Side == 1).Leader, defender = sides.FirstOrDefault(s => s.Side == 2).Leader;
		Row(state, "battle_ended", hour, number, (int)ECombatKind.Land, province, attacker, defender, winner, 0, 0, 1, 0, 0, 0);
	}

	/// <summary>The rows added a step at a time: each step what an hour or a day of play adds.</summary>
	private static readonly Action<CGameState>[] Steps =
	{
		// An engagement at Kutno begun and still being fought.
		s =>
		{
			Began(s, At(9, 5), 101, 2);
			Row(s, "unit_moved", At(9, 5), 11, 2);
			s.SetClock(At(9, 5, 6));
		},
		// It ends, Germany winning; a second begins at Radom.
		s =>
		{
			Fought(s, At(9, 6), 101, 2, 1, ("GER", 1, 11, 501, 1_500), ("POL", 2, 21, 601, 4_000));
			Began(s, At(9, 6), 102, 3);
			s.SetClock(At(9, 6, 2));
		},
		// Kutno again within the week, the attackers now the Poles: the same battle; Radom still fought; Slovakia joins.
		s =>
		{
			Began(s, At(9, 8), 103, 2);
			Fought(s, At(9, 9), 103, 2, 2, ("POL", 1, 21, 601, 900), ("GER", 2, 11, 501, 600), ("SVK", 2, 12, 0, 100));
			Row(s, "unit_moved", At(9, 9), 12, 3);
			Row(s, "unit_renamed", At(9, 9), 12, Of(s, "2. Infanterie-Division 'Radom'"));
			s.SetClock(At(9, 9, 3));
		},
		// Radom ends; Kutno changes hands; a later battle at Kutno is one of its own.
		s =>
		{
			Fought(s, At(9, 10), 102, 3, 1, ("GER", 1, 12, 502, 2_000), ("POL", 2, 21, 601, 3_000));
			Row(s, "province_controller", At(9, 11), 2, Of(s, "POL"), Of(s, "GER"));
			Began(s, At(9, 12), 104, 2);
			Made(s, At(9, 12), 13, "GER", 1, "3. Infanterie-Division");
			s.SetClock(At(9, 12, 5));
		},
		// Two weeks on: the battles all over; a new place, Lodz, fought twice.
		s =>
		{
			Fought(s, At(9, 13), 104, 2, 1, ("GER", 1, 13, 503, 700), ("POL", 2, 21, 601, 1_200));
			Began(s, At(9, 20), 105, 4);
			Fought(s, At(9, 21), 105, 4, 1, ("GER", 1, 11, 501, 500), ("GER", 1, 13, 503, 400), ("POL", 2, 21, 0, 2_500));
			Row(s, "unit_moved", At(9, 21), 11, 4);
			Row(s, "unit_moved", At(9, 21), 13, 4);
			s.SetClock(At(9, 28));
		},
		// A month on, a second battle at Lodz, begun and still being fought.
		s =>
		{
			Began(s, At(10, 25), 106, 4);
			s.SetClock(At(10, 26));
		},
		// A month with nothing of battle: a division marches, Lodz is still fought.
		s =>
		{
			Row(s, "unit_moved", At(11, 2), 12, 4);
			s.SetClock(At(11, 30));
		},
	};

	private static readonly string[] Pages =
	{
		"wiki://main", "wiki://battle/101", "wiki://battle/102", "wiki://battle/104", "wiki://battle/105", "wiki://battle/106", "wiki://war/1",
		"wiki://country/GER", "wiki://country/POL", "wiki://unit/11", "wiki://unit/12", "wiki://leader/501", "wiki://records", "wiki://battles/war-1",
	};

	[Fact]
	public void Indexes_grown_a_step_at_a_time_hold_and_say_what_the_record_read_whole_does()
	{
		CGameState state = Game();
		var grown = new CWiki(key => key) { Rotation = null };
		Warm(grown, state);
		foreach (string page in Pages)
		{
			_ = grown.Page(state, CWikiAddress.Parse(page)!.Value, "GER");
		}
		int step = 0;
		foreach (Action<CGameState> add in Steps)
		{
			step++;
			add(state);
			var whole = new CWiki(key => key) { Rotation = null, GrowsIndexes = false };
			foreach (string page in Pages)
			{
				CWikiAddress address = CWikiAddress.Parse(page)!.Value;
				CWikiPage? a = grown.Page(state, address, "GER"), b = whole.Page(state, address, "GER");
				Assert.Equal(b is null, a is null);
				if (a is not null)
				{
					Assert.True(Said(b!) == Said(a), $"step {step}: {page} differs");
				}
			}
			Warm(grown, state);
			Warm(whole, state);
			Assert.Equal(Held(Record(whole)), Held(Record(grown)));
		}
		Assert.Contains("battles", Record(grown).GrownIndexes);
		Assert.Contains("record book", Record(grown).GrownIndexes);
	}

	[Fact]
	public void The_battles_grow_where_an_hour_adds_rows_and_are_read_whole_where_a_row_changes_what_had_ended()
	{
		CGameState state = Game();
		var wiki = new CWiki(key => key) { Rotation = null };
		Steps[0](state);
		Steps[1](state);
		Warm(wiki, state);
		Steps[2](state);
		Warm(wiki, state);
		Assert.Contains("battles", Record(wiki).GrownIndexes);

		// A country told of an engagement that had ended: its camps may change, so the battles are read whole.
		Row(state, "battle_country", At(9, 10), 101, Of(state, "SVK"), 1);
		Warm(wiki, state);
		Assert.Contains("battles", Record(wiki).RemadeIndexes);
		var whole = new CWiki(key => key) { Rotation = null, GrowsIndexes = false };
		Warm(whole, state);
		Assert.Equal(Held(Record(whole)), Held(Record(wiki)));
	}

	[Fact]
	public void A_book_grown_looks_again_at_a_battle_not_settled_that_no_part_made_so_far_had_a_bout_of()
	{
		CGameState state = Game();
		var wiki = new CWiki(key => key) { Rotation = null };
		// Two battles ended a day ago, neither settled yet: Kutno's with a commander on each side, Radom's with none.
		Began(state, At(9, 5), 101, 2);
		Fought(state, At(9, 6), 101, 2, 1, ("GER", 1, 11, 501, 1_500), ("POL", 2, 21, 601, 4_000));
		Began(state, At(9, 5), 107, 3);
		Fought(state, At(9, 6), 107, 3, 1, ("GER", 1, 12, 0, 300), ("POL", 2, 21, 0, 500));
		state.SetClock(At(9, 6, 2));
		// The commanders alone counted, as the main page's stories count them: Radom's battle has no bout in the book.
		CWikiRecordBook book = Read(wiki, state).Book;
		Assert.Single(book.LeaderBouts(501));
		Assert.Equal(2, Read(wiki, state).AllBattles().Count());

		// An hour on, a row of no battle: the record is read again and the book grown, twice over.
		foreach (int hour in new[] { 3, 4 })
		{
			Row(state, "unit_moved", At(9, 6, hour), 12, 3);
			state.SetClock(At(9, 6, hour));
			CWikiRecord grown = Read(wiki, state);
			Assert.Contains("record book", grown.GrownIndexes);
			var again = (HashSet<int>)typeof(CWikiRecordBook).GetProperty("Again", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
				.GetValue(grown.Book)!;
			// Both are looked at again - whether each is over, and who won it, may change yet - the one no part had a bout
			// of too: the stories find a division's unbeaten run again by this set.
			Assert.Contains(101, again);
			Assert.Contains(107, again);
		}
	}

	[Fact]
	public void The_titles_are_named_whole_again_where_a_country_first_declares_a_capital_in_play()
	{
		CGameState state = Game();
		var wiki = new CWiki(key => key) { Rotation = null };
		foreach (Action<CGameState> add in Steps.Take(5))
		{
			add(state);
		}
		Warm(wiki, state);
		string before = string.Join("|", Record(wiki).AllBattles().Select(Record(wiki).BattleName));
		// Poland's capital of the files lost, it declares Kutno - the first it declares in play, which no row of any table tells.
		state.Country(Pol)!.OriginalCapital = 2;
		Steps[5](state);
		Warm(wiki, state);
		var whole = new CWiki(key => key) { Rotation = null, GrowsIndexes = false };
		Warm(whole, state);
		string wholeNames = string.Join("|", Record(whole).AllBattles().Select(Record(whole).BattleName));
		// The battles for Kutno are battles for a capital now, and named so: the change is one the titles show at all.
		Assert.NotEqual(before, string.Join("|", wholeNames.Split('|').Take(before.Split('|').Length)));
		Assert.Equal(wholeNames, string.Join("|", Record(wiki).AllBattles().Select(Record(wiki).BattleName)));
		Assert.Equal(Held(Record(whole)), Held(Record(wiki)));
	}

	/// <summary>The record as a page would read it now - read again, and its indexes grown, where it has grown - with no page made.</summary>
	private static CWikiRecord Read(CWiki wiki, CGameState state) =>
		(CWikiRecord)typeof(CWiki).GetMethod("Record", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
			.Invoke(wiki, new object[] { state, true })!;

	private static void Warm(CWiki wiki, CGameState state)
	{
		for (int i = 0; i < 100 && wiki.WarmWanted(state); i++)
		{
			wiki.Warm(state);
		}
	}

	private static CWikiRecord Record(CWiki wiki) =>
		(CWikiRecord)typeof(CWiki).GetField("_record", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(wiki)!;

	/// <summary>What a record's indexes hold, as the pages ask them: the battles in order, each with its engagements, camps, title and end; the book.</summary>
	private static string Held(CWikiRecord r)
	{
		var text = new StringBuilder();
		foreach (int battle in r.AllBattles())
		{
			text.Append(battle).Append(' ').Append(r.BattleName(battle)).Append(" [").Append(string.Join(";", r.BattleFormerNames(battle))).Append("] ")
				.Append(r.BattleOverAt(battle)).Append(' ').Append(r.Victor(battle)).Append(' ').Append(string.Join(",", r.CampCountries(battle, 1)))
				.Append('/').Append(string.Join(",", r.CampCountries(battle, 2))).Append(' ').Append(r.LandStrengthLost(battle)).Append(':');
			foreach (int n in r.EngagementsOf(battle))
			{
				text.Append(' ').Append(r.Eng(n)).Append(r.Camp(n, 1)).Append(r.Camp(n, 2));
			}
			text.Append('\n');
		}
		CPlaythroughTable units = r.T("battle_unit");
		for (int row = 0; row < units.Count; row++)
		{
			text.Append(r.UnitSide(units, row)).Append(r.UnitCamp(units, row));
		}
		text.Append('\n');
		CWikiRecordBook book = r.Book;
		string Bout(CWikiBout b) => $"{b.Battle}/{b.Camp}/{b.Start}/{b.End}/{b.Over}/{b.Result}/{b.DealtRaw}/{b.LostRaw}/{b.EnemyRaw}";
		foreach (int leader in book.Leaders())
		{
			text.Append('L').Append(leader).Append(": ").Append(string.Join(' ', book.LeaderBouts(leader).Select(Bout))).Append('\n');
		}
		foreach (int unit in book.Units())
		{
			text.Append('U').Append(unit).Append(": ").Append(string.Join(' ', book.UnitBouts(unit).Select(Bout))).Append('\n');
		}
		foreach (string tag in book.Countries())
		{
			text.Append('C').Append(tag).Append(": ").Append(string.Join(' ', book.CountryBouts(tag).Select(Bout))).Append('\n');
		}
		text.Append(string.Join(",", r.DivisionKm().Select(p => p.Key + "=" + p.Value.ToString("R")))).Append('\n');
		foreach (int unit in new[] { 11, 12, 13, 21 })
		{
			text.Append(r.UnitName(unit)).Append(r.UnitKind(unit)).Append(r.IsDivision(unit)).Append(r.HeldAny(unit)).Append(r.MenLostIn(101, "GER")).Append('\n');
		}
		return text.ToString();
	}

	/// <summary>A page's words, its title and every run of its sections and infobox, links with them.</summary>
	private static string Said(CWikiPage page) => page.Title + "\n" + string.Join("\n", page.Hatnotes.Select(note => string.Concat(note.Select(Run))))
		+ "\n" + string.Join("\n", page.Infobox.Select(row =>
			string.Concat((row.Value ?? new()).Concat(row.Left ?? new()).Concat(row.Right ?? new()).Select(Run))))
		+ "\n" + string.Join("\n", page.Sections.SelectMany(s => s.Blocks).Where(b => b.Paragraph is not null).Select(b => string.Concat(b.Paragraph!.Select(Run))))
		+ "\n" + string.Join("\n", page.Sections.SelectMany(s => s.Blocks).Where(b => b.Table is not null)
			.SelectMany(b => b.Table!.Rows.Select(r => string.Join("|", r.Cells.Select(c => string.Concat(c.Select(Run)))))))
		+ "\n" + string.Concat(page.Categories.Select(Run));

	private static string Run(CWikiRun run) => run.Text + (run.Link is { } link ? "|" + link : "");
}
