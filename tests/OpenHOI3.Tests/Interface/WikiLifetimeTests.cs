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
/// A country's life as the Wiki tells it (<c>docs/mechanics/wiki.md</c>, section 4, <i>A country's life</i>): nothing the
/// game went on doing for a country annexed, and what a country formed in play was formed with its starting state - its
/// laws, its government, its technologies - not its acts; a first in the world only of a level no country held at the start;
/// a side named by who led it at the hour; one entry into a war told once; and a puppet dated by its making.
/// </summary>
public class WikiLifetimeTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Slo = new("SLO");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Can = new("CAN");
	private static readonly CCountryTag Sia = new("SIA");
	private static readonly CCountryTag Jap = new("JAP");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"SLO" => "Slovakia",
		"FRA" => "France",
		"CAN" => "Canada",
		"SIA" => "Siam",
		"JAP" => "Japan",
		"economic_law" => "Economic Laws",
		"full_civilian_economy" => "Full Civilian Economy",
		"basic_mobilisation" => "Basic Mobilisation",
		"war_economy" => "War Economy",
		"head_of_state" => "Head of State",
		"allies" => "Allies",
		"axis" => "Axis",
		_ => key,
	};

	private static long Hour(int year, int month, int day, int hour = 0) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay + hour;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CLaw Law(string name) => new("economic_law", new CModifier(name));

	/// <summary>
	/// The record from 1 January 1936 to 1 January 1942. Poland adopts Basic Mobilisation in 1938, is annexed by Germany on
	/// 4 October 1939, and the game goes on changing its laws and researching for it. Slovakia is formed in play on 26 March
	/// 1939 at one in the afternoon, the next day's look writing what it was formed with - Full Civilian Economy, a head of
	/// state, a tank level - and it reaches War Economy on 22 September. Fall Weiss: Germany on Poland on 1 September,
	/// France joining Poland on the 3rd, Canada after Poland has gone. Siam joins at nine in the evening of 9 March 1940,
	/// leaves as Japan's puppet and joins again an hour later, the overlord's row written as the day turns.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		CLaw civilian = Law("full_civilian_economy"), basic = Law("basic_mobilisation"), war = Law("war_economy");
		var group = new CLawGroup("economic_law", 1);
		group.Laws.AddRange(new[] { civilian, basic, war });
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(3, "Bratislava", isSea: false) { Owner = Slo, Controller = Slo },
				new CProvince(4, "Paris", isSea: false) { Owner = Fra, Controller = Fra },
				new CProvince(5, "Ottawa", isSea: false) { Owner = Can, Controller = Can },
				new CProvince(6, "Bangkok", isSea: false) { Owner = Sia, Controller = Sia },
				new CProvince(7, "Tokyo", isSea: false) { Owner = Jap, Controller = Jap },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
				new CCountry { Tag = Slo, Name = "Slovakia", DefinitionFile = "", Capital = 3 },
				new CCountry { Tag = Fra, Name = "France", DefinitionFile = "", Capital = 4 },
				new CCountry { Tag = Can, Name = "Canada", DefinitionFile = "", Capital = 5 },
				new CCountry { Tag = Sia, Name = "Siam", DefinitionFile = "", Capital = 6 },
				new CCountry { Tag = Jap, Name = "Japan", DefinitionFile = "", Capital = 7 },
			})
		{
			LawGroups = new[] { group },
			GovernmentPositions = new[] { new CGovernmentPosition("head_of_state", 1, false) },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		foreach (CCountry country in state.Countries)
		{
			country.Laws["economic_law"] = civilian;
		}
		state.Country(Ger)!.Laws["economic_law"] = war;
		state.Country(Pol)!.Laws["economic_law"] = war;
		state.Country(Slo)!.Laws["economic_law"] = war;
		// Germany held Jet Engine 1 from the start and never changed it; France held Radar 1 (technology_start).
		state.Country(Ger)!.TechnologyLevels["jet_engine"] = 1;
		state.Country(Fra)!.TechnologyLevels["radar"] = 1;
		CCountry slovakia = state.Country(Slo)!;
		foreach (var (id, name) in new[] { (30, "Vojtech Tuka"), (31, "Jozef Tiso"), (32, "Karol Sidor") })
		{
			slovakia.Ministers[id] = new CMinister(id, name);
		}
		slovakia.Government["head_of_state"] = slovakia.Ministers[32];
		// Every other country's files declare a minister too: one that declares none is not ranked (CWikiRanking).
		foreach (CCountry country in state.Countries.Where(c => c.Tag != Slo))
		{
			country.Ministers[1] = new CMinister(1, country.Name + " minister");
		}
		var fallWeiss = new CWar("Fall Weiss");
		fallWeiss.Attackers.AddRange(new[] { Ger, Slo, Sia });
		fallWeiss.Defenders.AddRange(new[] { Fra, Can });
		state.Wars.Add(fallWeiss);
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), slo = Of("SLO"), fra = Of("FRA"), can = Of("CAN"), sia = Of("SIA"), jap = Of("JAP");
		int eco = Of("economic_law");

		// Germany's head start in its first day; France's first own level of Radar, its 2nd.
		Row("technology", Hour(1936, 1, 1, 5), ger, Of("tank"), 2);
		Row("technology", Hour(1937, 1, 1), fra, Of("radar"), 2);
		Row("technology", Hour(1937, 2, 1), pol, Of("radar"), 1);
		Row("technology", Hour(1938, 1, 1), pol, Of("rocket"), 1);
		Row("technology", Hour(1938, 2, 1), pol, Of("jet_engine"), 1);
		Row("technology", Hour(1939, 3, 27), slo, Of("tank"), 3);
		Row("technology", Hour(1939, 5, 1), slo, Of("radar"), 3);
		Row("technology", Hour(1939, 11, 1), pol, Of("rocket"), 2);

		Row("law", Hour(1938, 10, 28), pol, eco, Of("basic_mobilisation"), Of("full_civilian_economy"));
		Row("law", Hour(1939, 3, 27), slo, eco, Of("full_civilian_economy"), Of("war_economy"));
		Row("law", Hour(1939, 9, 22), slo, eco, Of("war_economy"), Of("full_civilian_economy"));
		Row("law", Hour(1939, 10, 5), pol, eco, Of("war_economy"), Of("basic_mobilisation"));

		Row("minister", Hour(1939, 3, 27), slo, Of("head_of_state"), 31, 30);
		Row("minister", Hour(1939, 5, 1), slo, Of("head_of_state"), 32, 31);

		Row("province_owner", Hour(1939, 3, 26, 13), 3, ger, slo, 0);
		Row("province_owner", Hour(1939, 10, 4, 12), 2, pol, ger, (int)ESettlement.Annexation);
		Row("annexed", Hour(1939, 10, 4, 12), pol, ger);

		Row("war_started", Hour(1939, 9, 1), 1, ger, pol);
		Row("war_side", Hour(1939, 9, 1), 1, ger, 1, 1, 0, 0);
		Row("war_side", Hour(1939, 9, 1), 1, pol, 0, 1, 0, 0);
		Row("war_side", Hour(1939, 9, 3), 1, fra, 0, 1, 0, 0);
		Row("war_side", Hour(1939, 10, 4, 12), 1, pol, 0, 0, (int)ESettlement.Annexation, ger);
		Row("war_side", Hour(1939, 10, 6, 18), 1, can, 0, 1, 0, 0);
		Row("war_side", Hour(1940, 3, 9, 21), 1, sia, 1, 1, 0, 0);
		Row("war_side", Hour(1940, 3, 9, 21), 1, sia, 1, 0, (int)ESettlement.Puppet, jap);
		Row("war_side", Hour(1940, 3, 9, 22), 1, sia, 1, 1, 0, 0);
		Row("overlord", Hour(1940, 3, 10), sia, 0, jap);

		foreach (int month in new[] { 1, 2 })
		{
			foreach (int country in new[] { ger, slo, pol })
			{
				Row("country_month", Hour(1939, 4 + month, 1), country, 10);
			}
		}
		state.SetClock(Hour(1942, 1, 1));
		return (state, new CWiki(Localise));
	}

	private static CWikiPage Page(CGameState state, CWiki wiki, string address) => wiki.Page(state, CWikiAddress.Parse(address)!.Value)!;

	private static CWikiTable LawTable(CWikiPage page) => page.Sections.Single(s => s.Heading == "Laws").Blocks.Single(b => b.Table is not null).Table!;

	[Fact]
	public void A_countrys_life_runs_from_the_start_or_its_forming_to_its_annexation_and_its_forming_look_is_its_starting_state()
	{
		(CGameState state, CWiki _) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(Hour(1939, 3, 26, 13), CWikiLifetime.Formed(r, "SLO"));
		Assert.Equal(Hour(1939, 3, 27), CWikiLifetime.FormingLook(r, "SLO"));
		Assert.Equal(Hour(1939, 10, 4, 12), CWikiLifetime.Ended(r, "POL"));
		Assert.Equal(-1, CWikiLifetime.Ended(r, "GER"));
		Assert.False(CWikiLifetime.Own(r, "SLO", Hour(1939, 3, 27)));
		Assert.True(CWikiLifetime.AtForming(r, "SLO", Hour(1939, 3, 27)));
		Assert.True(CWikiLifetime.Own(r, "SLO", Hour(1939, 3, 27, 1)));
		Assert.False(CWikiLifetime.Own(r, "SLO", Hour(1939, 3, 26)));
		Assert.True(CWikiLifetime.Own(r, "POL", Hour(1939, 10, 4, 11)));
		Assert.False(CWikiLifetime.Own(r, "POL", Hour(1939, 10, 5)));
		Assert.False(CWikiLifetime.Stood(r, "POL", Hour(1939, 10, 4, 12)));

		// Its head of state from its forming the one it was formed with - not the tag's default for a few hours before him.
		Assert.Equal(new[] { new CWikiTerm(31, Hour(1939, 3, 26, 13), Hour(1939, 5, 1)), new CWikiTerm(32, Hour(1939, 5, 1), -1) },
			CWikiOffices.Holders(r, state.Country(Slo)!, "head_of_state"));
	}

	[Fact]
	public void An_annexed_countrys_laws_stop_at_its_annexation_and_a_formed_ones_begin_with_what_it_was_formed_with()
	{
		(CGameState state, CWiki wiki) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(new[] { new CWikiLaws.CSpan("full_civilian_economy", -1, Hour(1938, 10, 28)), new CWikiLaws.CSpan("basic_mobilisation", Hour(1938, 10, 28), -1) },
			CWikiLaws.Spans(r, state.Country(Pol)!, "economic_law"));
		Assert.Equal(new[] { new CWikiLaws.CSpan("full_civilian_economy", Hour(1939, 3, 26, 13), Hour(1939, 9, 22)), new CWikiLaws.CSpan("war_economy", Hour(1939, 9, 22), -1) },
			CWikiLaws.Spans(r, state.Country(Slo)!, "economic_law"));

		CWikiPage poland = Page(state, wiki, "wiki://country/POL");
		Assert.Equal("Basic Mobilisation", Says(LawTable(poland).Rows.Single().Cells[1]));
		// Between the record's first day and its annexation, told in the past for a country no longer in being.
		Assert.StartsWith("Between 1 January 1936 and 4 October 1939, Poland changed its laws once. For how its economy's mobilisation stood beside the world's, see ", Says(poland.Sections.Single(s => s.Heading == "Laws").Blocks[0].Paragraph!));
		Assert.DoesNotContain(poland.Sections.Where(s => s.Heading == "History").SelectMany(s => s.Blocks).SelectMany(b => b.Fold?.Blocks ?? new())
			.SelectMany(b => b.Timeline?.Entries ?? new()), e => Says(e.Runs).Contains("War Economy"));

		CWikiPage slovakia = Page(state, wiki, "wiki://country/SLO");
		var row = LawTable(slovakia).Rows.Single();
		Assert.Equal("War Economy", Says(row.Cells[1]));
		Assert.Equal("Full Civilian Economy (to 22 Sep 1939)", Says(row.Cells[3]));
		// From its forming, not the record's first day.
		Assert.StartsWith("Between 26 March 1939 and today, Slovakia has changed its laws once.", Says(slovakia.Sections.Single(s => s.Heading == "Laws").Blocks[0].Paragraph!));
		var history = slovakia.Sections.Single(s => s.Heading == "History").Blocks.SelectMany(b => b.Fold!.Blocks).SelectMany(b => b.Timeline!.Entries).Select(e => Says(e.Runs)).ToList();
		Assert.DoesNotContain(history, e => e.Contains("Full Civilian Economy") || e.Contains("Jozef Tiso"));
		Assert.Contains(history, e => e.Contains("Adopted War Economy"));
		Assert.Contains(history, e => e.Contains("Appointed Karol Sidor"));
	}

	[Fact]
	public void The_mobilisation_race_tells_a_country_formed_with_a_law_as_formed_with_it_not_from_the_start()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage race = Page(state, wiki, "wiki://topic/mobilisation");
		CWikiTable table = race.Sections.Single().Blocks.Single().Table!;
		var slovakia = table.Rows.Single(x => Says(x.Cells[0]) == "Slovakia");
		// Formed with Full Civilian Economy: Basic Mobilisation and War Economy both reached on 22 September.
		Assert.Equal("22 Sep 1939", Says(slovakia.Cells[1]));
		Assert.Equal("22 Sep 1939", Says(slovakia.Cells[2]));
		var germany = table.Rows.Single(x => Says(x.Cells[0]) == "Germany");
		Assert.Equal("Start", Says(germany.Cells[2]));
		Assert.Contains("One country was at War Economy or beyond from the start.", Says(race.Lead));
	}

	[Fact]
	public void A_first_in_the_world_is_a_level_no_country_held_at_the_start_reached_by_a_countrys_own_research()
	{
		(CGameState state, CWiki _) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		// Radar 1: France held it at the start, its first row being its 2nd. Jet Engine 1: Germany's from the start, unchanged.
		// Rocket 1: nobody's - Poland's first. Rocket 2: researched for Poland after its annexation - nobody's.
		Assert.Equal(new[] { ("rocket", 1) }, r.FirstsOf("POL"));
		Assert.Equal(new[] { ("radar", 2) }, r.FirstsOf("FRA"));
		// Slovakia's tank level 3 it was formed with is no first; its own Radar 3 is.
		Assert.Equal(new[] { ("radar", 3) }, r.FirstsOf("SLO"));
		Assert.Empty(r.FirstsOf("GER"));
	}

	[Fact]
	public void A_side_is_named_by_who_led_it_at_the_hour_and_a_re_entry_the_same_day_is_one()
	{
		(CGameState state, CWiki wiki) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("POL", CWikiWarPage.SideLeader(r, 1, 2, Hour(1939, 9, 3), new[] { "FRA" }));
		Assert.Equal("FRA", CWikiWarPage.SideLeader(r, 1, 2, Hour(1939, 10, 6, 18), new[] { "CAN" }));
		Assert.Equal("FRA", CWikiWarPage.SideLeader(r, 1, 2, Hour(1940, 3, 9, 21)));

		var day = Page(state, wiki, "wiki://day/1939-10-06").Sections.SelectMany(s => s.Blocks).SelectMany(b => b.Timeline?.Entries ?? new()).Select(e => Says(e.Runs)).ToList();
		Assert.Contains(day, e => e.StartsWith("Canada joined the", StringComparison.Ordinal) && e.EndsWith("on France's side.", StringComparison.Ordinal));

		var siam = Page(state, wiki, "wiki://day/1940-03-09").Sections.SelectMany(s => s.Blocks).SelectMany(b => b.Timeline?.Entries ?? new())
			.Where(e => Says(e.Runs).StartsWith("Siam joined", StringComparison.Ordinal)).ToList();
		Assert.Single(siam);

		// The country's wars: one of the two it began between is its Defender; one that joined, with the side's leader then.
		CWikiTable Wars(string tag) => Page(state, wiki, "wiki://country/" + tag).Sections.Single(s => s.Heading == "Wars").Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal("Defender", Says(Wars("POL").Rows.Single().Cells[1]));
		Assert.Equal("With France", Says(Wars("CAN").Rows.Single().Cells[1]));
	}

	[Fact]
	public void A_side_is_named_by_its_leaders_faction_then_and_a_leader_holding_no_land_passes_the_lead()
	{
		(CGameState state, CWiki wiki) = World();
		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		// Poland holds Warszawa until 20 September and joins the Allies in March 1939; France was always of them, Germany of the Axis.
		record.TableNamed("province_controller")!.Add(Hour(1939, 9, 20), 2, Of("POL"), Of("GER"));
		record.TableNamed("faction")!.Add(Hour(1939, 3, 31), Of("POL"), 0, Of("allies"));
		state.Country(Fra)!.Faction = "allies";
		state.Country(Ger)!.Faction = "axis";
		var r = new CWikiRecord(state, new CWikiWords(Localise));

		Assert.Equal("", CWikiWarSide.FactionAt(r, "POL", Hour(1939, 3, 1)));
		Assert.Equal("allies", CWikiWarSide.FactionAt(r, "POL", Hour(1939, 4, 1)));
		Assert.Equal("axis", CWikiWarSide.FactionAt(r, "GER", Hour(1936, 1, 1)));

		// Poland leads its side while it holds land; with none, though still in the war, France does.
		Assert.Equal("POL", CWikiWarPage.SideLeader(r, 1, 2, Hour(1939, 9, 10)));
		Assert.Equal("FRA", CWikiWarPage.SideLeader(r, 1, 2, Hour(1939, 9, 25)));
		var defenders = CWikiWarSide.At(r, 1, 2, Hour(1939, 9, 10));
		Assert.Equal(("POL", "allies"), defenders);
		Assert.Equal("the Allies", CWikiWarSide.Name(r, defenders));
		Assert.Equal("the Allies", CWikiWarSide.Label(r, defenders));
		Assert.Equal("the Allies' side", Says(CWikiWarSide.Possessive(r, defenders)));
		Assert.Equal("the Axis' side", Says(CWikiWarSide.Possessive(r, CWikiWarSide.At(r, 1, 1, Hour(1939, 9, 10)))));

		// Canada joins France's side, of the Allies: the day's page and its own wars say so.
		var day = Page(state, wiki, "wiki://day/1939-10-06").Sections.SelectMany(s => s.Blocks).SelectMany(b => b.Timeline?.Entries ?? new()).Select(e => Says(e.Runs)).ToList();
		Assert.Contains(day, e => e.StartsWith("Canada joined the", StringComparison.Ordinal) && e.EndsWith("on the Allies' side.", StringComparison.Ordinal));
		CWikiTable wars = Page(state, wiki, "wiki://country/CAN").Sections.Single(s => s.Heading == "Wars").Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal("With the Allies", Says(wars.Rows.Single().Cells[1]));

		// Two sides led by countries of one faction are named by their countries.
		state.Country(Ger)!.Faction = "allies";
		var apart = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(("POL", ""), CWikiWarSide.At(apart, 1, 2, Hour(1939, 9, 10)));
		Assert.Equal("Poland's side", CWikiWarSide.Label(apart, ("POL", "")));
	}

	[Fact]
	public void A_puppet_is_dated_by_its_making_not_by_the_days_look_after_it()
	{
		(CGameState state, CWiki _) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(Hour(1940, 3, 9, 21), CWikiPuppets.Hour(r, 0));
	}

	[Fact]
	public void A_past_page_of_a_country_not_yet_formed_has_no_laws()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage before = Page(state, wiki, "wiki://country/SLO@1938-01-01");
		Assert.DoesNotContain(before.Sections, s => s.Heading == "Laws");
		Assert.Empty(before.Footer);
	}

	[Fact]
	public void National_unity_is_given_to_a_tenth_rounded_alike_in_the_home_front_and_beside_the_world()
	{
		Assert.Equal("91.7", CWikiWords.Tenths(91_650));
		Assert.Equal("92.3", CWikiWords.Tenths(92_349));
		Assert.Equal("0.0", CWikiWords.Tenths(-5));
	}
}
