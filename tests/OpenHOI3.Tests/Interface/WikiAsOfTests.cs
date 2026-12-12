using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The Wiki on any date (<c>docs/mechanics/wiki.md</c>, section 9): an address with a day, the record cut at that day's
/// last hour, a page of a subject the record held nothing of yet, a page's history and two days compared - and a page
/// as it stands the same whether or not a past one was made before it.
/// </summary>
public class WikiAsOfTests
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
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void An_address_carries_its_day_and_writes_it_back()
	{
		var address = CWikiAddress.Parse("wiki://country/GER@1938-03-09")!.Value;
		Assert.Equal(EWikiKind.Country, address.Kind);
		Assert.Equal("GER", address.Id);
		Assert.Equal(new CDate(1938, 3, 9).DayNumber, address.AsOfDay);
		Assert.Equal("wiki://country/GER@1938-03-09", address.ToString());
		Assert.Equal("wiki://country/GER", address.Present.ToString());
		Assert.Equal(0, CWikiAddress.Parse("wiki://country/GER")!.Value.AsOfDay);
		Assert.Equal(new CDate(1939, 9, 1).DayNumber, CWikiAddress.Parse("wiki://main@1939-09-01")!.Value.AsOfDay);
		// A day that is not one is no day: the text is the address's own.
		Assert.Equal(0, CWikiAddress.Parse("wiki://country/GER@1938-13-09")!.Value.AsOfDay);
		Assert.NotEqual(address, address.Present);
	}

	[Fact]
	public void A_table_cut_at_an_hour_shows_only_the_rows_recorded_by_then()
	{
		var table = new CPlaythroughTable("test", "*unit figure");
		table.Add(10, 1, 100);
		table.Add(20, 2, 200);
		table.Add(30, 1, 300);
		table.Add(40, 1, 400);
		CPlaythroughTable cut = table.Upto(30);
		Assert.Equal(3, cut.Count);
		Assert.Equal(new[] { 0, 2 }, cut.Where(0, 1));
		Assert.Equal(new[] { 0, 2, 3 }, table.Where(0, 1));
		Assert.Equal(new[] { 1 }, cut.Where(1, 200));
		Assert.Equal(3, cut.FirstAtOrAfter(35));
		Assert.Equal(0, table.Upto(5).Count);
		Assert.Throws<InvalidOperationException>(() => cut.Add(50, 1, 1));
	}

	[Fact]
	public void Lines_compared_keep_their_common_run_and_mark_the_rest()
	{
		var ops = CWikiDiff.Lines(new[] { "a", "b", "c", "d" }, new[] { "a", "c", "x", "d", "e" });
		Assert.Equal(new[] { 0, -1, 0, 1, 0, 1 }, ops.Select(o => o.Change));
		Assert.Equal(new[] { 0, 1, 2, -1, 3, -1 }, ops.Select(o => o.A));
		Assert.Equal(new[] { 0, -1, 1, 2, 3, 4 }, ops.Select(o => o.B));
	}

	/// <summary>
	/// A war from 1 September 1939, and two engagements at Mlawa: the first on the 11th, the second on 11 October, a month
	/// apart, so two battles. The record is read on 31 October.
	/// </summary>
	private static (CGameState State, CWiki Wiki, int First, int Second) Game()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false), new(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
			new(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } };
		provinces[1].Terrain = new CTerrain("plains", false, default);
		var state = new CGameState(new CDate(1939, 9, 1), provinces,
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 2 }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = $"Division {id}" };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			var leader = new CLeader(100 + id) { Country = owner, Rank = 2, Type = ELeaderType.Land, Name = $"leader {id}", Skill = 2, Unit = unit };
			unit.Leader = leader;
			state.Leaders[leader.Id] = leader;
			return unit;
		}
		CUnit german = Division(Ger, 1), polish = Division(Pol, 2);
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		foreach (int day in new[] { 10, 40 })
		{
			state.SetClock(start + day * 24 + 1);
			var battle = new CCombat(1, ECombatKind.Land);
			battle.Attacker.Add(german);
			battle.Defender.Add(polish);
			state.Combats.Add(battle);
			state.SetClock(start + day * 24 + 6);
			CStrengthTrace.Lost(state, german.SubUnits[0], 500, ELossCause.Combat, battle);
			CStrengthTrace.Lost(state, polish.SubUnits[0], 2_000, ELossCause.Combat, battle);
			state.SetClock(start + day * 24 + 12);
			battle.IsConcluded = true;
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}
		state.SetClock(start + 60 * 24);
		CPlaythroughTable started = state.Playthrough.TableNamed("battle_started")!;
		int column = started.ColumnOf("battle");
		return (state, new CWiki(Localise), started[0, column], started[1, column]);
	}

	private static CWikiAddress On(CWikiAddress address, int month, int day) => address with { AsOfDay = new CDate(1939, month, day).DayNumber };

	[Fact]
	public void A_battle_before_it_began_did_not_exist_yet_and_after_it_reads_as_of_its_day()
	{
		(CGameState state, CWiki wiki, int first, int second) = Game();
		var battle = new CWikiAddress(EWikiKind.Battle, second.ToString());

		CWikiPage before = wiki.Page(state, On(battle, 9, 20))!;
		Assert.Equal("Not yet written", before.Kind);
		Assert.True(before.NotYet);
		Assert.StartsWith("On 20 September 1939 the record held nothing of this subject yet", Says(before.Lead));
		Assert.Contains(before.Lead, run => run.Link == battle);

		CWikiPage after = wiki.Page(state, On(battle, 10, 20))!;
		Assert.Equal(On(battle, 10, 20), after.Address);
		Assert.StartsWith("Some figures, taken from the game as it stands", Says(after.Hatnotes[0]));
		// Its header: the day, and no revision before it - the battle's only month is the current one, its revision today's.
		Assert.Equal("Revision as of 20 October 1939", Says(after.Revision!.Title));
		Assert.True(after.Revision.Title[0].Bold);
		Assert.Equal("← Older revision | Latest revision (31 October 1939) | Newer revision (31 October 1939) →", Says(after.Revision.Steps));
		Assert.Null(after.Revision.Steps[0].Link);
		Assert.Equal(battle, after.Revision.Steps[2].Link);
		Assert.Equal(battle, after.Revision.Steps[4].Link);
		// Its links lead to the pages of the same day: the war's, the countries'.
		Assert.All(after.Lead.Where(run => run.Link is { Kind: EWikiKind.War or EWikiKind.Country }), run => Assert.Equal(On(battle, 10, 20).AsOfDay, run.Link!.Value.AsOfDay));

		// The first battle was over by the 20th of September; the main page of that day counts one battle.
		CWikiPage main = wiki.Page(state, On(CWikiAddress.Main, 9, 20))!;
		Assert.Contains("one battle", Says(main.Lead));
		Assert.NotNull(wiki.Page(state, On(new CWikiAddress(EWikiKind.Battle, first.ToString()), 9, 20)));
	}

	[Fact]
	public void A_page_as_it_stands_is_the_same_after_a_past_one_was_made()
	{
		(CGameState state, CWiki wiki, _, int second) = Game();
		var pages = new[] { CWikiAddress.Main, new CWikiAddress(EWikiKind.Country, "GER"), new CWikiAddress(EWikiKind.War, "1"),
			new CWikiAddress(EWikiKind.Battle, second.ToString()) };
		string Text(CWikiAddress address) => string.Join("\n", CWikiPageText.Lines(wiki.Page(state, address)!, wiki.Words).Select(l => l.Part + ": " + l.Line));
		var now = pages.Select(Text).ToList();
		foreach (CWikiAddress page in pages)
		{
			wiki.Page(state, On(page, 9, 20));
		}
		Assert.Equal(now, pages.Select(Text).ToList());
		// A day not before today's is the page as it stands.
		Assert.Equal(now[1], Text(On(pages[1], 10, 31)));
	}

	[Fact]
	public void A_pages_history_lists_its_months_and_two_days_compare_line_by_line()
	{
		(CGameState state, CWiki wiki, _, int second) = Game();
		var battle = new CWikiAddress(EWikiKind.Battle, second.ToString());
		CWikiPage history = wiki.Page(state, CWikiHistoryPage.Address(new CWikiAddress(EWikiKind.Country, "POL")))!;
		var rows = history.Sections.Single().Blocks[0].Table!.Rows;
		Assert.Equal(new[] { "October 1939", "September 1939" }, rows.Select(r => Says(r.Cells[0])));

		CWikiPage compare = wiki.Page(state, CWikiComparePage.Address(new CDate(1939, 9, 20).DayNumber, new CDate(1939, 10, 31).DayNumber,
			new CWikiAddress(EWikiKind.Country, "POL")))!;
		var changed = compare.Sections.SelectMany(s => s.Blocks).Where(b => b.Table is not null).SelectMany(b => b.Table!.Rows)
			.SelectMany(r => r.Cells).SelectMany(c => c).Where(run => run.Change != 0).ToList();
		Assert.NotEmpty(changed);
		Assert.All(changed, run => Assert.StartsWith(run.Change < 0 ? "− " : "+ ", run.Text));
		Assert.NotNull(wiki.Page(state, CWikiHistoryPage.Address(battle)));
	}

	[Fact]
	public void A_past_page_steps_to_the_revisions_its_history_lists()
	{
		(CGameState state, CWiki wiki, _, _) = Game();
		var poland = new CWikiAddress(EWikiKind.Country, "POL");
		// Poland's history lists September, read at its last day, and October, the current month, as it stands.
		Assert.Equal(new[] { new CDate(1939, 9, 30).DayNumber, new CDate(1939, 10, 31).DayNumber },
			CWikiHistoryPage.Revisions(new CWikiRecord(state, wiki.Words), poland, wiki.Access(state, "")));

		CWikiRevision october = wiki.Page(state, On(poland, 10, 20))!.Revision!;
		Assert.Equal("← Older revision (30 September 1939) | Latest revision (31 October 1939) | Newer revision (31 October 1939) →", Says(october.Steps));
		Assert.Equal(On(poland, 9, 30), october.Steps[0].Link);
		Assert.Equal(poland, october.Steps[4].Link);

		// Before the first revision there is none older, and the newer is September's.
		CWikiRevision early = wiki.Page(state, On(poland, 9, 10))!.Revision!;
		Assert.Null(early.Steps[0].Link);
		Assert.Equal(On(poland, 9, 30), early.Steps[4].Link);
		Assert.Equal("Newer revision (30 September 1939) →", early.Steps[4].Text);
	}
}
