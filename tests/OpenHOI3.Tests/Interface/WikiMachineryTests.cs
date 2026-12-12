using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The Wiki's machinery (<c>docs/mechanics/wiki.md</c>, sections 3 and 4): the new addresses, a name several pages have
/// leading to a disambiguation page, a former name leading to its page through a redirect, a battle's namesakes in a
/// hatnote, the categories every page ends with and their pages, the list articles, and a year's page.
/// </summary>
public class WikiMachineryTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>
	/// Fall Weiss declared as the record runs; two battles at Mlawa three weeks apart, each a German attack carried - the
	/// first and second of their name; two provinces named Berlin, one German and one Polish; and the German division
	/// renamed after its battles.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Mlawa()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger }, new CProvince(3, "Berlin", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id, string name)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1, "1. Infanterie-Division"), polish = Division(Pol, 2, "8 Dywizja Piechoty");
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		foreach ((long at, int germanLost, int polishLost) in new[] { (1L, 4_000, 9_000), (21L * 24, 2_000, 3_000) })
		{
			state.SetClock(start + at);
			var battle = new CCombat(1, ECombatKind.Land);
			battle.Attacker.Add(german);
			battle.Defender.Add(polish);
			state.Combats.Add(battle);
			CStrengthTrace.Lost(state, german.SubUnits[0], germanLost, ELossCause.Combat, battle);
			CStrengthTrace.Lost(state, polish.SubUnits[0], polishLost, ELossCause.Combat, battle);
			state.SetClock(start + at + 12);
			battle.IsConcluded = true;
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}
		state.Playthrough.TableNamed("unit_renamed")!.Add(state.TotalHours, 1, state.Playthrough.Texts.Of("Panzer-Lehr-Division"));
		// Past the last battle's lull, in which another engagement there would still be the same battle: it is over.
		state.SetClock(state.TotalHours + CWikiRecord.SameBattleHours);
		return (state, new CWiki(Localise));
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void The_new_addresses_are_read_and_written_back()
	{
		Assert.Equal(new CWikiAddress(EWikiKind.Lists, ""), CWikiAddress.Parse("wiki://lists"));
		Assert.Equal("wiki://year/1940", CWikiAddress.OfYear(1940).ToString());
		Assert.Equal(new CWikiAddress(EWikiKind.Category, "battles-1940"), CWikiAddress.Parse("wiki://category/battles-1940"));
		Assert.Equal(new CWikiAddress(EWikiKind.Disambiguation, "Battle of Berlin"), CWikiAddress.Parse("wiki://disambiguation/Battle%20of%20Berlin"));

		CWikiAddress redirect = CWikiAddress.RedirectTo(new CWikiAddress(EWikiKind.Battle, "2206"), "Battle of Pinerolo");
		Assert.Equal("wiki://redirect/battle-2206/Battle of Pinerolo", redirect.ToString());
		Assert.Equal(redirect, CWikiAddress.Parse(redirect.ToString()));
		Assert.Equal((new CWikiAddress(EWikiKind.Battle, "2206"), "Battle of Pinerolo"), redirect.Redirected());
		Assert.Equal((new CWikiAddress(EWikiKind.Minister, "GER-1"), "Old"), CWikiAddress.RedirectTo(new CWikiAddress(EWikiKind.Minister, "GER-1"), "Old").Redirected());
		Assert.Null(new CWikiAddress(EWikiKind.Redirect, "nonsense").Redirected());
	}

	[Fact]
	public void A_name_several_pages_have_leads_first_to_a_page_that_tells_them_apart()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		var found = wiki.Search(state, "berlin");
		Assert.Equal(new CWikiAddress(EWikiKind.Disambiguation, "Berlin"), found[0].Address);
		Assert.Equal("Berlin", found[0].Name);
		Assert.Equal("Disambiguation, two pages", found[0].Kind);

		CWikiPage page = wiki.Page(state, found[0].Address)!;
		Assert.Equal("Berlin may refer to:", Says(page.Lead));
		var items = page.Sections[0].Blocks.Select(b => b.List).OfType<CWikiList>().Single().Items.Select(Says).ToList();
		Assert.Equal(new[] { "Berlin, a province of Germany", "Berlin, a province of Poland" }, items);

		// The results page sends a reader to it, and does not list it among the results.
		CWikiPage results = wiki.Page(state, new CWikiAddress(EWikiKind.Search, "berlin"))!;
		Assert.Equal("“Berlin” may refer to two pages: see Berlin (disambiguation).", Says(results.Hatnotes.Single()));
		Assert.DoesNotContain(results.Sections, s => s.Heading.StartsWith("Disambiguation", StringComparison.Ordinal));
		Assert.Equal("Two pages match “berlin”.", Says(results.Lead));
		// One page of a name has none.
		Assert.DoesNotContain(wiki.Search(state, "mlawa"), f => f.Address.Kind == EWikiKind.Disambiguation);
	}

	[Fact]
	public void A_battle_names_its_namesakes_and_its_former_name_reaches_it()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		var battles = wiki.Search(state, "battle of mlawa");
		CWikiAddress first = battles.Single(f => f.Name == "First Battle of Mlawa").Address, second = battles.Single(f => f.Name == "Second Battle of Mlawa").Address;
		// The bare name the two share leads first to the page that tells them apart, both on it in the order they began.
		Assert.Equal(new CWikiAddress(EWikiKind.Disambiguation, "Battle of Mlawa"), battles[0].Address);
		CWikiPage both = wiki.Page(state, battles[0].Address)!;
		Assert.Equal(new CWikiAddress?[] { first, second }, both.Sections[0].Blocks.Select(b => b.List).OfType<CWikiList>().Single().Items.Select(item => item[0].Link));
		// The first was the Battle of Mlawa until the second was fought: that name leads to it, next.
		Assert.Equal(CWikiAddress.RedirectTo(first, "Battle of Mlawa"), battles[1].Address);
		Assert.Equal("Former name, First Battle of Mlawa", battles[1].Kind);

		CWikiPage page = wiki.Page(state, battles[1].Address)!;
		Assert.Equal("First Battle of Mlawa", page.Title);
		Assert.Equal("(Redirected from Battle of Mlawa)", Says(page.Hatnotes[0]));
		Assert.Equal("For other battles at Mlawa, see the Second Battle of Mlawa.", Says(page.Hatnotes[1]));
		Assert.Equal(second, page.Hatnotes[1].Single(r => r.Link is not null).Link);
		// Until the window draws them, the hatnotes are lines of the From: a battle's has no line before them, so no break leads.
		Assert.Equal("(Redirected from Battle of Mlawa)\nFor other battles at Mlawa, see the Second Battle of Mlawa.", Says(page.From));
		// A name it never had is no redirect's: the page, with no line.
		Assert.DoesNotContain(wiki.Page(state, CWikiAddress.RedirectTo(first, "Battle of Danzig"))!.Hatnotes, h => Says(h).StartsWith("(Redirected", StringComparison.Ordinal));

		// A unit's former name reaches it too.
		var unit = wiki.Search(state, "1. infanterie-division")[0];
		Assert.Equal(CWikiAddress.RedirectTo(new CWikiAddress(EWikiKind.Unit, "1"), "1. Infanterie-Division"), unit.Address);
		CWikiPage renamed = wiki.Page(state, unit.Address)!;
		Assert.Equal("Panzer-Lehr-Division", renamed.Title);
		Assert.Equal("(Redirected from 1. Infanterie-Division)", Says(renamed.Hatnotes[0]));
		Assert.Equal(new[] { "1. Infanterie-Division" }, new CWikiRecord(state, wiki.Words).FormerNames(1));
	}

	[Fact]
	public void Every_page_ends_with_its_categories_and_each_category_holds_its_pages()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		var battle = wiki.Search(state, "first battle of mlawa")[0].Address;
		CWikiPage page = wiki.Page(state, battle)!;
		Assert.Equal("Battles of the Fall Weiss · Battles in 1939 · German victories", Says(page.Categories));
		Assert.Equal(new CWikiAddress(EWikiKind.Category, "battles-1939"), page.Categories[2].Link);
		// The line is the window's to draw at the page's foot: no section of the page holds it.
		Assert.DoesNotContain(page.Sections.Concat(page.Statistics).SelectMany(s => s.Blocks), b => b.Paragraph is { } p && Says(p).Contains("German victories"));
		Assert.Equal("Divisions of Germany", Says(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "1"))!.Categories));
		Assert.Equal("Belligerents of the Fall Weiss", Says(wiki.Page(state, new CWikiAddress(EWikiKind.Country, "POL"))!.Categories));
		Assert.Equal("Wars begun in 1939 · Wars led by Germany · Wars led by Poland", Says(wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!.Categories));

		// Every category a page names holds it, and its page says what it holds.
		var record = new CWikiRecord(state, wiki.Words);
		var categories = new CWikiCategories(record);
		foreach (var address in new[] { battle, new CWikiAddress(EWikiKind.Unit, "1"), new CWikiAddress(EWikiKind.Country, "GER"), new CWikiAddress(EWikiKind.War, "1") })
		{
			foreach (string key in categories.KeysOf(address))
			{
				Assert.Contains(address, categories.Members(key, CWikiAccess.Open(categories.Record.State, categories.Record)));
			}
		}
		CWikiPage category = wiki.Page(state, new CWikiAddress(EWikiKind.Category, "victories-GER"))!;
		Assert.Equal("German victories", category.Title);
		Assert.Equal("Battles won by a side Germany fought on. Two pages are in it.", Says(category.Lead));
		CWikiTable table = category.Sections[0].Blocks[0].Table!;
		Assert.True(table.Sortable);
		Assert.Equal(new[] { "Battle", "Dates", "Location", "Victor", "Men lost" }, table.Columns.Select(c => c.Header));
		// The bloodiest first: the first battle cost 1,300 men, the second 500.
		Assert.Equal(new[] { "First Battle of Mlawa", "Second Battle of Mlawa" }, table.Rows.Select(r => Says(r.Cells[0])));
		Assert.Equal("1,300", Says(table.Rows[0].Cells[4]));
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Category, "nonsense-1")));
	}

	[Fact]
	public void A_list_ranks_its_members_by_a_figure_and_the_index_names_every_list()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.List, "bloodiest-battles"))!;
		CWikiTable table = page.Sections[0].Blocks[0].Table!;
		Assert.Equal(new[] { "#", "Battle", "Dates", "Victor", "Men lost" }, table.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "1", "First Battle of Mlawa", "1,300" }, new[] { 0, 1, 4 }.Select(i => Says(table.Rows[0].Cells[i])));
		Assert.Equal("2", Says(table.Rows[1].Cells[0]));

		CWikiPage index = wiki.Page(state, new CWikiAddress(EWikiKind.Lists, ""))!;
		var lists = index.Sections[0].Blocks[0].List!.Items;
		Assert.Equal(CWikiCategories.ListKeys.Length + CWikiPlaceLists.Keys.Length, lists.Count);
		Assert.Equal("List of the bloodiest battles — led by First Battle of Mlawa (1,300)", Says(lists[0]));
		Assert.Contains(wiki.Search(state, "bloodiest"), f => f.Address == new CWikiAddress(EWikiKind.List, "bloodiest-battles"));
		// The main page leads to them, and to the years.
		Assert.Contains(wiki.Page(state, CWikiAddress.Main)!.Sections.SelectMany(s => s.Blocks).Select(b => b.Paragraph).OfType<List<CWikiRun>>(),
			p => Says(p) == "Lists of records · Years: 1939");
	}

	[Fact]
	public void A_year_sums_itself_and_tells_its_months_as_timelines()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		Assert.Null(wiki.Page(state, CWikiAddress.OfYear(1940)));
		Assert.Null(wiki.Page(state, CWikiAddress.OfYear(1938)));
		CWikiPage page = wiki.Page(state, CWikiAddress.OfYear(1939))!;
		Assert.Equal("1939", page.Title);
		// No neighbours in a playthrough of one year: only the line to the year's records.
		Assert.Equal("For the year's leading commanders, units and countries, see Records of 1939.", Says(page.Hatnotes.Single()));
		Assert.Equal("1939 is the year the playthrough has reached, as of 29 September 1939. So far it has seen the outbreak of one war and two battles begun "
			+ "(1,800 men lost on land). Its bloodiest battle was the First Battle of Mlawa.", Says(page.Lead));
		CWikiFold september = page.Sections.Single(s => s.Heading == "Events").Blocks.Single().Fold!;
		Assert.Equal("September", september.Label);
		Assert.True(september.Open);
		// A small war's fighting is a campaign of its own (section 2): opened with its first battle.
		Assert.Equal(new[] { "The Fall Weiss broke out: Germany went to war with Poland.", "The Polish campaign opened with the First Battle of Mlawa.",
			"The First Battle of Mlawa began; it cost 1,300 men.",
			"The Second Battle of Mlawa began; it cost 500 men." }, september.Blocks[0].Timeline!.Entries.Select(e => Says(e.Runs)));
		Assert.Contains(wiki.Search(state, "1939"), f => f.Address == CWikiAddress.OfYear(1939));
		var see = page.Sections.Single(s => s.Heading == "See also").Blocks[0].List!.Items.Select(Says);
		Assert.Contains("Battles in 1939 (2)", see);
	}
}
