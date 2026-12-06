using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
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
/// The Wiki's pages of people, units and places (<c>docs/mechanics/wiki.md</c>, section 4): a commander credited with the
/// battles his division fought under a higher-ranked one, a unit's losses told and tabled alike, a province's history as a
/// timeline, and a sea battle named without a doubled article.
/// </summary>
public class WikiPeopleTests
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

	/// <summary>
	/// Two German divisions attack a Polish one at Mlawa and take it: the first led by a general of the higher rank - the
	/// one the game names as the side's leader - the second by one of the lower. And an empty fight in The Narrows.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Mlawa()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger, Points = 1 }, new CProvince(3, "The Narrows", isSea: true) },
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
		CUnit Division(CCountryTag owner, int id, string name, int leaderRank)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			var leader = new CLeader(100 + id) { Country = owner, Rank = leaderRank, Type = ELeaderType.Land, Name = $"leader {id}", Skill = 2, Unit = unit };
			unit.Leader = leader;
			state.Leaders[leader.Id] = leader;
			return unit;
		}
		CUnit first = Division(Ger, 1, "1. Infanterie-Division", 2), second = Division(Ger, 2, "2. Infanterie-Division", 1);
		CUnit polish = Division(Pol, 3, "8 Dywizja Piechoty", 1);
		state.Playthrough.Start(state);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(first);
		battle.Attacker.Add(second);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, first.SubUnits[0], 4_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, second.SubUnits[0], 10, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, polish.SubUnits[0], 9_000, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Playthrough.ControllerChanged(state, state.Province(1), Pol, Ger);
		var sea = new CCombat(3, ECombatKind.Naval);
		sea.IsConcluded = true;
		state.Playthrough.BattleEnded(state, sea);
		return (state, new CWiki(Localise));
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Info(CWikiPage page, string label) => Says(page.Infobox.Single(row => row.Label == label).Value!);

	[Fact]
	public void A_general_whose_division_fought_under_a_higher_ranked_one_has_the_battle_on_his_page()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		// The game names the higher-ranked general as the side's leader; the other is found by his division's rows.
		CWikiPage named = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "101"))!;
		CWikiPage under = wiki.Page(state, new CWikiAddress(EWikiKind.Leader, "102"))!;
		foreach (CWikiPage page in new[] { named, under })
		{
			Assert.Contains("has fought one battle, and won it.", Says(page.Lead));
			Assert.Equal("one battle: 1 won, 0 lost", Info(page, "Record"));
			CWikiTable battles = page.Sections.Single(s => s.Heading == "Battles").Blocks.Single().Table!;
			Assert.Equal(new[] { "Battle", "Dates", "Side", "Engagements", "Result" }, battles.Columns.Select(c => c.Header));
			Assert.Equal(new[] { "Battle of Mlawa", "1 Sep 1939", "Attacking", "1", "Victory" }, battles.Rows.Single().Cells.Select(Says));
			Assert.Equal(15, battles.Cap);
		}
		// A command held from the start is told so, an item of the career's list.
		Assert.Equal("Commanded the 2. Infanterie-Division at the start", Says(Assert.Single(under.Sections.Single(s => s.Heading == "Career").Blocks.Single().List!.Items)));
		Assert.Equal("2. Infanterie-Division", Info(under, "Command"));
	}

	[Fact]
	public void A_divisions_losses_are_the_same_in_its_lead_its_battles_and_its_losses_by_cause()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "1"))!;
		Assert.Contains("It fought in one battle, losing 400 men in it.", Says(page.Lead));
		Assert.DoesNotContain(page.Infobox, row => row.Label == "Fate");
		Assert.Equal("Since the start", Info(page, "Active"));
		CWikiTable battles = page.Sections.Single(s => s.Heading == "Battles").Blocks.Single().Table!;
		Assert.Equal(new[] { "Battle", "Dates", "Side", "Result", "Men lost" }, battles.Columns.Select(c => c.Header));
		Assert.True(battles.Rows[^1].Total);
		Assert.Equal("400", Says(battles.Rows[^1].Cells[^1]));
		Assert.Equal(battles.Rows.Count, battles.Keys.Count);
		// The month's rows are not written yet; what was lost in battle is the battles' own sum all the same.
		CWikiSection stat = page.Statistics.Single(s => s.Heading == "Strength and losses");
		CWikiTable causes = stat.Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal("400", Says(causes.Rows.Single(row => Says(row.Cells[0]) == "In battle").Cells[1]));

		// Ten strength is one man: "one man", not "1 men"; a battle that cost nothing is a dash.
		CWikiPage second = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "2"))!;
		Assert.Contains("It fought in one battle, losing one man in it.", Says(second.Lead));
	}

	[Fact]
	public void A_provinces_history_is_a_timeline_by_year_and_a_sea_battle_takes_one_article()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage mlawa = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "1"))!;
		// The timeline first under the record's years, its owners a subsection after it.
		CWikiSection history = mlawa.Sections.Single(s => s.Heading == "History (1939)");
		CWikiFold year = history.Blocks.Single(b => b.Fold is not null).Fold!;
		Assert.Same(year, history.Blocks[0].Fold);
		Assert.Equal("Owners", history.Blocks[1].Subheading);
		Assert.Equal("1939", year.Label);
		Assert.True(year.Open);
		CWikiEntry entry = year.Blocks.Single().Timeline!.Entries.Single();
		Assert.Equal("1 September", entry.When);
		Assert.Equal("Passed from Poland to Germany", Says(entry.Runs));
		Assert.Equal(new[] { "Battle", "Dates", "Attackers", "Defenders", "Victor", "Men lost" },
			mlawa.Sections.Single(s => s.Heading == "Battles").Blocks.Single().Table!.Columns.Select(c => c.Header));

		CWikiPage berlin = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "2"))!;
		Assert.Equal("Berlin is a province of Germany, worth one victory point. No battles were fought there, and it never changed hands.", Says(berlin.Lead));
		Assert.DoesNotContain(berlin.Infobox, row => row.Label == "Battles");

		CWikiPage narrows = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "3"))!;
		Assert.Equal("Sea zone", narrows.Kind);
		Assert.Equal("Battle of The Narrows", Says(narrows.Sections.Single(s => s.Heading == "Battles").Blocks.Single().Table!.Rows.Single().Cells[0]));
		Assert.Equal("The Narrows is a sea zone. One battle was fought there.", Says(narrows.Lead));
	}
}
