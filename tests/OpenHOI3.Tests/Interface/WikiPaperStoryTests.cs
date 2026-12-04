using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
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
/// The papers' stories (<c>docs/mechanics/wiki.md</c>, section 4.2), each kind from the record's own rows: a war begun, a
/// country entering one, a peace and another end of a war, a surrender, an annexation, a puppet made, a country joining an
/// alliance, an encirclement formed and one ended, a battle, ships sunk - a capital ship by its unit file's flag, not its
/// key - and convoys raided; and a neutral paper that prints the week.
/// </summary>
public class WikiPaperStoryTests
{
	private static readonly string[] Tags = { "GER", "POL", "ENG", "ITA", "SOV", "CZE", "SLO", "DEN", "HUN", "FIN", "SWE" };

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ENG" => "United Kingdom",
		"ITA" => "Italy",
		"SOV" => "Soviet Union",
		"CZE" => "Czechoslovakia",
		"SLO" => "Slovakia",
		"DEN" => "Denmark",
		"HUN" => "Hungary",
		"FIN" => "Finland",
		"SWE" => "Sweden",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"ENG_ADJ" => "British",
		"BATTLE_OF" => "Battle of",
		"heavy_cruiser" => "Heavy Cruiser",
		"destroyer" => "Destroyer",
		"BB_Giulio_Cesare" => "RM Giulio Cesare",
		"submarine" => "Submarines",
		"destroyer_actual" => "Destroyer",
		_ => key,
	};

	private static long Hour(int day, int hour = 0) => (long)new CDate(1939, 9, day).DayNumber * CGameState.HoursPerDay + hour;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// The week of the issue of 10 September 1939 (4-10 September), each story of a kind of its own: the record's rows for
	/// three wars - Germany's with Poland begun on the 4th and entered by the United Kingdom on the 5th, Italy's ended by a
	/// peace and Finland's by a release on the 8th - Denmark's surrender, Czechoslovakia annexed and Slovakia made a puppet,
	/// Hungary joining the Axis, a Polish pocket formed at Mlawa and another destroyed at Kutno, the land battle of Mlawa won
	/// by Germany and the province taken, a German heavy cruiser sunk off Danzig - a type whose unit file marks it a capital
	/// ship, though its key holds none of the words that once decided it - and a British destroyer sunk in another battle,
	/// and a raid on a British convoy. The record begins on 1 September and the game is read on 1 October, past every
	/// battle's lull.
	/// </summary>
	private static CGameState Week()
	{
		var heavy = new CSubUnitType("heavy_cruiser", EUnitBranch.Naval);
		heavy.Flags["capital"] = true;
		var destroyer = new CSubUnitType("destroyer", EUnitBranch.Naval);
		destroyer.Flags["capital"] = false;
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false), new CProvince(2, "Kutno", isSea: false),
				new CProvince(3, "Danzig Bay", isSea: true), new CProvince(4, "North Sea", isSea: true),
				new CProvince(5, "Stockholm", isSea: false) { Owner = new CCountryTag("SWE"), Controller = new CCountryTag("SWE") },
			},
			Tags.Select(tag => new CCountry { Tag = new CCountryTag(tag), Name = Localise(tag), DefinitionFile = "", Capital = tag == "SWE" ? 5 : 0 }).ToArray())
		{
			SubUnitTypes = new Dictionary<string, CSubUnitType>(StringComparer.OrdinalIgnoreCase) { ["heavy_cruiser"] = heavy, ["destroyer"] = destroyer },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Wars.Add(new CWar("Fall Weiss"));
		state.Wars.Add(new CWar("Italo-Soviet War"));
		state.Wars.Add(new CWar("Winter War"));
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		var rows = new List<(string Table, long Hour, int[] Figures)>();
		void Row(string table, long hour, params int[] figures) => rows.Add((table, hour, figures));
		int ger = Of("GER"), pol = Of("POL"), eng = Of("ENG");
		void Battle(int number, ECombatKind kind, int province, long from, long to, (int Country, int Side)[] sides)
		{
			Row("battle_started", from, number, (int)kind, province, 30_000, 20_000, 0, 0, 0, 0, 0, 0, 100, 100);
			foreach (var (country, side) in sides)
			{
				Row("battle_country", to, number, country, side);
			}
			Row("battle_ended", to, number, (int)kind, province, 0, 0, 1, 0, 0, 1, 0, 0, 0);
		}

		Row("war_started", Hour(4), 1, ger, pol);
		Row("war_side", Hour(5), 1, eng, 0, 1, 0, 0);
		Row("surrender", Hour(6), Of("DEN"), ger, 1, 0, 0);
		Row("annexed", Hour(7), Of("CZE"), ger);
		Row("overlord", Hour(7), Of("SLO"), 0, ger);
		Row("war_ended", Hour(8), 2, (int)ESettlement.Peace, Of("ITA"), Of("SOV"));
		Row("war_ended", Hour(8, 1), 3, (int)ESettlement.Release, Of("FIN"), Of("SOV"));
		Row("faction", Hour(9), Of("HUN"), 0, Of("axis"));
		Row("pocket_started", Hour(5), 1, pol, ger, 1, 1, 1, 2, 20_000, 0, (int)Hour(4));
		Row("pocket_started", Hour(5, 1), 2, pol, ger, 1, 2, 1, 3, 30_000, 0, (int)Hour(4));
		Row("pocket_ended", Hour(9), 2, (int)EPocketEnd.Destroyed, 1, 3, 30_000);
		Battle(11, ECombatKind.Land, 1, Hour(4), Hour(5), new[] { (ger, 1), (pol, 2) });
		// Mlawa taken as the battle ended: it is over at once, not a week on, and told this week.
		Row("province_controller", Hour(5), 1, pol, ger);
		Battle(12, ECombatKind.Naval, 3, Hour(6), Hour(6, 4), new[] { (eng, 1), (ger, 2) });
		Battle(13, ECombatKind.Naval, 4, Hour(7), Hour(7, 4), new[] { (ger, 1), (eng, 2) });
		Row("brigade_created", Hour(4), 900, 90, ger, Of("heavy_cruiser"), Of("Blücher"));
		Row("brigade_created", Hour(4), 901, 91, eng, Of("destroyer"), Of("HMS Glowworm"));
		Row("ship_sunk", Hour(6, 4), 900, ger, Of("heavy_cruiser"), 0, 12);
		Row("ship_sunk", Hour(7, 4), 901, eng, Of("destroyer"), 0, 13);
		Row("convoy_raid", Hour(8), 50, ger, eng, 4, (int)Hour(8), (int)Hour(8), 2, 1, 5, 3, 0, 0, 1);
		// Romania, of 20 IC that month, and Bulgaria sign a non-aggression pact; and two small countries their own, no news.
		var month = new int[25];
		month[0] = Of("ROM");
		month[1] = 20;
		Row("country_month", Hour(1), month);
		Row("pact", Hour(9, 2), Of("BUL"), Of("ROM"), (int)EPact.NonAggression, 1, (int)Hour(9, 2));
		Row("pact", Hour(9, 3), Of("ALB"), Of("BUL"), (int)EPact.NonAggression, 1, (int)Hour(9, 3));

		foreach (var row in rows.OrderBy(r => r.Hour))
		{
			record.TableNamed(row.Table)!.Add(row.Hour, row.Figures);
		}
		state.SetClock((long)new CDate(1939, 10, 1).DayNumber * CGameState.HoursPerDay);
		return state;
	}

	private static List<CWikiPaperStory> Stories(CGameState state) =>
		CWikiPaperDesk.Gather(new CWikiRecord(state, new CWikiWords(Localise)), Hour(4), Hour(11));

	[Fact]
	public void Each_kind_of_story_is_gathered_from_the_records_rows()
	{
		var kinds = Stories(Week()).Select(s => s.Kind).Distinct().OrderBy(k => k).ToList();
		Assert.Equal(Enum.GetValues<EWikiPaperStory>().OrderBy(k => k), kinds);
	}

	[Fact]
	public void Each_story_names_its_sides()
	{
		var stories = Stories(Week());
		CWikiPaperStory Of(EWikiPaperStory kind) => stories.Single(s => s.Kind == kind);
		Assert.Equal(new[] { "GER", "POL" }, Of(EWikiPaperStory.WarBegun).Concerns);
		Assert.Equal(new[] { "ENG" }, Of(EWikiPaperStory.WarJoined).Concerns);
		Assert.Equal(new[] { "ITA", "SOV" }, Of(EWikiPaperStory.Peace).Concerns);
		Assert.Equal(new[] { "FIN", "SOV" }, Of(EWikiPaperStory.WarOver).Concerns);
		Assert.Equal(new[] { "DEN" }, Of(EWikiPaperStory.Surrender).Losers);
		Assert.Equal(new[] { "GER" }, Of(EWikiPaperStory.Surrender).Winners);
		Assert.Equal(new[] { "CZE" }, Of(EWikiPaperStory.Annexed).Losers);
		Assert.Equal(new[] { "SLO" }, Of(EWikiPaperStory.Puppet).Losers);
		Assert.Equal(new[] { "HUN" }, Of(EWikiPaperStory.Alliance).Concerns);
		Assert.Equal(1, Of(EWikiPaperStory.PocketFormed).Id);
		Assert.Equal(2, Of(EWikiPaperStory.PocketEnded).Id);
		Assert.Equal(new[] { "GER" }, Of(EWikiPaperStory.Battle).Winners);
		Assert.Equal(new[] { "GER" }, Of(EWikiPaperStory.Convoys).Winners);
		Assert.Equal(new[] { "ENG" }, Of(EWikiPaperStory.Convoys).Losers);
		Assert.Equal(3, Of(EWikiPaperStory.Convoys).Size);
	}

	[Fact]
	public void A_capital_ship_is_the_unit_files_not_a_word_in_its_key()
	{
		CGameState state = Week();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.True(CWikiPaperDesk.IsCapitalShip(r, "heavy_cruiser"));
		Assert.False(CWikiPaperDesk.IsCapitalShip(r, "destroyer"));
		// A key that holds the word but no type the game knows is none.
		Assert.False(CWikiPaperDesk.IsCapitalShip(r, "battleship"));
		var ships = Stories(state).Where(s => s.Kind == EWikiPaperStory.ShipsSunk).ToDictionary(s => r.Text(state.Playthrough.TableNamed("ship_sunk")![s.Rows[0], 1]));
		Assert.Equal(CWikiPaperDesk.CapitalShip, ships["GER"].Tier);
		Assert.Equal(CWikiPaperDesk.ShipsSunk, ships["ENG"].Tier);
	}

	[Fact]
	public void A_ships_type_goes_before_its_name_in_lower_case_only_where_it_is_the_common_noun_its_key_spells()
	{
		var r = new CWikiRecord(Week(), new CWikiWords(Localise));
		Assert.Equal("the heavy cruiser Blücher", Says(CWikiPaperWriter.TypedShip(r, 900, "heavy_cruiser", link: false, article: true)));
		Assert.Equal("heavy cruiser Blücher", Says(CWikiPaperWriter.TypedShip(r, 900, "heavy_cruiser", link: true, article: false)));
		// The key's first words are a common noun too: BlackICE's destroyer_actual, "Destroyer".
		Assert.Equal("the destroyer HMS Glowworm", Says(CWikiPaperWriter.TypedShip(r, 901, "destroyer_actual", link: false, article: true)));
		// A class's name, a plural and a key the localisation lacks: after the name as the game words them, never in lower case.
		Assert.Equal("the Blücher (RM Giulio Cesare)", Says(CWikiPaperWriter.TypedShip(r, 900, "BB_Giulio_Cesare", link: false, article: true)));
		Assert.Equal("HMS Glowworm (Submarines)", Says(CWikiPaperWriter.TypedShip(r, 901, "submarine", link: false, article: true)));
		Assert.Equal("HMS Glowworm (BB_Unknown)", Says(CWikiPaperWriter.TypedShip(r, 901, "BB_Unknown", link: true, article: true)));
		// One the record has no name for.
		Assert.Equal("a heavy cruiser", Says(CWikiPaperWriter.TypedShip(r, 999, "heavy_cruiser", link: false, article: true)));
		Assert.Equal("a ship (RM Giulio Cesare)", Says(CWikiPaperWriter.TypedShip(r, 999, "BB_Giulio_Cesare", link: false, article: true)));
	}

	[Fact]
	public void A_neutral_paper_prints_the_weeks_stories()
	{
		CGameState state = Week();
		CWikiPage paper = new CWiki(Localise).Page(state, CWikiAddress.Parse("wiki://paper/SWE/1939-09-10")!.Value)!;
		string text = string.Join("\n", paper.Sections.SelectMany(s => s.Blocks)
			.Select(b => b.Headline is { } h ? "== " + Says(h.Runs) : Says(b.Paragraph ?? b.List?.Items.SelectMany(i => i) ?? new List<CWikiRun>())));
		Assert.True(text.Contains("Blücher", StringComparison.Ordinal), text);
		Assert.Contains("Mlawa", text);
		Assert.Contains("Czechoslovakia", text);
	}
}
