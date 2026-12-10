using System;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Stories;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// What the record keeps for the pages, so that a war's pages do not walk every battle again for each of its engagements
/// (<see cref="CWikiRecord.CampCountries"/>, <see cref="CWikiRecord.EngagementsOfWar"/>), and its indexes made ahead of the
/// pages (<see cref="CWiki.Warm"/>; <c>docs/mechanics/wiki.md</c>, section 5): each list handed out the caller's own, and
/// the same said made warm or not.
/// </summary>
public class WikiRecordWarmTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Svk = new("SVK");

	private static long At(int month, int day) => (long)new CDate(1939, month, day).DayNumber * CGameState.HoursPerDay;

	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1939, 8, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Kutno", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(3, "Radom", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
				new CCountry { Tag = Svk, Name = "Slovakia", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("Fall Weiss", new CDate(1939, 9, 1));
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.Start(state);
		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), svk = Of("SVK");
		Row("war_started", At(9, 1), 1, ger, pol);
		Row("war_side", At(9, 1), 1, ger, 1, 1);
		Row("war_side", At(9, 1), 1, pol, 0, 1);
		Row("war_side", At(9, 3), 1, svk, 1, 1);
		// At Kutno, Germany attacks; two days on, Poland strikes back at Germany and Slovakia: one battle, the second
		// engagement's attackers the first's defenders.
		Row("battle_started", At(9, 10), 101, (int)ECombatKind.Land, 2, 30_000, 20_000, 0, 0, 0, 0, 0, 0, 0, 0);
		Row("battle_country", At(9, 11), 101, ger, 1);
		Row("battle_country", At(9, 11), 101, pol, 2);
		Row("battle_ended", At(9, 11), 101, (int)ECombatKind.Land, 2, 0, 0, 1, 0, 0, 1);
		Row("battle_started", At(9, 12), 102, (int)ECombatKind.Land, 2, 10_000, 40_000, 0, 0, 0, 0, 0, 0, 0, 0);
		Row("battle_country", At(9, 13), 102, pol, 1);
		Row("battle_country", At(9, 13), 102, ger, 2);
		Row("battle_country", At(9, 13), 102, svk, 2);
		Row("battle_ended", At(9, 13), 102, (int)ECombatKind.Land, 2, 0, 0, 2, 0, 0, 1);
		// At Radom, a battle of its own, begun before the second at Kutno ended.
		Row("battle_started", At(9, 12), 103, (int)ECombatKind.Land, 3, 30_000, 20_000, 0, 0, 0, 0, 0, 0, 0, 0);
		Row("battle_country", At(9, 14), 103, ger, 1);
		Row("battle_country", At(9, 14), 103, pol, 2);
		Row("battle_ended", At(9, 14), 103, (int)ECombatKind.Land, 3, 0, 0, 1, 0, 0, 1);
		state.SetClock(At(11, 1));
		return state;
	}

	[Fact]
	public void A_battles_camps_are_kept_and_each_caller_has_a_list_of_its_own()
	{
		var r = new CWikiRecord(Game(), new CWikiWords(key => key));

		Assert.Equal(101, r.BattleOf(102));
		Assert.Equal(1, r.Camp(102, 2));
		Assert.Equal(2, r.Camp(102, 1));
		Assert.Equal(new[] { "GER", "SVK" }, r.CampCountries(101, 1));
		Assert.Equal(new[] { "POL" }, r.CampCountries(101, 2));
		r.CampCountries(101, 1).Clear();
		r.CampCountries(101, 2).Add("ITA");
		Assert.Equal(new[] { "GER", "SVK" }, r.CampCountries(101, 1));
		Assert.Equal(new[] { "POL" }, r.CampCountries(101, 2));

		Assert.Equal(new[] { 101, 102, 103 }, r.EngagementsOfWar(1));
		r.EngagementsOfWar(1).Clear();
		Assert.Equal(new[] { 101, 102, 103 }, r.EngagementsOfWar(1));
		Assert.Empty(r.EngagementsOfWar(2));
	}

	[Fact]
	public void The_record_warmed_ahead_of_the_pages_says_what_it_says_cold_and_is_warmed_again_as_it_grows()
	{
		CGameState state = Game();
		var cold = new CWiki(key => key) { Rotation = null };
		var warm = new CWiki(key => key) { Rotation = null };
		Assert.True(warm.WarmWanted(state));
		int steps = 0;
		while (warm.WarmWanted(state) && steps < 100)
		{
			warm.Warm(state);
			steps++;
		}
		Assert.False(warm.WarmWanted(state));
		// The battles; the record book's commanders, units and countries; the roads; a step for each of the stories'
		// patterns; then the categories and the fallen; then the search's index.
		Assert.Equal(5 + CWikiStories.Patterns.Count + 2, steps);

		foreach (string text in new[] { "wiki://main", "wiki://battle/101", "wiki://war/1", "wiki://country/GER", "wiki://lists" })
		{
			CWikiAddress address = CWikiAddress.Parse(text)!.Value;
			CWikiPage? a = cold.Page(state, address, "GER"), b = warm.Page(state, address, "GER");
			Assert.Equal(a is null, b is null);
			if (a is not null)
			{
				Assert.Equal(Said(a), Said(b!));
			}
		}

		state.Playthrough.TableNamed("battle_started")!.Add(At(10, 1), 104, (int)ECombatKind.Land, 3, 1_000, 1_000, 0, 0, 0, 0, 0, 0, 0, 0);
		Assert.True(warm.WarmWanted(state));
	}

	[Fact]
	public void What_it_lets_go_of_as_its_window_is_shut_is_made_again_the_same()
	{
		CGameState state = Game();
		var wiki = new CWiki(key => key) { Rotation = null };
		Assert.False(wiki.HoldsRecord);
		while (wiki.WarmWanted(state))
		{
			wiki.Warm(state);
		}
		string[] texts = { "wiki://main", "wiki://battle/101", "wiki://war/1", "wiki://country/GER", "wiki://lists", "wiki://country/GER@1939-09-15" };
		var before = texts.Select(text => wiki.Page(state, CWikiAddress.Parse(text)!.Value, "GER")).ToList();
		var found = wiki.Search(state, "kutno");
		Assert.True(wiki.HoldsRecord);
		Assert.False(wiki.Outgrown(state));

		wiki.LetGo();
		Assert.False(wiki.HoldsRecord);
		Assert.True(wiki.WarmWanted(state));
		Assert.Equal(found, wiki.Search(state, "kutno"));
		for (int i = 0; i < texts.Length; i++)
		{
			CWikiPage? again = wiki.Page(state, CWikiAddress.Parse(texts[i])!.Value, "GER");
			Assert.Equal(before[i] is null, again is null);
			if (again is not null)
			{
				Assert.Equal(Said(before[i]!), Said(again));
			}
		}

		// Grown by an hour's rows, the record held is one no page reads again.
		state.Playthrough.TableNamed("battle_started")!.Add(At(10, 1), 104, (int)ECombatKind.Land, 3, 1_000, 1_000, 0, 0, 0, 0, 0, 0, 0, 0);
		Assert.True(wiki.Outgrown(state));
	}

	/// <summary>A page's words, its title and every run of its sections and infobox, links with them.</summary>
	private static string Said(CWikiPage page) => page.Title + "\n" + string.Join("\n", page.Hatnotes.Select(note => string.Concat(note.Select(Run))))
		+ "\n" + string.Join("\n", page.Infobox.Select(row =>
			string.Concat((row.Value ?? new()).Concat(row.Left ?? new()).Concat(row.Right ?? new()).Select(Run))))
		+ "\n" + string.Join("\n", page.Sections.SelectMany(s => s.Blocks).Where(b => b.Paragraph is not null).Select(b => string.Concat(b.Paragraph!.Select(Run))))
		+ "\n" + string.Concat(page.Categories.Select(Run));

	private static string Run(CWikiRun run) => run.Text + (run.Link is { } link ? "|" + link : "");
}
