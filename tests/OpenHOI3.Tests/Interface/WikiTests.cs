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

	/// <summary>A German division's attack on a Polish one at Mlawa, the record told it from the start, and the battle won.</summary>
	private static (CGameState State, CWiki Wiki) Mlawa()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			});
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
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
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
		Assert.Contains("German forces attacked the Polish positions and carried them.", Body(page));
		Assert.Contains("400 men", string.Concat(page.Statistics.Single(s => s.Heading == "Engagements").Blocks[0].Table!.Rows[0].Cells[3].Select(x => x.Text)));
		CWikiSection order = page.Statistics.Single(s => s.Heading == "Order of battle");
		Assert.Equal(new[] { "German", "Polish" }, order.Blocks.Select(b => b.Subheading));
		Assert.Equal("1. Infanterie-Division", order.Blocks[0].Table!.Rows[0].Cells[0][0].Text);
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
		Assert.Contains("one war, one battle, no commanders, two units and two countries", body);
		Assert.Contains("You play Germany.", body);
		Assert.Contains("The Battle of Mlawa, fought 1 September 1939 between Germany and Poland, was the bloodiest battle of the playthrough: 1,300 men were lost", body);
		// A game watched with nobody played: no "You play", no country of the player's in the box.
		CWikiPage watched = wiki.Page(state, CWikiAddress.Main, "")!;
		Assert.DoesNotContain("You play", Body(watched));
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
		CWikiTable table = list.Sections.Single().Blocks.Single().Table!;
		Assert.True(table.Sortable);
		Assert.Equal(table.Rows.Count, table.Keys.Count);
		Assert.Equal(table.Columns.Count, table.Keys[0].Length);
		Assert.Equal("Battle of Mlawa", table.Keys[0][0]);
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Battles, "war-9")));
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Campaign, "1")));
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
		Assert.Contains("Germany fought in one war, losing 400 men in its battles on land", Says(wars.Blocks[0].Paragraph!));
		Assert.Equal("Fall Weiss", wars.Blocks[1].Table!.Rows[0].Cells[0][0].Text);
		Assert.Contains(country.Statistics, s => s.Heading == "Casualties by war");

		CWikiPage minister = wiki.Page(state, new CWikiAddress(EWikiKind.Minister, "GER-1"))!;
		Assert.Equal("Erster Minister", minister.Title);
		Assert.Contains("has been its head_of_state since", Says(minister.Lead));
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
		(CGameState state, CWiki wiki) = Mlawa();
		Assert.Contains(wiki.Search(state, "battle MLAWA"), f => f.Address.Equals(new CWikiAddress(EWikiKind.Battle, "1")));
		Assert.Contains(wiki.Search(state, "mlawa"), f => f.Address.Equals(new CWikiAddress(EWikiKind.Province, "1")));
		Assert.Empty(wiki.Search(state, "battle warszawa"));
	}
}
