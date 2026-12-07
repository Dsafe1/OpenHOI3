using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A war the record found over (<c>docs/mechanics/wiki.md</c>, section 4; <c>playthrough.md</c>, section 2): one over before
/// the record began reads as ended, with no day it ended, on its page, its countries' and the main page, and is no news of
/// the record's first day; one found over at a load gives its start and no end; and a paper's country whose one enemy owns
/// no land is at war with no one, as its lead says.
/// </summary>
public class WikiWarsFoundOverTests
{
	private static readonly CCountryTag Spa = new("SPA"), Ger = new("GER"), Pol = new("POL"), Swe = new("SWE");

	private static string Localise(string key) => key switch
	{
		"SPA" => "Spanish State",
		"GER" => "Germany",
		"POL" => "Poland",
		"SWE" => "Sweden",
		"SPA_ADJ" => "Spanish",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"SWE_ADJ" => "Swedish",
		_ => key,
	};

	/// <summary>An hour of 1939, a day from 1 September.</summary>
	private static long Day(int day) => ((long)new CDate(1939, 9, 1).DayNumber + day) * CGameState.HoursPerDay;

	/// <summary>
	/// 1 September 1939, the record beginning on a game whose War of Spanish Aggression has the Spanish State alone on it -
	/// the Republic gone before - and whose Fall Weiss has Germany against a Poland that owns nothing, Warsaw Germany's; a
	/// third war, Germany's against Sweden, begun as the record began and found over at a load on 6 September. Read on 10
	/// September.
	/// </summary>
	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Madrid", isSea: false) { Owner = Spa, Controller = Spa },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(3, "Warszawa", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(4, "Stockholm", isSea: false) { Owner = Swe, Controller = Swe },
			},
			new[]
			{
				new CCountry { Tag = Spa, Name = "Spanish State", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 0 },
				new CCountry { Tag = Swe, Name = "Sweden", DefinitionFile = "", Capital = 4 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var spain = new CWar("War of Spanish Aggression");
		spain.Defenders.Add(Spa);
		var weiss = new CWar("Fall Weiss");
		weiss.Attackers.Add(Ger);
		weiss.Defenders.Add(Pol);
		var sweden = new CWar("War of German Aggression");
		sweden.Attackers.Add(Ger);
		sweden.Defenders.Add(Swe);
		state.Wars.AddRange(new[] { spain, weiss, sweden });
		state.Playthrough.Start(state);
		CPlaythrough record = state.Playthrough;
		record.TableNamed("war_started")!.Add(Day(0), 3, record.Texts.Of("GER"), record.Texts.Of("SWE"));
		record.TableNamed("war_ended")!.Add(Day(5), 3, (int)ESettlement.BeforeRecord, 0, 0);
		state.SetClock(Day(9));
		return state;
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>Everything a page says, a line a paragraph, a row or an entry.</summary>
	private static string Text(CWikiPage page)
	{
		var lines = new List<string> { Says(page.Lead) };
		lines.AddRange(page.Infobox.Select(row => $"{row.Label}: {Says(row.Value ?? new())} {Says(row.Left ?? new())} {Says(row.Right ?? new())}"));
		foreach (CWikiBlock block in page.Sections.Concat(page.Statistics).SelectMany(s => s.Blocks))
		{
			lines.Add(Says(block.Paragraph ?? new()));
			lines.AddRange(block.Table?.Rows.Select(row => string.Join(" | ", row.Cells.Select(Says))) ?? Enumerable.Empty<string>());
			lines.AddRange(block.Timeline?.Entries.Select(entry => entry.When + " " + Says(entry.Runs)) ?? Enumerable.Empty<string>());
			lines.AddRange(block.List?.Items.Select(Says) ?? Enumerable.Empty<string>());
		}
		return string.Join("\n", lines);
	}

	private static CWikiPage Page(CGameState state, string address) => new CWiki(Localise).Page(state, CWikiAddress.Parse(address)!.Value)!;

	[Fact]
	public void The_record_writes_the_war_over_before_it_at_its_first_hour()
	{
		CGameState state = Game();
		CPlaythroughTable ended = state.Playthrough.TableNamed("war_ended")!;
		Assert.Equal((Day(0), 1, (int)ESettlement.BeforeRecord), (ended.Hours[0], ended[0, ended.ColumnOf("war")], ended[0, ended.ColumnOf("how")]));
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.True(r.WarOverBeforeRecord(1));
		Assert.False(r.WarOverBeforeRecord(3));
		Assert.Equal(Day(5), r.WarEndUnseen(3));
		Assert.Equal(-1, r.WarEndUnseen(2));
	}

	[Fact]
	public void A_war_over_before_the_record_reads_as_ended_with_no_date_on_its_page()
	{
		CWikiPage page = Page(Game(), "wiki://war/1");
		Assert.Equal("Ended before the record began", Says(page.Infobox.Single(row => row.Label == "Date").Value!));
		Assert.Equal("The War of Spanish Aggression, in which Spanish State fought, had ended before this playthrough's record began on 1 September 1939.",
			Says(page.Lead));
		// No result, leaders or course: the record holds nothing of it.
		Assert.DoesNotContain(page.Infobox, row => row.Label is "Result" or "Commanders and leaders");
		Assert.Empty(page.Sections);
		Assert.DoesNotContain("present", Text(page));
	}

	[Fact]
	public void Its_country_is_at_war_no_longer_and_its_wars_table_gives_no_date()
	{
		CWikiPage spain = Page(Game(), "wiki://country/SPA");
		CWikiTable wars = spain.Sections.Single(s => s.Heading == "Wars").Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "War of Spanish Aggression | Defender | Before the record began | War ended" },
			wars.Rows.Select(row => string.Join(" | ", row.Cells.Select(Says))));
		Assert.DoesNotContain("It is at war with", Says(spain.Lead));
		Assert.Contains("Spanish State fought in one war", Text(spain));
	}

	[Fact]
	public void The_main_page_lists_it_ended_before_the_record_and_no_day_tells_it_as_news()
	{
		CGameState state = Game();
		string main = Text(Page(state, "wiki://main"));
		Assert.Contains("War of Spanish Aggression | before the record began", main);
		Assert.Contains("War of German Aggression | 1939 – not recorded", main);
		foreach (string page in new[] { "wiki://day/1939-09-01", "wiki://day/1939-09-06", "wiki://year/1939", "wiki://paper/SWE/1939-09-03",
			"wiki://paper/SWE/1939-09-10" })
		{
			string text = Text(Page(state, page));
			Assert.DoesNotContain("War of Spanish Aggression", text);
			Assert.DoesNotContain("War of German Aggression ended", text);
		}
	}

	[Fact]
	public void A_war_found_over_at_a_load_gives_its_start_and_no_end()
	{
		CGameState state = Game();
		CWikiPage page = Page(state, "wiki://war/3");
		Assert.Equal("1 September 1939 – date not recorded", Says(page.Infobox.Single(row => row.Label == "Date").Value!));
		Assert.Contains("It ended on a date the record does not hold", Says(page.Lead));
		Assert.DoesNotContain("6 September", Text(page));
		CWikiTable wars = Page(state, "wiki://country/SWE").Sections.Single(s => s.Heading == "Wars").Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal("1 Sep 1939 – not recorded | War ended", string.Join(" | ", wars.Rows.Single().Cells.Skip(2).Select(Says)));
	}

	[Fact]
	public void A_paper_whose_one_enemy_owns_no_land_is_at_war_with_no_one()
	{
		CGameState state = Game();
		Assert.DoesNotContain("It is at war with", Says(Page(state, "wiki://country/GER").Lead));
		// The week to 10 September: the war with Sweden found over on the 6th, Poland, owning nothing, no enemy.
		Assert.Contains("at war with no one", Text(Page(state, "wiki://paper/GER/1939-09-10")));
	}
}
