using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Politics;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The Wiki's politics (<c>docs/mechanics/wiki.md</c>, section 4): succession boxes, a post's list of holders, cabinets,
/// laws and the mobilisation race, the neutrals, production and an Armament Minister's record, a country's figures beside the
/// world's, and a war's navigation box.
/// </summary>
public class WikiPoliticsTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Swi = new("SWI");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"SWI" => "Switzerland",
		"head_of_state" => "Head of State",
		"head_of_government" => "Head of Government",
		"armament_minister" => "Armament Minister",
		"economic_law" => "Economic Laws",
		"full_civilian_economy" => "Full Civilian Economy",
		"basic_mobilisation" => "Basic Mobilisation",
		"war_economy" => "War Economy",
		"total_economic_mobilisation" => "Total Economic Mobilisation",
		"infantry_brigade" => "Infantry",
		_ => key,
	};

	private static long Hour(int year, int month, int day) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Germany, Poland and Switzerland from 1 January 1936: Germany's Armament Minister changes hands twice and its head of
	/// government twice, its economy goes from Basic Mobilisation to War Economy before its war with Poland on 1 September
	/// 1937; Switzerland is never at war.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		var economy = new CLawGroup("economic_law", 0);
		foreach (string law in new[] { "full_civilian_economy", "basic_mobilisation", "war_economy", "total_economic_mobilisation" })
		{
			economy.Laws.Add(new CLaw("economic_law", new CModifier(law)) { Index = economy.Laws.Count });
		}
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol }, new CProvince(3, "Bern", isSea: false) { Owner = Swi, Controller = Swi },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Swi, Name = "Switzerland", DefinitionFile = "", Capital = 3 },
			})
		{
			GovernmentPositions = new[] { new CGovernmentPosition("head_of_state", 1, false), new CGovernmentPosition("head_of_government", 2, false),
				new CGovernmentPosition("armament_minister", 3, true) },
			LawGroups = new[] { economy },
			SubUnitTypes = new Dictionary<string, CSubUnitType> { ["infantry_brigade"] = new CSubUnitType("infantry_brigade", EUnitBranch.Land) },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		CCountry germany = state.Country(Ger)!;
		foreach (var (id, name) in new[] { (1, "Adolf Hitler"), (2, "Rudolf Hess"), (3, "Hjalmar Schacht"), (4, "Hermann Göring"), (5, "Fritz Todt"), (6, "Franz von Papen") })
		{
			germany.Ministers[id] = new CMinister(id, name) { Ideology = "national_socialist" };
		}
		germany.Government["head_of_state"] = germany.Ministers[1];
		germany.Government["head_of_government"] = germany.Ministers[2];
		germany.Government["armament_minister"] = germany.Ministers[5];
		germany.Laws["economic_law"] = economy.Laws[2];
		// Poland's and Switzerland's files declare a minister each: one that declares none is not ranked (CWikiRanking).
		state.Country(Pol)!.Ministers[11] = new CMinister(11, "Ignacy Mościcki");
		state.Country(Swi)!.Ministers[21] = new CMinister(21, "Giuseppe Motta");
		foreach (CCountry country in state.Countries.Where(c => c.Tag != Ger))
		{
			country.Laws["economic_law"] = economy.Laws[0];
		}
		state.Leaders[7] = new CLeader(7) { Name = "Guderian", Country = Ger, Type = ELeaderType.Land };
		state.Leaders[8] = new CLeader(8) { Name = "Hoth", Country = Ger, Type = ELeaderType.Land };
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), swi = Of("SWI");
		// The start: a division led by Guderian.
		Row("unit_created", Hour(1936, 1, 1), 100, ger, (int)EUnitKind.Division, 1, Of("infantry_brigade"), Of("2. Panzer-Division"), 0);
		Row("unit_leader", Hour(1936, 1, 1), 100, 0, 7);
		// The Armament Minister: Schacht at the start, Göring from 1 May 1937, Todt from 1 March 1938.
		Row("minister", Hour(1937, 5, 1), ger, Of("armament_minister"), 4, 3);
		Row("law", Hour(1937, 6, 1), ger, Of("economic_law"), Of("war_economy"), Of("basic_mobilisation"));
		Row("unit_leader", Hour(1937, 7, 1), 100, 7, 8);
		// The head of government: Hess at the start, von Papen from 1 January 1938, Hess again from 1 January 1939.
		Row("minister", Hour(1938, 1, 1), ger, Of("head_of_government"), 6, 2);
		Row("minister", Hour(1938, 3, 1), ger, Of("armament_minister"), 5, 4);
		Row("minister", Hour(1939, 1, 1), ger, Of("head_of_government"), 2, 6);
		Row("war_side", Hour(1937, 9, 1), 1, ger, 1, 1);
		Row("war_side", Hour(1937, 9, 1), 1, pol, 0, 1);
		// Production: a brigade under Göring, in 1937, and one under Todt, in 1938.
		Row("produced", Hour(1937, 6, 10), ger, Of("infantry_brigade"), 101, 1010);
		Row("produced", Hour(1938, 6, 10), ger, Of("infantry_brigade"), 102, 1020);
		// The months: each country's industry, manpower and unity, neutrality.
		foreach ((int month, int year) in new[] { (2, 1936), (6, 1937), (2, 1938) })
		{
			Row("country_month", Hour(year, month, 1), ger, 100 + month, 500, 0, 0, 0, 0, 0, 0, 0, 70000, 0, 0, 30000);
			Row("country_month", Hour(year, month, 1), pol, 50, 900, 0, 0, 0, 0, 0, 0, 0, 60000, 0, 0, 80000);
			Row("country_month", Hour(year, month, 1), swi, 20, 100, 0, 0, 0, 0, 0, 0, 0, 90000, 0, 0, 95000);
		}
		return (state, new CWiki(Localise));
	}

	private static CWikiPage Page(CGameState state, CWiki wiki, string address) => wiki.Page(state, CWikiAddress.Parse(address)!.Value)!;

	[Fact]
	public void A_posts_holders_are_in_order_the_first_from_whom_the_first_taking_was_taken()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://office/GER-armament_minister");
		Assert.Equal("Armament Minister of Germany", page.Title);
		Assert.Contains("has had three holders since 1 January 1936", Says(page.Lead));
		Assert.Contains("Fritz Todt has held it since 1 March 1938.", Says(page.Lead));
		CWikiTable table = page.Sections.Single().Blocks[0].Table!;
		Assert.Equal(new[] { "Hjalmar Schacht", "Hermann Göring", "Fritz Todt" }, table.Rows.Select(row => Says(row.Cells[1])));
		Assert.Equal(new[] { "Start", "1 May 1937", "1 Mar 1938" }, table.Rows.Select(row => Says(row.Cells[3])));
		// Days from the day taken to the day left; none for the start's holder.
		Assert.Equal(new[] { "–", "304" }, table.Rows.Take(2).Select(row => Says(row.Cells[5])));
		// The Armament Minister's: industry in the first and last month counted in each term, and what was delivered.
		Assert.Equal(new[] { "102", "106", "–" }, table.Rows.Select(row => Says(row.Cells[6])));
		Assert.Equal(new[] { "0", "1", "1" }, table.Rows.Select(row => Says(row.Cells[^1])));
	}

	[Fact]
	public void A_politicians_succession_box_names_who_came_before_and_after()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://minister/GER-4");
		CWikiTable box = page.Footer.Select(b => b.Table).First(t => t is not null)!;
		var row = Assert.Single(box.Rows).Cells;
		Assert.Equal("Preceded by\nHjalmar Schacht", Says(row[0]));
		Assert.Equal("Armament Minister\n1 May 1937 – 1 Mar 1938", Says(row[1]));
		Assert.Equal("Succeeded by\nFritz Todt", Says(row[2]));
		// His record in office, told beside his term.
		Assert.Contains("Germany's industry stood at 106 IC", Says(page.Sections.Single(s => s.Heading == "Record in office").Blocks[0].Paragraph!));
		Assert.Contains("Its production delivered one brigade, ship or air group while Hermann Göring held the post.",
			Says(page.Sections.Single(s => s.Heading == "Record in office").Blocks[0].Paragraph!));

		// The start's holder, who no longer holds it, held it all the same.
		CWikiPage schacht = Page(state, wiki, "wiki://minister/GER-3");
		Assert.Contains("who last served as its armament minister until 1 May 1937", Says(schacht.Lead));
		Assert.Equal("Start", Says(schacht.Footer.First(b => b.Table is not null).Table!.Rows[0].Cells[0]));
	}

	[Fact]
	public void A_cabinet_is_a_head_of_governments_term_named_whole_and_numbered_where_he_headed_two()
	{
		(CGameState state, CWiki wiki) = World();
		CCountry germany = state.Country(Ger)!;
		var r = new CWikiRecord(state, wiki.Words);
		Assert.Equal(new[] { "Cabinet of Rudolf Hess (first)", "Cabinet of Franz von Papen", "Cabinet of Rudolf Hess (second)" },
			Enumerable.Range(1, 3).Select(n => CWikiCabinetPage.Name(r, germany, n)));

		CWikiPage page = Page(state, wiki, "wiki://cabinet/GER-2");
		Assert.Equal("The Cabinet of Franz von Papen was the government of Germany from 1 January 1938 to 1 January 1939, with Franz von Papen at its head. It sat for 365 days. Its posts changed hands once while it sat.",
			Says(page.Lead));
		Assert.Contains(page.Infobox, row => row.Label == "Predecessor" && Says(row.Value!) == "Cabinet of Rudolf Hess (first)");
		var composition = page.Sections.Single(s => s.Heading == "Composition").Blocks[0].Table!;
		Assert.Equal(new[] { "Adolf Hitler", "Franz von Papen", "Hermann Göring", "Fritz Todt" }, composition.Rows.Select(row => Says(row.Cells[1])));
		var changes = page.Sections.Single(s => s.Heading == "Changes").Blocks[0].Timeline!;
		Assert.Equal("Fritz Todt succeeded Hermann Göring as Armament Minister.", Says(Assert.Single(changes.Entries).Runs));
		// The country under it: nothing for one month counted; the first cabinet's first and last month.
		Assert.Empty(page.Statistics);
		var figures = Page(state, wiki, "wiki://cabinet/GER-1").Statistics.Single().Blocks[0].Table!;
		Assert.Equal(new[] { "", "1 Feb 1936", "1 Jun 1937" }, figures.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "Industrial capacity", "102", "106" }, figures.Rows[0].Cells.Select(Says));
	}

	[Fact]
	public void A_country_shows_its_laws_with_what_each_replaced_and_its_cabinets()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://country/GER");
		var laws = page.Sections.Single(s => s.Heading == "Laws").Blocks.Single(b => b.Table is not null).Table!;
		var row = Assert.Single(laws.Rows).Cells;
		Assert.Equal(new[] { "Economic Laws", "War Economy", "1 Jun 1937" }, row.Take(3).Select(Says));
		Assert.Equal("Basic Mobilisation (to 1 Jun 1937)", Says(row[3]));
		var cabinets = page.Sections.Single(s => s.Heading == "Cabinets");
		Assert.Contains("has had three cabinets since 1 January 1936,", Says(cabinets.Blocks[0].Paragraph!));
		// At its foot, the box of its offices and cabinets.
		Assert.Contains(page.Footer, b => b.Fold?.Label == "Government of Germany");
	}

	[Fact]
	public void The_mobilisation_race_counts_days_from_war_economy_to_the_first_war()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://topic/mobilisation");
		Assert.Contains("Germany was the first to reach it, on 1 June 1937, 92 days before its first war.", Says(page.Lead));
		var table = page.Sections.Single().Blocks[0].Table!;
		var row = Assert.Single(table.Rows).Cells;
		Assert.Equal(new[] { "Germany", "Start", "1 Jun 1937", "–", "1 Sep 1937", "92 days before" }, row.Select(Says));
	}

	[Fact]
	public void A_law_whose_start_the_record_does_not_hold_is_not_known_in_the_race()
	{
		(CGameState state, CWiki wiki) = World();
		CPlaythrough record = state.Playthrough;
		// An older save's adoption, with no law it replaced.
		record.TableNamed("law")!.Add(Hour(1937, 7, 1), record.Texts.Of("POL"), record.Texts.Of("economic_law"), record.Texts.Of("basic_mobilisation"));
		CWikiPage page = Page(state, wiki, "wiki://topic/mobilisation");
		var poland = page.Sections.Single().Blocks[0].Table!.Rows.Single(row => Says(row.Cells[0]) == "Poland").Cells;
		Assert.Equal(new[] { "?", "?", "?" }, poland.Skip(1).Take(3).Select(Says));
	}

	[Fact]
	public void The_neutrals_name_the_last_country_never_at_war()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://topic/neutrals");
		Assert.Equal("Of the three countries that have held land since 1 January 1936, one has never been at war. Switzerland is the last country still holding land that has never gone to war.",
			Says(page.Lead));
		CWikiBlock never = page.Sections.Single(s => s.Heading == "Never at war").Blocks[0];
		var peace = never.Table!;
		Assert.Equal(new[] { "Switzerland", "–", "95.0", "95.0 (February 1938)", "Holds land" }, Assert.Single(peace.Rows).Cells.Select(Says));
		// How it is counted behind a "[?]"; nothing left out, nothing printed.
		Assert.StartsWith("Never at war: in no war's sides", never.Hint);
		Assert.Null(never.Note);
		var into = page.Sections.Single(s => s.Heading == "Into the war").Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Germany", "Poland" }, into.Rows.Select(row => Says(row.Cells[0])));
	}

	[Fact]
	public void Production_counts_what_the_factories_delivered()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://topic/production");
		Assert.Contains("the world's factories have delivered two brigades, the first on 10 June 1937. Germany built the most, two of them.", Says(page.Lead));
		var byCountry = page.Sections.Single(s => s.Heading == "By country").Blocks[0].Table!;
		Assert.Equal(new[] { "Germany", "–", "2", "0", "0", "2" }, byCountry.Rows[0].Cells.Select(Says));
	}

	[Fact]
	public void A_countrys_figures_are_ranked_among_those_that_held_land_that_month()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://country/POL");
		var table = page.Statistics.Single(s => s.Heading == "Beside the world").Blocks[0].Table!;
		var ic = table.Rows.Single(row => Says(row.Cells[0]) == "Industrial capacity").Cells;
		Assert.Equal(new[] { "50", "2nd of 3", "Germany (102)", "Switzerland (20)" }, ic.Skip(1).Select(Says));
		var manpower = table.Rows.Single(row => Says(row.Cells[0]) == "Manpower pool").Cells;
		Assert.Equal("1st of 3", Says(manpower[2]));
		var unity = table.Rows.Single(row => Says(row.Cells[0]) == "National unity").Cells;
		Assert.Equal(new[] { "60.0%", "3rd of 3" }, unity.Skip(1).Take(2).Select(Says));
	}

	[Fact]
	public void A_commanders_succession_box_names_who_led_the_unit_after_him()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://leader/7");
		var row = Assert.Single(page.Footer.First(b => b.Table is not null).Table!.Rows).Cells;
		Assert.Equal("Start", Says(row[0]));
		Assert.Equal("Commander of the 2. Panzer-Division\nStart – 1 Jul 1937", Says(row[1]));
		Assert.Equal("Succeeded by\nHoth", Says(row[2]));
		CWikiPage hoth = Page(state, wiki, "wiki://leader/8");
		Assert.Equal("Preceded by\nGuderian", Says(hoth.Footer.First(b => b.Table is not null).Table!.Rows[0].Cells[0]));
	}

	[Fact]
	public void A_wars_navigation_box_is_folded_at_the_foot_of_its_page()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = Page(state, wiki, "wiki://war/1");
		CWikiFold box = Assert.Single(page.Footer).Fold!;
		Assert.False(box.Open);
		Assert.Equal(new CWikiAddress(EWikiKind.War, "1"), box.Link);
		var rows = box.Blocks[0].Table!.Rows;
		Assert.Equal(new[] { "Germany", "Poland" }, rows.Take(2).Select(row => Says(row.Cells[1])));
	}
}
