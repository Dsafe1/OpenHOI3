using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Stories;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The second pass on the Wiki's words (<c>docs/mechanics/wiki.md</c>): a war's commanders of the air apart from those
/// of the army and navy; a career that does not start every sentence with the name; a ship's type as the game words it;
/// a streak told in the Trivia chapter.
/// </summary>
public class WikiPlainWordsTests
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
		"bb_provence" => "Le Provence",
		"destroyer" => "Destroyers",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void The_shared_words_begin_a_sentence_name_a_side_and_count_as_one_helper_each()
	{
		var w = new CWikiWords(Localise);
		// A sentence's first word a capital, but a link's name keeps its own spelling, and the runs given left as they were.
		var runs = new List<CWikiRun> { CWikiRun.Plain(""), new("von Manstein", new CWikiAddress(EWikiKind.Leader, "1")), CWikiRun.Plain(" fought") };
		Assert.Equal("von Manstein fought", Says(CWikiLinks.Capitalised(runs)));
		var the = new List<CWikiRun> { CWikiRun.Plain("the "), new("Netherlands", new CWikiAddress(EWikiKind.Country, "HOL")) };
		Assert.Equal("The Netherlands", Says(CWikiLinks.Capitalised(the)));
		Assert.Equal("the Netherlands", Says(the));
		// A side by its countries' words, each once and none empty; three or more "and allied".
		Assert.Equal("German", w.Side(new[] { "German", "German", "" }));
		Assert.Equal("German and Polish", w.Side(new[] { "German", "Polish" }));
		Assert.Equal("German and allied", w.Side(new[] { "German", "Polish", "Slovak" }));
		Assert.Equal("German, Polish and Slovak", w.And(new[] { "German", "Polish", "Slovak" }));
		// Counts: words from zero to nine, figures from 10, as an encyclopedia writes them; an infobox's in figures throughout.
		Assert.Equal(new[] { "no", "nine", "10", "1,204" }, new long[] { 0, 9, 10, 1204 }.Select(w.Count));
		Assert.Equal(("nine battles", "10 battles"), (w.Counted(9, "WIKI_N_BATTLES", "battle", "battles"), w.Counted(10, "WIKI_N_BATTLES", "battle", "battles")));
		Assert.Equal(new[] { "no warships sunk", "1 warship sunk", "8 warships sunk", "1,204 warships sunk" },
			new long[] { 0, 1, 8, 1204 }.Select(n => w.CountedFigure(n, "WIKI_N_WARSHIPS_SUNK", "warship sunk", "warships sunk", none: true)));
		// Ordinals: words to ten, then figures with their thousands marked.
		Assert.Equal("Third", w.Ordinal(3));
		Assert.Equal(new[] { "1st", "2nd", "3rd", "11th", "12th", "13th", "22nd", "111th", "1,339th" },
			new[] { 1, 2, 3, 11, 12, 13, 22, 111, 1339 }.Select(w.Numbered));
		Assert.Equal("1,339th", w.Ordinal(1339));
		// Tenths rounded for a share, cut for a figure that may not be overstated.
		Assert.Equal("91.7", CWikiWords.Tenths(91_650));
		Assert.Equal("1,212.4", CWikiWords.TenthsDown(1_212_499));
		// Days as a calendar counts them, and months counted from the year nought.
		Assert.Equal(9, CWikiRecord.Days(CWikiRecord.HourOf(new CDate(1939, 9, 1)), CWikiRecord.HourOf(new CDate(1939, 9, 9)) + 23));
		Assert.Equal(8, CWikiRecord.DaysBetween(CWikiRecord.HourOf(new CDate(1939, 9, 1)) + 23, CWikiRecord.HourOf(new CDate(1939, 9, 9))));
		int september = CWikiRecord.MonthOf(CWikiRecord.HourOf(new CDate(1939, 9, 17)));
		Assert.Equal(1939 * 12 + 8, september);
		Assert.Equal(CWikiRecord.HourOf(new CDate(1939, 9, 1)), CWikiRecord.MonthStart(september));
	}

	[Fact]
	public void A_ships_type_is_the_games_word_never_put_in_lower_case()
	{
		var w = new CWikiWords(Localise);
		// A mod's type named after a class, and a plural: as the game words them.
		Assert.Equal("Le Provence", CWikiGiantKillerPattern.TypeWord(w, "bb_provence"));
		Assert.Equal("Destroyers", CWikiGiantKillerPattern.TypeWord(w, "destroyer"));
		// A key the localisation lacks, as it is; none at all, "ship".
		Assert.Equal("BB_Unknown", CWikiGiantKillerPattern.TypeWord(w, "BB_Unknown"));
		Assert.Equal("ship", CWikiGiantKillerPattern.TypeWord(w, ""));
	}

	/// <summary>A story pattern of streaks, for the test: its stories trivia.</summary>
	private sealed class CStreaks : CWikiStoryPattern
	{
		public override string Key => "test-streaks";

		public override string Name(CWikiWords w) => "Streaks";

		public override string Definition(CWikiWords w) => "A run of victories.";

		public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts) => new();

		public override bool Trivia => true;
	}

	/// <summary>A story pattern told in a page's body, for the test.</summary>
	private sealed class CReturns : CWikiStoryPattern
	{
		public override string Key => "test-returns";

		public override string Name(CWikiWords w) => "Returns";

		public override string Definition(CWikiWords w) => "A return.";

		public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts) => new();
	}

	[Fact]
	public void A_streak_is_told_in_the_trivia_chapter_and_another_story_in_the_body()
	{
		CGameState state = Mlawa(airBattles: 0, out _);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var address = new CWikiAddress(EWikiKind.Unit, "4");
		var page = new CWikiPage(address, "1. Infanterie-Division");
		var run = new CWikiStory(new CStreaks(), "4", "Unbeaten run of the 1. Infanterie-Division");
		run.Telling.Add(new List<CWikiRun> { CWikiRun.Plain("It has won every battle.") });
		run.Subjects.Add(address);
		var back = new CWikiStory(new CReturns(), "4", "Return of the 1. Infanterie-Division");
		back.Telling.Add(new List<CWikiRun> { CWikiRun.Plain("It came back.") });
		back.Subjects.Add(address);
		CWikiStoryBoxes.AddTo(r, page, new[] { run, back }, CWikiAccess.Open(r.State, r));
		Assert.Equal(new[] { "Return of the 1. Infanterie-Division" }, page.Sections.Select(s => s.Heading));
		Assert.Equal(new[] { "Unbeaten run of the 1. Infanterie-Division" }, page.Trivia.Select(s => s.Heading));
	}

	[Fact]
	public void A_wars_commanders_of_the_army_and_navy_are_tabled_apart_from_those_of_the_air()
	{
		CGameState state = Mlawa(airBattles: 4, out _);
		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiSection section = page.Sections.Single(s => s.Heading == "Commanders");
		var tables = section.Blocks.Where(b => b.Table is not null).Select(b => b.Table!).ToList();
		Assert.Equal(2, tables.Count);
		// The army's who led one battle stands in the first table, though the airman led four.
		Assert.Equal(new[] { "Kluge", "Kutrzeba" }, tables[0].Rows.Select(row => Says(row.Cells[0])));
		Assert.Equal("1–0", Says(tables[0].Rows[0].Cells[4]));
		// The airmen below, under their own heading, with no record of won and lost.
		Assert.Contains(section.Blocks, b => b.Subheading == "In the air");
		Assert.Equal(new[] { "Kesselring", "Pawlikowski" }, tables[1].Rows.Select(row => Says(row.Cells[0])));
		Assert.Equal("4", Says(tables[1].Rows[0].Cells[2]));
		Assert.Equal(3, tables[1].Columns.Count);
	}

	/// <summary>A German division beating a Polish one at Mlawa once, and a German wing meeting a Polish one in the air.</summary>
	private static CGameState Mlawa(int airBattles, out CWar war)
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		CLeader Leader(int id, string name, CCountryTag country, ELeaderType type)
		{
			var leader = new CLeader(id) { Name = name, Country = country, Type = type, Rank = 1, Skill = 3, MaxSkill = 9 };
			state.Leaders[id] = leader;
			state.Country(country)!.ActiveLeaders.Add(leader);
			return leader;
		}
		CUnit Unit(CCountryTag owner, int id, EUnitKind kind, string type, EUnitBranch branch, string name, CLeader leader)
		{
			var unit = new CUnit(kind, owner) { Id = id, Location = 1, Name = name, Leader = leader };
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType(type, branch)) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Unit(Ger, 4, EUnitKind.Division, "infantry_brigade", EUnitBranch.Land, "1. Infanterie-Division", Leader(104, "Kluge", Ger, ELeaderType.Land));
		CUnit polish = Unit(Pol, 5, EUnitKind.Division, "infantry_brigade", EUnitBranch.Land, "8 Dywizja Piechoty", Leader(105, "Kutrzeba", Pol, ELeaderType.Land));
		CUnit wing = Unit(Ger, 6, EUnitKind.Air, "interceptor", EUnitBranch.Air, "JG 1", Leader(106, "Kesselring", Ger, ELeaderType.Air));
		CUnit polishWing = Unit(Pol, 7, EUnitKind.Air, "interceptor", EUnitBranch.Air, "Brygada Poscigowa", Leader(107, "Pawlikowski", Pol, ELeaderType.Air));
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		for (int i = 0; i <= airBattles; i++)
		{
			bool land = i == 0;
			state.SetClock(start + i * 720 + 1);
			var battle = new CCombat(1, land ? ECombatKind.Land : ECombatKind.Air);
			battle.Attacker.Add(land ? german : wing);
			battle.Defender.Add(land ? polish : polishWing);
			state.Combats.Add(battle);
			if (land)
			{
				CStrengthTrace.Lost(state, polish.SubUnits[0], 1_000, ELossCause.Combat, battle);
			}
			state.SetClock(start + i * 720 + 12);
			battle.IsConcluded = true;
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}
		return state;
	}
}
