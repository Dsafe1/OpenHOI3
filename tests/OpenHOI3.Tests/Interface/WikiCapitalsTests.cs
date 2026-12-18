using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Paper;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What the record keeps of capitals, commanders' countries and the start's technology, used by the Wiki (<c>docs/mechanics/wiki.md</c>): a country's capital as it
/// stood on a past page and in its paper (<c>capital_moved</c>), "not recorded" where an older record kept none; a
/// commander's country as it stood (<c>leader_country</c>); the firsts in the world counted from the levels held as the
/// record began (<c>technology_start</c>); and a country's life where it was formed in a day's first hour or annexed twice.
/// </summary>
public class WikiCapitalsTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Leb = new("LEB");
	private static readonly CCountryTag Syr = new("SYR");
	private static readonly CCountryTag Eth = new("ETH");
	private static readonly CCountryTag Ita = new("ITA");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"FRA" => "France",
		"FRA_ADJ" => "French",
		"LEB" => "Lebanon",
		"SYR" => "Syria",
		"ETH" => "Abyssinia",
		"ITA" => "Italy",
		_ => key,
	};

	private static long Hour(int year, int month, int day, int hour = 0) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay + hour;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// From 1 January 1936 to 1 January 1945. France moves its capital from Paris to Vichy on 11 July 1940; Rommel goes over
	/// to France on 1 June 1941. Germany's start: Tank 2. Lebanon is formed by an event's answer at midnight on 8 November
	/// 1943, its inheritance written at the next midnight; Syria in the midnight's own passes, written that hour. Abyssinia
	/// loses its last land on 26 June 1936 and is annexed on the 27th and again on 17 July.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World(bool keptCapitals = true)
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Paris", isSea: false) { Owner = Fra, Controller = Fra },
				new CProvince(3, "Vichy", isSea: false) { Owner = Fra, Controller = Fra },
				new CProvince(4, "Beirut", isSea: false) { Owner = Leb, Controller = Leb },
				new CProvince(5, "Damascus", isSea: false) { Owner = Syr, Controller = Syr },
				new CProvince(6, "Addis Abeba", isSea: false) { Owner = Ita, Controller = Ita },
				new CProvince(7, "Roma", isSea: false) { Owner = Ita, Controller = Ita },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Leb, Name = "Lebanon", DefinitionFile = "", Capital = 4 },
				new CCountry { Tag = Syr, Name = "Syria", DefinitionFile = "", Capital = 5 },
				new CCountry { Tag = Eth, Name = "Abyssinia", DefinitionFile = "", Capital = 6 },
				new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Capital = 7 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Country(Ger)!.TechnologyLevels["tank"] = 2;
		state.Leaders[7] = new CLeader(7) { Country = Ger, Name = "Rommel", Type = ELeaderType.Land };
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), fra = Of("FRA"), leb = Of("LEB"), syr = Of("SYR"), eth = Of("ETH"), ita = Of("ITA");
		if (!keptCapitals)
		{
			record.TableNamed("capital_moved")!.Clear();
		}
		else
		{
			Row("capital_moved", Hour(1940, 7, 11), fra, 2, 3);
		}
		state.Country(Fra)!.Capital = 3;
		Row("leader_country", Hour(1941, 6, 1), 7, ger, fra);
		state.Leaders[7].Country = Fra;

		// France reaches Tank 3 by its own research; Germany goes from 2 to 4 at once.
		Row("technology", Hour(1937, 5, 1), fra, Of("tank"), 3);
		Row("technology", Hour(1938, 5, 1), ger, Of("tank"), 4);

		Row("province_owner", Hour(1936, 6, 26), 6, eth, ita, 0);
		Row("annexed", Hour(1936, 6, 27), eth, ita);
		Row("law", Hour(1936, 6, 28), eth, Of("economic_law"), Of("war_economy"), Of("full_civilian_economy"));
		Row("annexed", Hour(1936, 7, 17), eth, ita);

		Row("province_owner", Hour(1943, 11, 8), 4, fra, leb, 0);
		Row("law", Hour(1943, 11, 9), leb, Of("economic_law"), Of("full_civilian_economy"), Of("basic_mobilisation"));
		Row("law", Hour(1943, 11, 20), leb, Of("economic_law"), Of("basic_mobilisation"), Of("full_civilian_economy"));
		Row("province_owner", Hour(1943, 11, 8), 5, fra, syr, 0);
		Row("law", Hour(1943, 11, 8), syr, Of("economic_law"), Of("full_civilian_economy"), Of("basic_mobilisation"));
		state.SetClock(Hour(1945, 1, 1));
		return (state, new CWiki(Localise));
	}

	private static CWikiPage Page(CGameState state, CWiki wiki, string address) => wiki.Page(state, CWikiAddress.Parse(address)!.Value)!;

	private static string Capital(CWikiPage page) => Says(page.Infobox.Single(row => row.Label == "Capital").Value!);

	[Fact]
	public void A_countrys_capital_is_the_one_it_had_on_the_day_in_its_infobox_lead_and_paper()
	{
		(CGameState state, CWiki wiki) = World();
		var words = new CWikiWords(Localise);
		var r = new CWikiRecord(state, words);
		Assert.Equal(2, CWikiCapitals.At(r, "FRA", Hour(1940, 7, 10, 23)));
		Assert.Equal(3, CWikiCapitals.At(r, "FRA", Hour(1940, 7, 11)));
		Assert.Equal(1, CWikiCapitals.At(r, "GER", Hour(1938, 1, 1)));

		Assert.Equal("Paris", Capital(Page(state, wiki, "wiki://country/FRA@1939-01-01")));
		Assert.Contains("governed from Paris", Says(Page(state, wiki, "wiki://country/FRA@1939-01-01").Lead));
		Assert.Equal("Vichy", Capital(Page(state, wiki, "wiki://country/FRA@1941-01-01")));
		Assert.Equal("Vichy", Capital(Page(state, wiki, "wiki://country/FRA")));

		Assert.Equal("The Paris Chronicle", CWikiPaperPage.Masthead(r, "FRA", Hour(1939, 1, 1)));
		Assert.Equal("The Vichy Chronicle", CWikiPaperPage.Masthead(r, "FRA", Hour(1941, 1, 1)));
	}

	[Fact]
	public void A_record_that_kept_no_capitals_says_a_past_capital_is_not_recorded_and_names_none()
	{
		(CGameState state, CWiki wiki) = World(keptCapitals: false);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Null(CWikiCapitals.At(r, "FRA", Hour(1939, 1, 1)));

		CWikiPage past = Page(state, wiki, "wiki://country/FRA@1939-01-01");
		Assert.Equal("Not recorded", Capital(past));
		Assert.DoesNotContain("governed from", Says(past.Lead));
		// The paper's name, a name, after today's capital; today's page, the game's own capital.
		Assert.Equal("The Vichy Chronicle", CWikiPaperPage.Masthead(r, "FRA", Hour(1939, 1, 1)));
		Assert.Equal("Vichy", Capital(Page(state, wiki, "wiki://country/FRA")));
	}

	[Fact]
	public void A_commanders_country_on_a_past_day_is_the_one_he_served_then()
	{
		(CGameState state, CWiki _) = World();
		var words = new CWikiWords(Localise);
		Assert.Equal("GER", CWikiAsOf.LeaderCountry(new CWikiRecord(state, words, Hour(1940, 1, 1, 23)), 7));
		Assert.Equal("FRA", CWikiAsOf.LeaderCountry(new CWikiRecord(state, words, Hour(1942, 1, 1, 23)), 7));
		Assert.Equal("FRA", CWikiAsOf.LeaderCountry(new CWikiRecord(state, words), 7));
	}

	[Fact]
	public void A_first_in_the_world_counts_from_the_levels_held_as_the_record_began_and_a_level_gained_two_at_a_time_keeps_its_first()
	{
		(CGameState state, CWiki _) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		// Germany held Tank 2: France's Tank 3 is the world's first, and Germany's 4 - reached two at a time - too.
		Assert.Equal(new[] { ("tank", 3) }, CWikiFirsts.Of(r, "FRA"));
		Assert.Equal(new[] { ("tank", 4) }, CWikiFirsts.Of(r, "GER"));

		// A record from before the start's levels were kept reads Germany's start from its first row, one too high: France's
		// first is lost, never one claimed wrongly.
		state.Playthrough.TableNamed("technology_start")!.Clear();
		var older = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Empty(CWikiFirsts.Of(older, "FRA"));
		Assert.Equal(new[] { ("tank", 4) }, CWikiFirsts.Of(older, "GER"));
	}

	[Fact]
	public void A_country_formed_at_midnight_by_an_answer_begins_with_the_next_midnights_look()
	{
		(CGameState state, CWiki _) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(Hour(1943, 11, 8), CWikiLifetime.Formed(r, "LEB"));
		Assert.Equal(Hour(1943, 11, 9), CWikiLifetime.FormingLook(r, "LEB"));
		Assert.True(CWikiLifetime.AtForming(r, "LEB", Hour(1943, 11, 9)));
		Assert.False(CWikiLifetime.Own(r, "LEB", Hour(1943, 11, 9)));
		Assert.True(CWikiLifetime.Own(r, "LEB", Hour(1943, 11, 20)));
		// Formed in the midnight's own passes, its facts written that hour: that hour's look.
		Assert.Equal(Hour(1943, 11, 8), CWikiLifetime.FormingLook(r, "SYR"));
	}

	[Fact]
	public void A_country_annexed_twice_ends_at_the_first_annexation_with_no_land_after()
	{
		(CGameState state, CWiki wiki) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(Hour(1936, 6, 27), CWikiLifetime.Ended(r, "ETH"));
		Assert.False(CWikiLifetime.Own(r, "ETH", Hour(1936, 6, 28)));
		Assert.Contains("until 27 June 1936", Says(Page(state, wiki, "wiki://country/ETH").Lead));
	}
}
