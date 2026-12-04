using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A page's card and a war's squares (<c>docs/mechanics/wiki.md</c>, section 5, <i>Cards and squares</i>): the lead's
/// first sentence the card takes, cut only where a sentence ends; its footer; and the war in squares - one a month, a
/// line a year, coloured by the provinces passed between the sides, seen by the player's side - with the figures its
/// page's infobox states.
/// </summary>
public class WikiCardTests
{
	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void The_cards_sentence_is_the_leads_first_cut_only_where_a_sentence_ends()
	{
		var lead = new List<CWikiRun>
		{
			new("War of German Aggression", Bold: true),
			CWikiRun.Plain(" began on 2 September 1939, when "),
			new("Germany", new CWikiAddress(EWikiKind.Country, "GER")),
			CWikiRun.Plain(" went to war with "),
			new("Poland", new CWikiAddress(EWikiKind.Country, "POL")),
			CWikiRun.Plain(". In all, three countries were on Germany's side."),
		};
		List<CWikiRun> sentence = CWikiCard.LeadSentence(lead);
		Assert.Equal("War of German Aggression began on 2 September 1939, when Germany went to war with Poland.", Says(sentence));
		Assert.True(sentence[0].Bold);
		Assert.NotNull(sentence[4].Link);

		// A stop inside a name - a link's, a bold run's - is no sentence's end; nor one with no capital after it.
		var named = new List<CWikiRun>
		{
			new("12. Panzer-Division", Bold: true),
			CWikiRun.Plain(" fought at "),
			new("St. Vith", new CWikiAddress(EWikiKind.Province, "9")),
			CWikiRun.Plain(" for 2.5 days. It was disbanded."),
		};
		Assert.Equal("12. Panzer-Division fought at St. Vith for 2.5 days.", Says(CWikiCard.LeadSentence(named)));

		// A lead of one sentence, or none ended, is whole.
		var one = new List<CWikiRun> { new("Berlin", Bold: true), CWikiRun.Plain(" is a province of Germany") };
		Assert.Equal("Berlin is a province of Germany", Says(CWikiCard.LeadSentence(one)));
		// A sentence ended by the next run's capital, across runs.
		var across = new List<CWikiRun> { CWikiRun.Plain("It ended."), CWikiRun.Plain(" "), new("Germany", new CWikiAddress(EWikiKind.Country, "GER")) };
		Assert.Equal("It ended.", Says(CWikiCard.LeadSentence(across)));
	}

	[Fact]
	public void The_cards_footer_is_the_address_and_the_day()
	{
		var w = new CWikiWords(k => k);
		Assert.Equal("wiki://war/5 · 1 January 1940", CWikiCard.Footer(w, new CWikiAddress(EWikiKind.War, "5"), new CDate(1940, 1, 1)));
	}

	[Fact]
	public void The_grid_is_a_line_a_year_a_square_a_month_by_its_net()
	{
		var grid = CWikiWarSquares.Grid(new[] { (1939, 11, 3), (1939, 12, 0), (1940, 1, -1), (1940, 2, 1) });
		Assert.Equal(new[] { "1939 🟩⬜", "1940 🟥🟩" }, grid);
		Assert.Empty(CWikiWarSquares.Grid(Array.Empty<(int, int, int)>()));
	}

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		_ => key,
	};

	/// <summary>
	/// <see cref="ScriptWorld"/>'s Germany at war with Poland from 1 June 1936, recorded as it is declared; in June two of
	/// Poland's provinces pass to Germany, in July none, in August one comes back to Poland and in September one passes
	/// to Germany and one back - and a province passing between Poland and a country of no side counts for neither.
	/// </summary>
	private static CGameState Fought()
	{
		CGameState state = ScriptWorld.State();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(ScriptWorld.Ger);
		war.Defenders.Add(ScriptWorld.Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		void Pass(CDate day, int province, CCountryTag from, CCountryTag to)
		{
			state.SetClock(day.DayNumber * (long)CGameState.HoursPerDay + 5);
			state.Playthrough.ControllerChanged(state, state.Province(province), from, to);
			state.Province(province).Controller = to;
		}
		Pass(new CDate(1936, 6, 10), 4, ScriptWorld.Pol, ScriptWorld.Ger);
		Pass(new CDate(1936, 6, 20), 6, ScriptWorld.Pol, ScriptWorld.Ger);
		Pass(new CDate(1936, 8, 3), 6, ScriptWorld.Ger, ScriptWorld.Pol);
		Pass(new CDate(1936, 9, 3), 6, ScriptWorld.Pol, ScriptWorld.Ger);
		Pass(new CDate(1936, 9, 4), 4, ScriptWorld.Ger, ScriptWorld.Pol);
		Pass(new CDate(1936, 9, 5), 3, ScriptWorld.Ger, ScriptWorld.Ita);
		state.SetClock(new CDate(1936, 9, 20).DayNumber * (long)CGameState.HoursPerDay);
		return state;
	}

	[Fact]
	public void A_wars_squares_are_its_months_by_the_ground_passed_seen_by_the_players_side()
	{
		CGameState state = Fought();
		var wiki = new CWiki(Localise);
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"), "GER")!;
		string[] lines = page.Squares!.Split('\n');
		Assert.Equal("Fall Weiss, in squares", lines[0]);
		Assert.Equal("1 June 1936 – present", lines[1]);
		Assert.Equal("1936 🟩⬜🟥⬜", lines[2]);
		Assert.Equal("no battles", lines[3]);
		Assert.Equal("A square a month: 🟩 more provinces passed to Germany from the other side than from it, 🟥 fewer, ⬜ as many or none.", lines[4]);

		// Seen by Poland, played: the same months the other way round.
		CWikiPage polish = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"), "POL")!;
		Assert.Equal("1936 🟥⬜🟩⬜", polish.Squares!.Split('\n')[2]);
		// In a game watched, by the side that began it.
		Assert.Equal("1936 🟩⬜🟥⬜", wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"), "")!.Squares!.Split('\n')[2]);

		// Only a war's page has them.
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Country, "GER"), "GER")!.Squares);
	}
}
