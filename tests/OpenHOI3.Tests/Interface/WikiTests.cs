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
/// the Wiki's pages (<c>docs/mechanics/wiki.md</c>): an address read and written, a phrase given by a localisation
/// key over its English, and a battle's page made from a battle the record told - its name, sides, losses and story.
/// </summary>
public class WikiTests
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
		"WIKI_FALL_OF" => "Untergang von $PLACE$",
		_ => key,
	};

	[Fact]
	public void An_address_is_read_with_or_without_its_scheme_and_written_back()
	{
		Assert.Equal(new CWikiAddress(EWikiKind.Battle, "2206"), CWikiAddress.Parse("wiki://battle/2206"));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), CWikiAddress.Parse(" Country/GER "));
		Assert.Equal("wiki://leader/272", new CWikiAddress(EWikiKind.Leader, "272").ToString());
		Assert.Null(CWikiAddress.Parse("wiki://nonsense/1"));
		Assert.Null(CWikiAddress.Parse("Warszawa"));
	}

	[Theory]
	[InlineData("12")]
	[InlineData("5")]
	[InlineData("+5")]
	[InlineData("main,pages")]
	[InlineData("12/3")]
	[InlineData("wiki://12")]
	[InlineData("-14")]
	public void A_kind_is_read_by_its_name_alone_so_a_number_typed_is_a_search_not_a_page(string text)
	{
		// Enum.TryParse would take 12 for the list of countries, 5 and +5 for the main page, main,pages for the two joined.
		Assert.Null(CWikiAddress.Parse(text));
	}

	[Fact]
	public void A_redirect_names_its_targets_kind_by_name_alone()
	{
		Assert.Null(CWikiAddress.Parse("wiki://redirect/14-3/Old name")!.Value.Redirected());
		Assert.Equal((new CWikiAddress(EWikiKind.Battle, "3"), "Old name"), CWikiAddress.Parse("wiki://redirect/BATTLE-3/Old name")!.Value.Redirected());
	}

	[Theory]
	[InlineData("main", EWikiKind.Main, "")]
	[InlineData("MAIN", EWikiKind.Main, "")]
	[InlineData("wiki://countries", EWikiKind.Countries, "")]
	[InlineData("unit/7", EWikiKind.Unit, "7")]
	public void A_kinds_name_still_names_its_page_whatever_its_case(string text, EWikiKind kind, string id)
	{
		Assert.Equal(new CWikiAddress(kind, id), CWikiAddress.Parse(text));
	}

	[Fact]
	public void A_phrase_is_the_localisations_where_it_gives_the_key_and_the_engines_english_else()
	{
		var words = new CWikiWords(Localise);
		Assert.Equal("Untergang von Paris", words.Text("WIKI_FALL_OF", "Fall of $PLACE$", ("PLACE", "Paris")));
		Assert.Equal("Siege of Paris", words.Text("WIKI_SIEGE_OF", "Siege of $PLACE$", ("PLACE", "Paris")));
		List<CWikiRun> runs = words.Runs("WIKI_X", "$A$ went to war with $B$.",
			("A", new List<CWikiRun> { new("Germany", new CWikiAddress(EWikiKind.Country, "GER"), Flag: "GER") }),
			("B", new List<CWikiRun> { CWikiRun.Plain("Poland") }));
		Assert.Equal(new[] { "Germany", " went to war with ", "Poland", "." }, runs.Select(r => r.Text));
		Assert.Equal("GER", runs[0].Flag);
		Assert.Equal("2–22 September 1939", words.Span(new CDate(1939, 9, 2).DayNumber * 24L, new CDate(1939, 9, 22).DayNumber * 24L + 5));
		Assert.Equal("Third", words.Ordinal(3));
		Assert.Equal("12th", words.Ordinal(12));
	}

	[Fact]
	public void A_length_is_whole_years_months_and_days_in_figures_none_left_out_but_noughts()
	{
		var words = new CWikiWords(Localise);
		long Hour(int y, int m, int d) => new CDate(y, m, d).DayNumber * 24L;
		Assert.Equal("6 years, 1 day", words.Lasting(Hour(1939, 9, 1), Hour(1945, 9, 2) + 13));
		Assert.Equal("1 year", words.Lasting(Hour(1940, 3, 1), Hour(1941, 3, 1)));
		Assert.Equal("3 months, 12 days", words.Lasting(Hour(1940, 5, 10), Hour(1940, 8, 22)));
		// A month from the 31st ends on the month's last day where it is shorter: 31 January to 28 February is a month.
		Assert.Equal("1 month", words.Lasting(Hour(1940, 1, 31), Hour(1940, 2, 28)));
		Assert.Equal("1 month, 1 day", words.Lasting(Hour(1940, 1, 31), Hour(1940, 3, 1)));
		Assert.Equal("11 months, 29 days", words.Lasting(Hour(1939, 12, 2), Hour(1940, 12, 1)));
		Assert.Equal("", words.Lasting(Hour(1940, 1, 1) + 2, Hour(1940, 1, 1) + 20));
	}

	/// <summary>A German division's attack on a Polish one at Mlawa, the record told it from the start, and the battle won.</summary>
	private static (CGameState State, CWiki Wiki) Mlawa() => Mlawa(ended: true);

	private static (CGameState State, CWiki Wiki) Mlawa(bool ended)
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			});
		// Each country's files declare a minister: a country with none has no government and is in no list (CWikiRanking).
		foreach (CCountry country in state.Countries)
		{
			country.Ministers[9000] = new CMinister(9000, "Minister of " + country.Name);
		}
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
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
		state.Playthrough.Start(state);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, german.SubUnits[0], 4_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, polish.SubUnits[0], 9_000, ELossCause.Combat, battle);
		if (ended)
		{
			battle.IsConcluded = true;
			state.Playthrough.BattleEnded(state, battle);
			// Past the battle's lull, in which another engagement there would still be the same battle: it is over.
			state.SetClock(state.TotalHours + CWikiRecord.SameBattleHours);
		}
		return (state, new CWiki(Localise));
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Body(CWikiPage page) => Says(page.Lead) + "\n"
		+ string.Join("\n", page.Sections.SelectMany(s => s.Blocks).Select(b => Says(b.Paragraph ?? new())));

	[Fact]
	public void A_battle_told_by_the_record_has_a_page_of_its_name_sides_losses_and_course()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage? page = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"));

		Assert.NotNull(page);
		Assert.Equal("Battle of Mlawa", page!.Title);
		Assert.Equal(1, page.MapProvince);
		string infobox = string.Join("|", page.Infobox.Select(row => row.Label + ":" + string.Concat((row.Value ?? row.Left ?? new()).Select(r => r.Text))
			+ string.Concat((row.Right ?? new()).Select(r => r.Text))));
		Assert.Contains("Germany", infobox);
		Assert.Contains("Poland", infobox);
		Assert.Contains("400 men900 men", infobox);
		Assert.Contains("German victory", infobox);
		// The battle told in words, its figures in the infobox and the statistics' table.
		Assert.Contains("German forces attacked the Polish positions and had the better of it.", Body(page));
		// A battle of one engagement has no table of its engagements: the infobox and the order of battle say it all.
		Assert.DoesNotContain(page.Statistics, s => s.Heading == "Engagements");
		CWikiSection order = page.Statistics.Single(s => s.Heading == "Order of battle");
		Assert.Equal(new[] { "German", "Polish" }, order.Blocks.Select(b => b.Subheading));
		Assert.Equal("1. Infanterie-Division", order.Blocks[0].Table!.Rows[0].Cells[0][0].Text);
		Assert.Equal("400", order.Blocks[0].Table!.Rows[0].Cells[1][0].Text);
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "99")));
	}

	[Fact]
	public void The_main_page_counts_what_the_record_holds_and_features_its_bloodiest_battle()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage page = wiki.Page(state, CWikiAddress.Main, "GER")!;

		Assert.Equal(CWikiAddress.Main, CWiki.Home);
		Assert.Equal("wiki://main", CWikiAddress.Main.ToString());
		Assert.Equal(CWikiAddress.Main, CWikiAddress.Parse("wiki://main"));
		string body = Body(page);
		Assert.Contains("one war · one battle · no commanders who led in battle · two units · two countries", body);
		Assert.Contains("Player: Germany", body);
		Assert.Contains("The Battle of Mlawa, fought 1 September 1939 between Germany and Poland, was the bloodiest battle since 1 September 1939: 1,300 men were lost", body);
		// A game watched with nobody played: no "Player", no country of the player's in the box.
		CWikiPage watched = wiki.Page(state, CWikiAddress.Main, "")!;
		Assert.DoesNotContain("Player:", Body(watched));
		Assert.DoesNotContain(watched.Infobox, row => row.Label == "Your country");
	}

	[Fact]
	public void A_province_and_a_list_of_battles_have_pages_of_their_own()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage province = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "1"))!;
		Assert.Equal("Mlawa", province.Title);
		Assert.Equal(1, province.MapProvince);
		// A unit's place is where the record last saw it: made at Mlawa, never moved.
		Assert.Equal(1, wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "1"))!.MapProvince);
		// A list has no place.
		Assert.Equal(0, wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "war-1"))!.MapProvince);
		Assert.Contains("One battle was fought there, and it never changed hands.", Body(province));

		CWikiPage list = wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "war-1"))!;
		CWikiTable table = list.Sections.Single(s => s.Heading.Length > 0).Blocks.Single().Table!;
		Assert.True(table.Sortable);
		Assert.Equal(table.Rows.Count, table.Keys.Count);
		Assert.Equal(table.Columns.Count, table.Keys[0].Length);
		Assert.Equal("Battle of Mlawa", table.Keys[0][0]);
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "war-9")));
		// A war of one battle is one campaign: a quarter of its land battles and more.
		Assert.Equal("Polish campaign", wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "1"))!.Title);
	}

	[Fact]
	public void A_count_takes_its_nouns_number_and_an_article_its_words_first_letter()
	{
		var words = new CWikiWords(Localise);
		Assert.Equal("one battle", words.Counted(1, "WIKI_N_BATTLES", "battle", "battles"));
		Assert.Equal("two battles", words.Counted(2, "WIKI_N_BATTLES", "battle", "battles"));
		Assert.Equal("12 battles", words.Counted(12, "WIKI_N_BATTLES", "battle", "battles"));
		Assert.Equal("no battles", words.Counted(0, "WIKI_N_BATTLES", "battle", "battles", none: true));
		Assert.Equal("once", words.Times(1));
		Assert.Equal("three times", words.Times(3));
		Assert.Equal("an", words.A("American"));
		Assert.Equal("a", words.A("German"));
		Assert.Equal("It was shattered at Warszawa on 3 September 1939.", CWikiUnitPage.End(words, EUnitRemoval.Shattered, "Warszawa", "3 September 1939"));
		Assert.Equal("It was merged into another unit on 3 September 1939.", CWikiUnitPage.End(words, EUnitRemoval.Merged, "", "3 September 1939"));
		Assert.Equal("army group", CWikiUnitPage.KindName(words, EUnitKind.ArmyGroup));
	}

	[Fact]
	public void A_country_has_its_government_and_wars_and_the_main_page_lists_every_country()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CCountry germany = state.Country(Ger)!;
		var leader = new CMinister(1, "Erster Minister") { Ideology = "national_socialist" };
		germany.Ministers[1] = leader;
		germany.Government["head_of_state"] = leader;

		CWikiPage country = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"))!;
		Assert.Contains(country.Infobox, row => row.Label == "Head of state"
			&& row.Value!.Single().Link!.Value.Equals(new CWikiAddress(EWikiKind.Minister, "GER-1")));
		CWikiSection wars = country.Sections.Single(s => s.Heading == "Wars");
		Assert.Equal("Germany has fought in one war, losing 400 men in its battles on land.", Says(wars.Blocks[0].Paragraph!));
		Assert.Equal("Fall Weiss", wars.Blocks[1].Table!.Rows[0].Cells[0][0].Text);
		Assert.DoesNotContain(country.Statistics, s => s.Heading == "Casualties by war");

		CWikiPage minister = wiki.Page(state, new CWikiAddress(EWikiKind.Minister, "GER-1"))!;
		Assert.Equal("Erster Minister", minister.Title);
		Assert.Equal("Erster Minister (national_socialist) has been Germany's head_of_state since the start of the game.", Says(minister.Lead));
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Minister, "GER-9")));

		CWikiPage countries = wiki.Page(state, CWikiAddress.Parse("wiki://countries")!.Value, "GER")!;
		CWikiTable table = countries.Sections.Single().Blocks.Single().Table!;
		Assert.Equal(new[] { "Germany", "Poland" }, table.Keys.Select(k => (string)k[0]).OrderBy(n => n));
		CWikiPage main = wiki.Page(state, CWikiAddress.Main, "GER")!;
		Assert.Contains(main.Sections.SelectMany(x => x.Blocks).SelectMany(b => b.Paragraph ?? new()), run => run.Link is { Kind: EWikiKind.Countries });
		Assert.True(main.SplitAt > 0);
	}

	[Fact]
	public void Search_finds_every_word_typed_whatever_its_accents()
	{
		Assert.Equal("lodz", CWiki.Fold("Łódź"));
		Assert.Equal("koln", CWiki.Fold("KÖLN"));
		// Plain ASCII is lower-cased alone; ß, Æ, Œ and the like are spelt out.
		Assert.Equal("1. panzer-division (\"gross\") #12", CWiki.Fold("1. Panzer-Division (\"GROSS\") #12"));
		Assert.Equal("strasse aegir oeuvre oslo", CWiki.Fold("Straße Ægir Œuvre Øslo"));
		Assert.Equal("", CWiki.Fold(""));
		(CGameState state, CWiki wiki) = Mlawa();
		Assert.Contains(wiki.Search(state, "battle MLAWA"), f => f.Address.Equals(new CWikiAddress(EWikiKind.Battle, "1")));
		Assert.Contains(wiki.Search(state, "mlawa"), f => f.Address.Equals(new CWikiAddress(EWikiKind.Province, "1")));
		Assert.Empty(wiki.Search(state, "battle warszawa"));
	}

	/// <summary>A mod's window pages as the Wiki asks for them: listed, never gathered nor drawn here.</summary>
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

	/// <summary>A mod's articles: one of its own, in the country tab's category, and one adding to every country's page.</summary>
	private sealed class CModWikiStandIn : OpenHOI3.Content.Windows.IModWiki
	{
		public IReadOnlyList<OpenHOI3.Content.Windows.CModWikiEntry> Entries { get; } = new[]
		{
			new OpenHOI3.Content.Windows.CModWikiEntry("help/fuel", "BICE_WIKI_FUEL", "BICE_GROUP_COUNTRY", 10, ""),
			new OpenHOI3.Content.Windows.CModWikiEntry("country_fuel", "", "", 0, "country"),
		};

		public OpenHOI3.Content.Windows.CModWikiContent? Build(CGameState state, OpenHOI3.Content.Windows.CModWikiEntry entry, string player, string id)
		{
			var content = new OpenHOI3.Content.Windows.CModWikiContent();
			if (entry.IsArticle)
			{
				content.Lead = "Fuel moves [[wiki://country/GER]]'s tanks; see [[wiki://nothing/1|nowhere]].";
				content.Infobox.Add(("Kind", "Help"));
				var section = new OpenHOI3.Content.Windows.CModWikiSection { Heading = "Stocks" };
				section.Columns.AddRange(new[] { "Country", "Fuel" });
				section.Rows.Add(new List<string> { "[[wiki://country/POL]]", "1,200" });
				content.Sections.Add(section);
			}
			else
			{
				content.Sections.Add(new OpenHOI3.Content.Windows.CModWikiSection { Heading = "Fuel of " + id, Statistics = true });
			}
			return content;
		}
	}

	[Fact]
	public void Mods_add_their_window_pages_their_articles_and_sections_to_the_wikis_own_pages()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		wiki.ModPages = () => new CModPagesStandIn();
		wiki.ModWiki = () => new CModWikiStandIn();

		// The index: the country tab holds its window page and the article of its category; the inspector its page.
		CWikiPage index = wiki.Page(state, CWikiAddress.Parse("wiki://pages")!.Value, "GER")!;
		Assert.Equal(new[] { "BICE_GROUP_COUNTRY", "BICE_GROUP_INSPECTOR" }, index.Sections.Select(x => x.Heading));
		Assert.Equal(new[] { "BICE_WIN_CONVERSION", "BICE_WIKI_FUEL" },
			index.Sections[0].Blocks.Single().Table!.Rows.Select(row => row.Cells[0].Single(x => x.Link is not null).Text));
		Assert.Single(wiki.Page(state, new CWikiAddress(EWikiKind.Pages, "BICE_GROUP_INSPECTOR"), "GER")!.Sections);

		// A window page is a page of the Wiki's drawn by its own Lua.
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Page, "country_info/conversion"), "GER")!;
		Assert.Equal("country_info/conversion", page.ModPage!.Name);
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Page, "nothing"), "GER"));

		// An article: its links made links, an address that names nothing its words alone; a table of a figure column.
		CWikiPage article = wiki.Page(state, new CWikiAddress(EWikiKind.Article, "help/fuel"), "GER")!;
		Assert.Equal("Fuel moves Germany's tanks; see nowhere.", Says(article.Lead));
		Assert.Equal(new CWikiAddress(EWikiKind.Country, "GER"), article.Lead[1].Link);
		Assert.Null(article.Lead.Single(x => x.Text == "nowhere").Link);
		CWikiTable stocks = article.Sections.Single().Blocks.Single().Table!;
		Assert.Equal(new[] { false, true }, stocks.Columns.Select(c => c.Figure));
		Assert.Equal("Poland", stocks.Rows[0].Cells[0][0].Text);

		// A section added to a country's page, in its statistics where the article said so.
		CWikiPage country = wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"), "GER")!;
		Assert.Contains(country.Statistics, x => x.Heading == "Fuel of GER");
		Assert.DoesNotContain(wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"), "GER")!.Statistics, x => x.Heading.StartsWith("Fuel", StringComparison.Ordinal));

		// The main page's box, and search.
		Assert.Contains(wiki.Page(state, CWikiAddress.Main, "GER")!.Sections, x => x.Heading == "From the mods");
		Assert.Contains(wiki.Search(state, "conversion"), f => f.Address.Equals(new CWikiAddress(EWikiKind.Page, "country_info/conversion")));
	}

	[Fact]
	public void A_battle_still_being_fought_has_its_sides_and_its_war_from_the_game()
	{
		// The record writes an engagement's countries and war as it ends: until then the Wiki reads them from the game.
		(CGameState state, CWiki wiki) = Mlawa(ended: false);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Battle, "1"), "GER")!;
		// The campaign it is part of, linked, before its war.
		Assert.Contains("has been fought at Mlawa since 1 September 1939, between Germany and Poland, part of the Polish campaign of the Fall Weiss.", Says(page.Lead));
		Assert.Contains(page.Lead, run => run.Text == "Polish campaign" && run.Link is { Kind: EWikiKind.Campaign });
		Assert.Contains(page.Infobox, row => row.Label == "Result" && Says(row.Value!) == "Ongoing");
		Assert.Equal(new[] { "German", "Polish" }, page.Statistics.Single(x => x.Heading == "Order of battle").Blocks.Select(b => b.Subheading));
		// Its war counts it, with what it has cost so far.
		CWikiPage war = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"), "GER")!;
		Assert.Contains("So far it has seen one battle on land.", Says(war.Lead));
		Assert.Contains(war.Infobox, row => row.Left is not null && Says(row.Left).StartsWith("400 men", StringComparison.Ordinal));
		// The main page features no battle without an end.
		Assert.DoesNotContain(wiki.Page(state, CWikiAddress.Main, "GER")!.Sections, x => x.Heading == "From today's featured battle");
	}
}
