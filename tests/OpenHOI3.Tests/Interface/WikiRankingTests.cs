using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Politics;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A country whose files declare no minister is not ranked (<see cref="CWikiRanking"/>, <c>docs/mechanics/wiki.md</c>,
/// section 4, <i>A country's figures</i>): a mod's helper that holds land - here "Helper", tag HLP - is in none of a
/// country's figures beside the world's, the neutral countries, the mobilisation race or the list of countries, each saying
/// so, and its own page says "Not ranked" where its rank would be.
/// </summary>
public class WikiRankingTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Hlp = new("HLP");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"HLP" => "Helper",
		"economic_law" => "Economic Laws",
		"full_civilian_economy" => "Full Civilian Economy",
		"war_economy" => "War Economy",
		_ => key,
	};

	private static long Hour(int year, int month, int day) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>Germany and Poland, each with a minister, at war from 1 September 1937; the helper, with none, never at war and at War Economy from the start.</summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		var economy = new CLawGroup("economic_law", 0);
		foreach (string law in new[] { "full_civilian_economy", "war_economy" })
		{
			economy.Laws.Add(new CLaw("economic_law", new CModifier(law)) { Index = economy.Laws.Count });
		}
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol }, new CProvince(3, "Island", isSea: false) { Owner = Hlp, Controller = Hlp },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Hlp, Name = "Helper", DefinitionFile = "", Capital = 3 },
			})
		{
			LawGroups = new[] { economy },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Country(Ger)!.Ministers[1] = new CMinister(1, "Adolf Hitler");
		state.Country(Pol)!.Ministers[11] = new CMinister(11, "Ignacy Mościcki");
		foreach (CCountry country in state.Countries)
		{
			country.Laws["economic_law"] = economy.Laws[country.Tag == Pol ? 0 : 1];
		}
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int ger = record.Texts.Of("GER"), pol = record.Texts.Of("POL"), hlp = record.Texts.Of("HLP");
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		Row("war_side", Hour(1937, 9, 1), 1, ger, 1, 1);
		Row("war_side", Hour(1937, 9, 1), 1, pol, 0, 1);
		// The helper has the least industry and the most unity: were it ranked, it would be the lowest and the highest.
		Row("country_month", Hour(1938, 2, 1), ger, 100, 500, 0, 0, 0, 0, 0, 0, 0, 70000, 0, 0, 30000);
		Row("country_month", Hour(1938, 2, 1), pol, 50, 900, 0, 0, 0, 0, 0, 0, 0, 60000, 0, 0, 80000);
		Row("country_month", Hour(1938, 2, 1), hlp, 1, 0, 0, 0, 0, 0, 0, 0, 0, 100000, 0, 0, 101000);
		return (state, new CWiki(Localise));
	}

	private static CWikiPage Page(CGameState state, CWiki wiki, string address) => wiki.Page(state, CWikiAddress.Parse(address)!.Value)!;

	[Fact]
	public void Only_a_country_that_declares_no_minister_is_not_ranked()
	{
		(CGameState state, CWiki _) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.True(CWikiRanking.Ranked(r, "GER"));
		Assert.False(CWikiRanking.Ranked(r, "HLP"));
		// A real country's posts may stand empty: its declared pool is what is asked, not who sits.
		Assert.Empty(state.Country(Pol)!.Government);
		Assert.True(CWikiRanking.Ranked(r, "POL"));
	}

	[Fact]
	public void The_helper_is_in_no_rank_count_highest_or_lowest_and_the_note_says_why()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiBlock block = Page(state, wiki, "wiki://country/POL").Statistics.Single(s => s.Heading == "Beside the world").Blocks[0];
		var ic = block.Table!.Rows.Single(row => Says(row.Cells[0]) == "Industrial capacity").Cells;
		Assert.Equal(new[] { "50", "2nd of 2", "Germany (100)", "Poland (50)" }, ic.Skip(1).Select(Says));
		var unity = block.Table!.Rows.Single(row => Says(row.Cells[0]) == "National unity").Cells;
		Assert.Equal(new[] { "60.0%", "2nd of 2", "Germany (70.0%)", "Poland (60.0%)" }, unity.Skip(1).Select(Says));
		// How it is counted behind a "[?]"; who is left out, printed.
		Assert.Equal("On 1 February 1938, the record's last month counted, among the 2 countries that held land then and had a government; a figure several share, "
			+ "they share the rank, and of equals the first by name is shown. Men under arms are divisions' strength, a point of a brigade's strength a hundred men; "
			+ "national unity to a tenth of a point.\n\nHelper is not ranked: its files declare no minister, so it has no government.", block.Hint);
		Assert.Null(block.Note);
	}

	[Fact]
	public void The_helpers_own_page_gives_its_figures_not_ranked()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiBlock block = Page(state, wiki, "wiki://country/HLP").Statistics.Single(s => s.Heading == "Beside the world").Blocks[0];
		var ic = block.Table!.Rows.Single(row => Says(row.Cells[0]) == "Industrial capacity").Cells;
		Assert.Equal(new[] { "1", "Not ranked", "Germany (100)", "Poland (50)" }, ic.Skip(1).Select(Says));
		// Why it is not ranked is behind the "[?]" with how the others are, not a line of the page.
		Assert.Null(block.Note);
		Assert.StartsWith("On 1 February 1938, the record's last month counted. The other 2 countries that held land then are ranked, and the highest and lowest are theirs;",
			block.Hint);
		Assert.EndsWith("\n\nHelper is not ranked: its files declare no minister, so it has no government.", block.Hint);
	}

	[Fact]
	public void The_helper_is_neither_a_neutral_nor_in_the_mobilisation_race_nor_on_the_list_of_countries()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage neutrals = Page(state, wiki, "wiki://topic/neutrals");
		Assert.StartsWith("Of the two countries that have held land and had a government since 1 January 1936, none have never been at war.", Says(neutrals.Lead));
		Assert.DoesNotContain(neutrals.Sections, s => s.Heading == "Never at war");
		CWikiBlock into = neutrals.Sections.Single(s => s.Heading == "Into the war").Blocks.Single(b => b.Table is not null);
		Assert.Equal(new[] { "Germany", "Poland" }, into.Table!.Rows.Select(row => Says(row.Cells[0])));
		Assert.Equal("Helper is not counted: its files declare no minister, so it has no government.", into.Note);

		CWikiPage race = Page(state, wiki, "wiki://topic/mobilisation");
		CWikiBlock table = race.Sections.Single().Blocks[0];
		Assert.Equal(new[] { "Germany" }, table.Table!.Rows.Select(row => Says(row.Cells[0])));
		Assert.Equal("Helper is not counted: its files declare no minister, so it has no government.", table.Note);
		Assert.StartsWith("The day each country first held each law", table.Hint);

		// The list of countries leaves it out, and says so behind the criteria's "[?]"; its own page stays.
		CWikiPage list = Page(state, wiki, "wiki://countries");
		CWikiTable countries = list.Sections.Single().Blocks.Single().Table!;
		Assert.Equal(new[] { "Germany", "Poland" }, countries.Keys.Select(k => (string)k[0]).OrderBy(n => n, StringComparer.Ordinal));
		Assert.Equal("Standing (2)", list.Sections.Single().Heading);
		Assert.Equal("Criteria for inclusion: a country has to have held land or fought in a battle since 1 January 1936. "
			+ "Helper is not listed: its files declare no minister, so it has no government.", list.Lead.Single(run => run.Hint is not null).Hint);
		Assert.Equal(2, CWikiCountriesPage.Of(new CWikiRecord(state, new CWikiWords(Localise))).Count);
		Assert.NotNull(Page(state, wiki, "wiki://country/HLP"));
	}
}
