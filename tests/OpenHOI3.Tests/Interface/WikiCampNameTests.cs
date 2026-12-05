using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A battle's camps named by one rule on every page (<see cref="CWikiCampName.OfBattle"/>, <c>docs/mechanics/wiki.md</c>,
/// section 4, *Battle*): at its first engagement's start, each against the other - the paper's stories and briefs as its
/// own page, never at the issue's end, and never both camps by one faction; and a name as an owner, every part of its
/// rule a key of the localisation.
/// </summary>
public class WikiCampNameTests
{
	private static readonly string[] Tags = { "GER", "POL", "ITA", "HUN", "SLO", "SWE" };

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"ITA" => "Italy",
		"HUN" => "Hungary",
		"SLO" => "Slovakia",
		"SWE" => "Sweden",
		"GER_ADJ" => "German",
		"POL_ADJ" => "Polish",
		"ITA_ADJ" => "Italian",
		"HUN_ADJ" => "Hungarian",
		"SLO_ADJ" => "Slovak",
		"axis" => "Axis",
		"axis_ADJ" => "Axis",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	private static long Hour(int day, int hour = 0) => (long)new CDate(1939, 9, day).DayNumber * CGameState.HoursPerDay + hour;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Germany, Italy and Slovakia in the Axis from the start, Hungary joining it on 9 September 1939. The battle of Mlawa,
	/// 6 September: Germany and Hungary attacking Poland, won by the attackers - Hungary not yet in the Axis. The battle of
	/// Kutno, 9 September after Hungary joined: Germany and Hungary attacking Italy and Slovakia, every one of them in the
	/// Axis, won by the attackers. Read on 1 October.
	/// </summary>
	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false), new CProvince(2, "Kutno", isSea: false),
				new CProvince(3, "Stockholm", isSea: false) { Owner = new CCountryTag("SWE"), Controller = new CCountryTag("SWE") } },
			Tags.Select(tag => new CCountry
			{
				Tag = new CCountryTag(tag), Name = Localise(tag), DefinitionFile = "", Capital = tag == "SWE" ? 3 : 0, Faction = tag is "GER" or "ITA" or "SLO" or "HUN" ? "axis" : "",
			}).ToArray());
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Wars.Add(new CWar("Fall Weiss"));
		state.Playthrough.Start(state);
		var record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		var rows = new List<(string Table, long Hour, int[] Figures)>();
		void Row(string table, long hour, params int[] figures) => rows.Add((table, hour, figures));
		void Battle(int number, int province, long from, long to, (string Country, int Side)[] sides)
		{
			Row("battle_started", from, number, (int)ECombatKind.Land, province, 30_000, 20_000, 0, 0, 0, 0, 0, 0, 100, 100);
			foreach (var (country, side) in sides)
			{
				Row("battle_country", to, number, Of(country), side);
			}
			Row("battle_ended", to, number, (int)ECombatKind.Land, province, 0, 0, 1, 0, 0, 1, 0, 0, 0);
		}
		Row("war_started", Hour(1), 1, Of("GER"), Of("POL"));
		Row("faction", Hour(9), Of("HUN"), 0, Of("axis"));
		Battle(11, 1, Hour(6), Hour(6, 6), new[] { ("GER", 1), ("HUN", 1), ("POL", 2) });
		Battle(12, 2, Hour(9, 6), Hour(9, 12), new[] { ("GER", 1), ("HUN", 1), ("ITA", 2), ("SLO", 2) });
		foreach (var row in rows.OrderBy(r => r.Hour))
		{
			record.TableNamed(row.Table)!.Add(row.Hour, row.Figures);
		}
		state.SetClock((long)new CDate(1939, 10, 1).DayNumber * CGameState.HoursPerDay);
		return state;
	}

	[Fact]
	public void A_battles_camps_are_named_as_it_began_and_never_both_by_one_faction()
	{
		CGameState state = Game();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		// Hungary joined the Axis after Mlawa began: its camp is named by its countries, not the faction it is in by the issue's end.
		(CWikiCamp one, CWikiCamp other) = CWikiCampName.OfBattle(r, 11);
		Assert.Equal(("German and Hungarian", "Polish"), (one.Adjective, other.Adjective));
		// At Kutno all four were in the Axis: neither camp is named by it.
		(one, other) = CWikiCampName.OfBattle(r, 12);
		Assert.Equal(("German and Hungarian", "Italian and Slovak"), (one.Adjective, other.Adjective));
		// A part of a camp, as a map caption names the countries that began it, against the whole of the other camp.
		(one, other) = CWikiCampName.Pair(r, new List<string> { "GER", "HUN" }, new List<string> { "ITA" }, Hour(9, 6),
			new List<string> { "GER", "HUN" }, new List<string> { "ITA", "SLO" });
		Assert.Equal(("German and Hungarian", "Italian"), (one.Adjective, other.Adjective));

		// The paper of the week both became news in, a week after each ended, closed on 17 September after Hungary joined,
		// names both as their pages do.
		CWikiPage paper = new CWiki(Localise).Page(state, CWikiAddress.Parse("wiki://paper/SWE/1939-09-17")!.Value)!;
		string text = string.Join("\n", paper.Sections.SelectMany(s => s.Blocks)
			.Select(b => b.Headline is { } h ? "== " + Says(h.Runs) : Says(b.Paragraph ?? b.List?.Items.SelectMany(i => i) ?? new List<CWikiRun>())));
		Assert.True(text.Contains("German and Hungarian", StringComparison.Ordinal), text);
		Assert.False(text.Contains("Axis troops", StringComparison.Ordinal) || text.Contains("Axis forces", StringComparison.Ordinal)
			|| text.Contains("Axis victory", StringComparison.Ordinal), text);
	}

	[Fact]
	public void A_possessive_is_the_localisations_pattern_and_which_names_take_its_second_form_its_list()
	{
		var english = new CWikiWords(key => key);
		Assert.Equal(("Germany's", "the Allies'"), (english.Possessive("Germany"), new CWikiCamp("Allied", "Allies", "the Allies", true).Possessive(english)));
		Assert.Equal("the Netherlands'", Says(english.Possessive(new List<CWikiRun> { CWikiRun.Plain("the Netherlands") })));
		// A translation words both forms and lists its own endings: none of English's.
		var other = new CWikiWords(key => key switch
		{
			"WIKI_POSSESSIVE" => "de $NAME$",
			"WIKI_POSSESSIVE_S" => "des $NAME$",
			"WIKI_POSSESSIVE_S_ENDINGS" => "ies x",
			_ => key,
		});
		Assert.Equal(("de Germany", "des the Allies", "de the Netherlands"),
			(other.Possessive("Germany"), other.Possessive("the Allies"), other.Possessive("the Netherlands")));
	}
}
