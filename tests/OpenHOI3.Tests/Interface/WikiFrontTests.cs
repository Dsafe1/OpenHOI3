using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Paper;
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
/// The Wiki's front pages (<c>docs/mechanics/wiki.md</c>, sections 3 and 4): the main page's boxes, the countries' list
/// in two tables, the results page of a search and its ranking, and the index of the mods' pages.
/// </summary>
public class WikiFrontTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Slo = new("SLO");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"SLO" => "Slovakia",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"SLO_ADJ" => "Slovak",
		"BATTLE_OF" => "Battle of",
		"axis" => "Axis",
		"comintern" => "Comintern",
		"comintern_ADJ" => "Comintern",
		_ => key,
	};

	/// <summary>
	/// A German division's attack on a Polish one at Mlawa, won: <paramref name="lost"/> strength lost by each side
	/// (4,000 and 9,000 the 1,300 men of a battle worth featuring); with <paramref name="annexed"/>, Poland annexed after
	/// and Mlawa German; with <paramref name="slovaks"/>, a division of Slovakia - a country holding no land and at no
	/// war - beside the German one, in <paramref name="slovakFaction"/>; Germany in <paramref name="germanFaction"/>.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Mlawa(int germanLost = 4_000, int polishLost = 9_000, bool annexed = false, bool slovaks = false,
		string slovakFaction = "", string germanFaction = "axis")
	{
		var countries = new List<CCountry>
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Faction = germanFaction },
			new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
		};
		if (slovaks)
		{
			countries.Add(new CCountry { Tag = Slo, Name = "Slovakia", DefinitionFile = "", Faction = slovakFaction });
		}
		// Each country's files declare a minister: a country with none has no government and is in no list (CWikiRanking).
		for (int i = 0; i < countries.Count; i++)
		{
			countries[i].Ministers[9000 + i] = new CMinister(9000 + i, "Minister " + i);
		}
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			countries.ToArray());
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		// The whole record, as these pages are about what it tells; the fog of war a new game has is WikiIntelTests'.
		state.GamePlay.WikiIntel = OpenHOI3.Sim.Settings.EWikiIntelRule.Open;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id, string name)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1, "1. Infanterie-Division"), polish = Division(Pol, 2, "8 Dywizja Piechoty");
		CUnit? slovak = slovaks ? Division(Slo, 3, "1. pesia divízia") : null;
		state.Playthrough.Start(state);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		if (slovak is not null)
		{
			battle.Attacker.Add(slovak);
		}
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, german.SubUnits[0], germanLost, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, polish.SubUnits[0], polishLost, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		if (annexed)
		{
			state.Province(1).Owner = Ger;
			state.Province(1).Controller = Ger;
			state.Playthrough.Annexed(state, state.Country(Pol)!, state.Country(Ger)!);
		}
		// Past the battle's lull, in which another engagement there would still be the same battle: it is over.
		state.SetClock(state.TotalHours + CWikiRecord.SameBattleHours);
		return (state, new CWiki(Localise));
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CWikiSection Section(CWikiPage page, string heading) => page.Sections.Single(s => s.Heading == heading);

	[Fact]
	public void The_main_page_features_a_battle_worth_it_and_tells_the_news_as_a_timeline()
	{
		(CGameState state, CWiki wiki) = Mlawa(annexed: true);
		CWikiPage page = wiki.Page(state, CWikiAddress.Main, "GER")!;

		Assert.Equal("The encyclopedia of your playthrough.", Says(page.From));
		Assert.True(page.From.Single(r => r.Text == "your").Italic);
		// The title and that line are centred, as the lead under them is.
		Assert.True(page.TitleCentred);
		// The lead: two centred lines, the counts and then the day with the country played, its flag and link.
		Assert.True(page.LeadCentred);
		Assert.Equal("one war · one battle · no commanders who led in battle · two units · two countries\n8 September 1939 · Player: Germany", Says(page.Lead));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), page.Lead.Single(r => r.Flag == "GER").Link);
		Assert.Equal("one war · one battle · no commanders who led in battle · two units · two countries\n8 September 1939",
			Says(wiki.Page(state, CWikiAddress.Main, "")!.Lead));
		// One engagement is counted once: "in one engagement", never "one engagement engagements".
		CWikiSection featured = Section(page, "From today's featured battle");
		Assert.EndsWith("1,300 men were lost in one engagement, and it ended in a German victory.", Says(featured.Blocks[0].Paragraph!));
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, "1"), featured.Blocks[1].Paragraph!.Single().Link);
		// Every figure the record gives is one or two: nothing worth a "did you know".
		Assert.DoesNotContain(page.Sections, s => s.Heading == "Did you know…");

		// The news: a timeline of short dates, its sentences with no date of their own; the annexation of the same day.
		CWikiTimeline news = Section(page, "In the news").Blocks.Single().Timeline!;
		Assert.All(news.Entries, e => Assert.Equal("1 Sep", e.When));
		Assert.Contains(news.Entries, e => Says(e.Runs) == "German forces won the Battle of Mlawa.");
		Assert.Contains(news.Entries, e => Says(e.Runs) == "Poland was annexed by Germany.");

		// The wars: a narrow table of no headings, each war's years muted.
		CWikiTable wars = Section(page, "Wars").Blocks.Single().Table!;
		Assert.True(wars.Fit);
		Assert.All(wars.Columns, c => Assert.Equal("", c.Header));
		Assert.Equal("Fall Weiss", Says(wars.Rows[0].Cells[0]));
		Assert.True(wars.Rows[0].Cells[1].Single().Muted);
		Assert.Equal("since the start", Says(wars.Rows[0].Cells[1]));

		// The great powers in a table, then the way to every country and the player's.
		CWikiSection powers = Section(page, "Great powers");
		CWikiTable table = powers.Blocks[0].Table!;
		Assert.Equal(new[] { "Country", "Alliance", "IC" }, table.Columns.Select(c => c.Header));
		Assert.True(table.Columns[2].Figure);
		Assert.Equal("Axis", Says(table.Rows.Single().Cells[1]));
		Assert.Equal("Every country · Your country", Says(powers.Blocks[1].Paragraph!));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), powers.Blocks[1].Paragraph!.Last().Link);
		// The left column: the featured battle and the wars; the right: the news and the powers.
		Assert.Equal(2, page.SplitAt);
		Assert.Equal(new[] { "From today's featured battle", "Wars", "In the news", "Great powers" }, page.Sections.Select(s => s.Heading));
		// The featured battle is a box of the featured kind, drawn green in the Light and Dark looks; the rest are blue.
		Assert.Equal(new[] { true, false, false, false }, page.Sections.Select(s => s.Featured));
	}

	[Fact]
	public void A_skirmish_is_not_featured_and_a_game_watched_has_no_country_of_its_own()
	{
		// 400 men in one engagement: no featured battle; with nobody played, no link to the player's country.
		(CGameState state, CWiki wiki) = Mlawa(germanLost: 2_000, polishLost: 2_000);
		CWikiPage page = wiki.Page(state, CWikiAddress.Main, "")!;
		Assert.DoesNotContain(page.Sections, s => s.Heading == "From today's featured battle");
		// The line before the box's last, which leads to the lists and the years.
		Assert.Equal("Every country", Says(Section(page, "Great powers").Blocks[^2].Paragraph!));
	}

	[Fact]
	public void The_countries_are_two_tables_with_no_infobox_the_standing_and_the_fallen()
	{
		(CGameState state, CWiki wiki) = Mlawa(annexed: true);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Countries, ""), "GER")!;

		Assert.False(page.HasInfobox);
		Assert.Equal("List of countries", page.Title);
		// The lead: the page's day, and the rule for a country's being listed behind a "[?]".
		Assert.Equal("The following are lists of countries based on their status as of 8 September 1939.", Says(page.Lead));
		Assert.Equal("Criteria for inclusion: a country has to have held land or fought in a battle since 1 September 1939.", page.Lead[^1].Hint);
		// Found by its title, as a list.
		Assert.Equal(new CWikiAddress(EWikiKind.Countries, ""), wiki.Search(state, "list of countries")[0].Address);
		Assert.Equal(new[] { "Standing (1)", "Annexed or landless (1)" }, page.Sections.Select(s => s.Heading));
		CWikiTable standing = page.Sections[0].Blocks.Single().Table!;
		Assert.Equal(25, standing.Cap);
		Assert.Equal(new[] { "Country", "Capital", "Alliance", "IC", "Wars", "Battles", "Status" }, standing.Columns.Select(c => c.Header));
		List<List<CWikiRun>> germany = standing.Rows.Single().Cells;
		Assert.Equal("Germany", Says(germany[0]));
		Assert.Equal("1", Says(germany[4]));
		Assert.Empty(germany[6]);
		// A figure of nothing is a muted dash: Germany has no IC in this game.
		Assert.True(germany[3].Single().Muted);

		CWikiTable fallen = page.Sections[1].Blocks.Single().Table!;
		Assert.Equal(new[] { "Country", "Annexed", "By", "Wars", "Battles" }, fallen.Columns.Select(c => c.Header));
		List<List<CWikiRun>> poland = fallen.Rows.Single().Cells;
		Assert.Equal("Poland", Says(poland[0]));
		Assert.Equal("1 Sep 1939", Says(poland[1]));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), poland[2].Single().Link);
	}

	[Fact]
	public void A_country_that_never_held_land_but_fought_in_a_battle_is_listed_among_the_landless()
	{
		// Slovakia holds no land and is at no war: only its division in the battle's German camp lists it.
		(CGameState state, CWiki wiki) = Mlawa(slovaks: true);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Countries, ""), "GER")!;

		Assert.Equal(new[] { "Standing (2)", "Annexed or landless (1)" }, page.Sections.Select(s => s.Heading));
		List<List<CWikiRun>> slovakia = page.Sections[1].Blocks.Single().Table!.Rows.Single().Cells;
		Assert.Equal("Slovakia", Says(slovakia[0]));
		// Never annexed, by nobody, at no war: muted dashes, never a figure; its one battle counted.
		Assert.All(new[] { slovakia[1], slovakia[2], slovakia[3] }, cell => Assert.True(cell.Single().Muted && cell.Single().Text == "–"));
		Assert.Equal("1", Says(slovakia[4]));
	}

	/// <summary>The battle's infobox result, its lead and the main page's featured battle, of a Mlawa won decisively: 200 men lost to 900.</summary>
	private static (string Result, string Lead, string Background, string Featured) Told(bool slovaks, string slovakFaction = "", string germanFaction = "axis")
	{
		(CGameState state, CWiki wiki) = Mlawa(germanLost: 2_000, slovaks: slovaks, slovakFaction: slovakFaction, germanFaction: germanFaction);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"), "GER")!;
		CWikiPage main = wiki.Page(state, CWikiAddress.Main, "GER")!;
		return (Says(page.Infobox.Single(x => x.Label == "Result").Value!), Says(page.Lead), Says(Section(page, "Background").Blocks[0].Paragraph!),
			Says(Section(main, "From today's featured battle").Blocks[0].Paragraph!));
	}

	[Fact]
	public void A_battle_won_by_one_country_is_its_victory_graded_alike_in_the_infobox_the_lead_and_the_main_page()
	{
		(string result, string lead, _, string featured) = Told(slovaks: false);
		Assert.Equal("Decisive German victory", result);
		Assert.EndsWith("It ended in a decisive German victory.", lead);
		Assert.EndsWith("and it ended in a decisive German victory.", featured);
	}

	[Fact]
	public void A_camp_all_of_one_faction_with_an_adjective_is_named_by_it_never_as_allied()
	{
		// Germany and Slovakia both of a faction the localisation gives an _ADJ: its adjective, not "German and Slovak".
		(string result, string lead, string background, string featured) = Told(slovaks: true, slovakFaction: "comintern", germanFaction: "comintern");
		Assert.Equal("Decisive Comintern victory", result);
		Assert.EndsWith("It ended in a decisive Comintern victory.", lead);
		Assert.Contains("The Comintern attack opened with 6,000 troops; 3,000 Polish troops held the ground.", background);
		Assert.EndsWith("and it ended in a decisive Comintern victory.", featured);
		(CGameState state, CWiki wiki) = Mlawa(germanLost: 2_000, slovaks: true, slovakFaction: "comintern", germanFaction: "comintern");
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"), "GER")!;
		Assert.Equal(new[] { "Comintern", "Polish" }, page.Statistics.Single(x => x.Heading == "Order of battle").Blocks.Select(b => b.Subheading));
		Assert.StartsWith("The Comintern side lost", Says(page.Statistics.Single(x => x.Heading == "Result").Blocks[0].Paragraph!));
	}

	[Fact]
	public void A_camp_of_a_faction_with_no_adjective_is_told_around_its_name_and_its_victory_by_its_name()
	{
		// The Axis with no _ADJ, as in the game's own files: "troops of the Axis", never "Axis troops"; but a victory takes
		// its name where an adjective stands, as an encyclopedia words one - "Axis victory", never "victory for the Axis".
		(string result, string lead, string background, string featured) = Told(slovaks: true, slovakFaction: "axis");
		Assert.Equal("Decisive Axis victory", result);
		Assert.EndsWith("It ended in a decisive Axis victory.", lead);
		Assert.EndsWith("The attack by the Axis opened with 6,000 troops; 3,000 troops of Poland held the ground.", background);
		Assert.EndsWith("and it ended in a decisive Axis victory.", featured);

		(CGameState state, CWiki wiki) = Mlawa(germanLost: 2_000, slovaks: true, slovakFaction: "axis");
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"), "GER")!;
		// The headings by name, the other camp's too: "Axis" beside "Poland", not beside "Polish".
		Assert.Equal(new[] { "Axis", "Poland" }, page.Statistics.Single(x => x.Heading == "Order of battle").Blocks.Select(b => b.Subheading));
		Assert.StartsWith("The Axis' side lost 200 men and Poland's side 900 men; the Axis' side won",
			Says(page.Statistics.Single(x => x.Heading == "Result").Blocks[0].Paragraph!));

		// A paper's brief of it, either way it is worded.
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var issue = new CWikiPaperIssue("POL", CWikiPaperIssue.Covering((int)(state.TotalHours / CGameState.HoursPerDay)));
		var writer = new CWikiPaperWriter(r, new CWikiPaperSlant(r, "POL"), issue);
		CWikiPaperStory story = CWikiPaperDesk.Gather(r, 0, state.TotalHours + 1).Single(s => s.Kind == EWikiPaperStory.Battle);
		Assert.Matches("^(The forces of the Axis won the Battle of Mlawa\\.|The Battle of Mlawa ended in a decisive Axis victory\\.)$", Says(writer.Brief(story)));
	}

	[Fact]
	public void A_camp_not_all_of_one_faction_is_named_by_its_countries_and_three_or_more_by_the_first_and_allied()
	{
		// Slovakia in no faction: two countries named both.
		(string result, string lead, string background, _) = Told(slovaks: true);
		Assert.Equal("Decisive German and Slovak victory", result);
		Assert.EndsWith("It ended in a decisive German and Slovak victory.", lead);
		Assert.Contains("The German and Slovak attack opened with", background);

		(CGameState state, _) = Mlawa(slovaks: true);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal("German and allied", CWikiCampName.Of(r, new[] { "GER", "SLO", "POL" }, 0).Adjective);
		Assert.Equal("German", CWikiCampName.Of(r, new[] { "GER", "GER" }, 0).Adjective);

		// All of the Axis but for a German on the other camp: the faction tells them apart no more, the countries do.
		(state, _) = Mlawa(slovaks: true, slovakFaction: "axis");
		r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(("Axis", "the Axis", true), CWikiCampName.Of(r, new[] { "GER", "SLO" }, 0, new[] { "POL" }) is var axis ? (axis.Name, axis.Noun, axis.NounOnly) : default);
		Assert.Equal("German and Slovak", CWikiCampName.Of(r, new[] { "GER", "SLO" }, 0, new[] { "GER" }).Adjective);
	}

	[Fact]
	public void The_armies_of_the_world_are_a_river_of_each_countrys_men_under_arms_beside_its_industry()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		// Three months of the record's unit rows: a point of a brigade's strength a hundred men.
		CPlaythroughTable months = state.Playthrough.TableNamed("unit_month")!;
		int ger = state.Playthrough.Texts.Of("GER"), pol = state.Playthrough.Texts.Of("POL");
		for (int month = 0; month < 3; month++)
		{
			long hour = month * CGameState.HoursPerDay;
			months.Add(hour, 1, ger, 30_000 + month * 1_000, 2, 0, -1, 0, 0);
			months.Add(hour, 2, pol, 20_000 - month * 10_000, 1, 0, -1, 0, 0);
		}
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Countries, ""), "GER")!;

		CWikiSection army = page.Statistics.Single(s => s.Heading == "Army sizes of the world");
		CWikiBlock block = army.Blocks.Single();
		CWikiChart chart = block.Chart!;
		Assert.Equal(EWikiChartStyle.Stream, chart.Style);
		Assert.Equal("men", chart.Unit);
		// The largest at its peak first; a country with no men that month is nothing in it.
		Assert.Equal(new[] { "Germany", "Poland" }, chart.Lines.Select(l => l.Label));
		Assert.Equal(new[] { 3_000L, 2_000L }, chart.Points[0].Values);
		Assert.Equal(new[] { 3_200L, 0L }, chart.Points[2].Values);
		Assert.StartsWith("On the first of each month, each country's men under arms", block.Hint);
	}

	[Fact]
	public void A_name_typed_whole_comes_first_and_a_search_has_a_page_of_its_results()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		// "Mlawa" the province is the name typed; the Battle of Mlawa only holds it, a battle weighing more than a province.
		Assert.Equal(new CWikiAddress(EWikiKind.Province, "1"), wiki.Search(state, "mlawa")[0].Address);
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, "1"), wiki.Search(state, "battle of  MLAWA")[0].Address);

		// The address: the text as typed, spaces and all, or escaped as a link escapes it.
		Assert.Equal(new CWikiAddress(EWikiKind.Search, "battle of mlawa"), CWikiAddress.Parse("wiki://search/battle%20of%20mlawa"));
		Assert.Equal(new CWikiAddress(EWikiKind.Search, "battle of mlawa"), CWikiAddress.Parse("wiki://search/battle of mlawa"));
		Assert.Equal("wiki://search/battle of mlawa", new CWikiAddress(EWikiKind.Search, "battle of mlawa").ToString());

		CWikiPage page = wiki.Page(state, CWikiAddress.Parse("wiki://search/mlawa")!.Value, "GER")!;
		Assert.False(page.HasInfobox);
		Assert.Equal("Two pages match “mlawa”.", Says(page.Lead));
		// A section of each kind, the weightier first; a battle's year beside its name, a province alone.
		Assert.Equal(new[] { "Battles (1)", "Provinces (1)" }, page.Sections.Select(s => s.Heading));
		CWikiTable battles = page.Sections[0].Blocks.Single().Table!;
		Assert.Equal(new[] { "Name", "Year" }, battles.Columns.Select(c => c.Header));
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, "1"), battles.Rows[0].Cells[0].Single().Link);
		Assert.Equal("1939", Says(battles.Rows[0].Cells[1]));
		Assert.Single(page.Sections[1].Blocks.Single().Table!.Columns);

		CWikiPage none = wiki.Page(state, new CWikiAddress(EWikiKind.Search, "warszawa"), "GER")!;
		Assert.Equal("No page is named “warszawa”.", Says(none.Lead));
		Assert.Empty(none.Sections);
	}

	/// <summary>Two window pages in two tabs, and an article in the first tab's category.</summary>
	private sealed class CModPagesStandIn : OpenHOI3.Content.Windows.IModPages
	{
		public IReadOnlyList<OpenHOI3.Content.Windows.CModPage> Pages { get; } = new[]
		{
			new OpenHOI3.Content.Windows.CModPage("country_info/conversion", "BICE_WIN_CONVERSION", 10, "BICE_GROUP_COUNTRY", 20),
			new OpenHOI3.Content.Windows.CModPage("inspector/flags", "BICE_WIN_FLAGS", 10, "BICE_GROUP_INSPECTOR", 40),
		};

		public void Collect(CGameState state, OpenHOI3.Content.Windows.CModPage page, CCountryTag player) { }

		public void Draw(OpenHOI3.Content.Windows.CModPage page, CCountryTag player, OpenHOI3.Content.Windows.IModWindowCanvas canvas) { }

		public void Fill(OpenHOI3.Content.Windows.CModPage page, CCountryTag player, OpenHOI3.Content.Windows.INativeWindowCanvas canvas) { }

		public IReadOnlyList<OpenHOI3.Sim.Commands.CCommand> TakePosted() => Array.Empty<OpenHOI3.Sim.Commands.CCommand>();

		public bool TakeRefresh() => false;

		public string? TakeWikiOpen() => null;

		public int TakeMapCentre() => 0;
		public string? SceneData(OpenHOI3.Content.Windows.CModPage page, CCountryTag player) => null;

		public void Act(CGameState state, OpenHOI3.Content.Windows.CModPage page, CCountryTag player, string action, string value)
		{
		}
	}

	private sealed class CModWikiStandIn : OpenHOI3.Content.Windows.IModWiki
	{
		public IReadOnlyList<OpenHOI3.Content.Windows.CModWikiEntry> Entries { get; } = new[]
		{
			new OpenHOI3.Content.Windows.CModWikiEntry("help/fuel", "BICE_WIKI_FUEL", "BICE_GROUP_COUNTRY", 10, ""),
		};

		public OpenHOI3.Content.Windows.CModWikiContent? Build(CGameState state, OpenHOI3.Content.Windows.CModWikiEntry entry, string player, string id) =>
			new OpenHOI3.Content.Windows.CModWikiContent();
	}

	[Fact]
	public void The_mods_pages_are_an_index_of_tables_with_no_infobox()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		wiki.ModPages = () => new CModPagesStandIn();
		wiki.ModWiki = () => new CModWikiStandIn();

		CWikiPage index = wiki.Page(state, new CWikiAddress(EWikiKind.Pages, ""), "GER")!;
		Assert.Equal("Mods' pages", index.Title);
		Assert.False(index.HasInfobox);
		Assert.Equal("The mods add three pages in two groups.", Says(index.Lead));
		CWikiTable country = index.Sections[0].Blocks.Single().Table!;
		Assert.True(country.Fit);
		Assert.Equal(new[] { "Title", "Kind" }, country.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "Window page", "Article" }, country.Rows.Select(row => Says(row.Cells[1])));

		// A group's page leads back to them all.
		CWikiPage group = wiki.Page(state, new CWikiAddress(EWikiKind.Pages, "BICE_GROUP_INSPECTOR"), "GER")!;
		Assert.Equal(new CWikiAddress(EWikiKind.Pages, ""), group.From.Single(r => r.Link is not null).Link);
		Assert.Equal("The mods add one page under BICE_GROUP_INSPECTOR.", Says(group.Lead));

		// The main page's box: a list of the groups, each with its count muted, and a link to them all.
		CWikiSection box = wiki.Page(state, CWikiAddress.Main, "GER")!.Sections.Single(s => s.Heading == "From the mods");
		CWikiList list = box.Blocks[0].List!;
		Assert.Equal(new[] { "BICE_GROUP_COUNTRY two pages", "BICE_GROUP_INSPECTOR one page" }, list.Items.Select(Says));
		Assert.True(list.Items[0][1].Muted);
		Assert.Equal(new CWikiAddress(EWikiKind.Pages, ""), box.Blocks[1].Paragraph!.Single().Link);
	}
}
