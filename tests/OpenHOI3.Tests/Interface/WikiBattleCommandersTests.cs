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
/// A battle's commanders (<c>docs/mechanics/wiki.md</c>, section 4, <i>Battle</i>; <see cref="CWikiBattleCommanders"/>):
/// each camp's leaders by the stints their units fought over all its engagements, not by the side's leader the game names
/// as each ends - who is none where every unit of the side left before the end - equals by the engagements the game
/// named them in.
/// </summary>
public class WikiBattleCommandersTests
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

	private static string Text(CWikiPage page) => string.Join("\n", page.Sections.SelectMany(s => s.Blocks)
		.Select(b => b.Headline is { } h ? "== " + Says(h.Runs) : Says(b.Paragraph ?? b.List?.Items.SelectMany(i => i) ?? new List<CWikiRun>())));

	/// <summary>A German attack on Mlawa and its Polish defenders, each division under a leader of its own (or none).</summary>
	private sealed class Game
	{
		public Game()
		{
			State = new CGameState(new CDate(1939, 9, 1),
				new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol } },
				new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
			State.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}

		public CGameState State { get; }

		public CUnit Division(CCountryTag owner, int id, string name, int leader = 0, string leaderName = "", int rank = 1)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
			if (leader != 0)
			{
				var l = new CLeader(leader) { Name = leaderName, Country = owner, Type = ELeaderType.Land, Rank = rank, Skill = 3, MaxSkill = 9 };
				State.Leaders[leader] = l;
				State.Country(owner)!.ActiveLeaders.Add(l);
				unit.Leader = l;
			}
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			State.Country(owner)!.Units.Add(unit);
			return unit;
		}

		public long Begin()
		{
			State.Playthrough.Start(State);
			long start = State.TotalHours;
			var war = new CWar("Fall Weiss");
			war.Attackers.Add(Ger);
			war.Defenders.Add(Pol);
			State.Wars.Add(war);
			State.Playthrough.RunHour(State, State.Date);
			return start;
		}

		/// <summary>An engagement at Mlawa at an hour: the attackers fall back before its end, every one of them.</summary>
		public void Repulsed(long hour, IEnumerable<CUnit> attackers, IEnumerable<CUnit> defenders)
		{
			State.SetClock(hour);
			var battle = new CCombat(1, ECombatKind.Land);
			foreach (CUnit unit in attackers)
			{
				battle.Attacker.Add(unit);
			}
			foreach (CUnit unit in defenders)
			{
				battle.Defender.Add(unit);
			}
			State.Combats.Add(battle);
			CStrengthTrace.Lost(State, attackers.First().SubUnits[0], 1_000, ELossCause.Combat, battle);
			State.SetClock(hour + 6);
			foreach (CUnit unit in attackers)
			{
				battle.Attacker.Remove(State, unit);
			}
			State.SetClock(hour + 12);
			battle.IsConcluded = true;
			battle.AttackerLost = true;
			State.Playthrough.BattleEnded(State, battle);
			State.Combats.Remove(battle);
		}
	}

	[Fact]
	public void A_camps_commanders_are_those_whose_units_fought_most_though_none_stayed_to_an_end()
	{
		var game = new Game();
		CUnit first = game.Division(Ger, 1, "1. Infanterie-Division", 101, "Krause");
		CUnit second = game.Division(Ger, 2, "11. Infanterie-Division", 102, "Fehn");
		// Both Polish divisions fight every engagement; the game names the higher-ranked, Kutrzeba, each time.
		CUnit polish = game.Division(Pol, 3, "8 Dywizja Piechoty", 103, "Anders", rank: 1);
		CUnit polish2 = game.Division(Pol, 4, "20 Dywizja Piechoty", 104, "Kutrzeba", rank: 2);
		long start = game.Begin();
		// Krause's division opens the battle; Fehn's fights the two engagements after.
		game.Repulsed(start + 1, new[] { first }, new[] { polish, polish2 });
		game.Repulsed(start + 49, new[] { second }, new[] { polish, polish2 });
		game.Repulsed(start + 97, new[] { second }, new[] { polish, polish2 });
		game.State.SetClock(game.State.TotalHours + CWikiRecord.SameBattleHours);

		var wiki = new CWiki(Localise);
		var r = new CWikiRecord(game.State, wiki.Words);
		int battle = r.AllBattles().Single();
		// The game named no German leader in any engagement: each ended with none of its divisions left in it.
		Assert.All(r.EngagementsOf(battle), n => Assert.Equal(0, r.Eng(n).AttackerLeader));
		Assert.Equal(new[] { 102, 101 }, CWikiBattleCommanders.Of(r, battle, 1));
		// Two stints each: the one the game named its side's leader first.
		Assert.Equal(new[] { 104, 103 }, CWikiBattleCommanders.Of(r, battle, 2));

		CWikiPage page = wiki.Page(game.State, new CWikiAddress(EWikiKind.Battle, battle.ToString()))!;
		CWikiInfoRow commanders = page.Infobox[page.Infobox.FindIndex(row => row.Label == "Commanders and leaders") + 1];
		Assert.Equal("Fehn\nKrause", Says(commanders.Left!));
		Assert.Equal(new CWikiAddress(EWikiKind.Leader, "102"), commanders.Left![0].Link);
		Assert.Equal("Kutrzeba\nAnders", Says(commanders.Right!));
		// The opening's forces are under the commander of the first engagement, by the same rule over it alone.
		Assert.Contains("under Krause", Text(page));
		// Each named has the battle on his page, in his camp.
		Assert.Equal(1, r.LeaderBattles(102)[battle].Camp);
		Assert.Equal(1, r.LeaderBattles(101)[battle].Camp);
	}

	[Fact]
	public void A_camp_none_of_whose_units_had_a_leader_has_none()
	{
		var game = new Game();
		CUnit german = game.Division(Ger, 1, "1. Infanterie-Division");
		CUnit polish = game.Division(Pol, 2, "8 Dywizja Piechoty", 103, "Anders");
		long start = game.Begin();
		game.Repulsed(start + 1, new[] { german }, new[] { polish });
		game.State.SetClock(game.State.TotalHours + CWikiRecord.SameBattleHours);

		var wiki = new CWiki(Localise);
		var r = new CWikiRecord(game.State, wiki.Words);
		int battle = r.AllBattles().Single();
		Assert.Empty(CWikiBattleCommanders.Of(r, battle, 1));
		CWikiPage page = wiki.Page(game.State, new CWikiAddress(EWikiKind.Battle, battle.ToString()))!;
		CWikiInfoRow commanders = page.Infobox[page.Infobox.FindIndex(row => row.Label == "Commanders and leaders") + 1];
		Assert.Equal("–", Says(commanders.Left!));
		Assert.Equal("Anders", Says(commanders.Right!));
	}

	[Fact]
	public void The_leader_named_in_an_engagement_still_fought_counts_and_has_the_battle_on_his_page()
	{
		var game = new Game();
		CUnit german = game.Division(Ger, 1, "1. Infanterie-Division", 101, "Krause");
		CUnit polish = game.Division(Pol, 2, "8 Dywizja Piechoty", 103, "Anders");
		long start = game.Begin();
		game.State.SetClock(start + 1);
		var fight = new CCombat(1, ECombatKind.Land);
		fight.Attacker.Add(german);
		fight.Defender.Add(polish);
		game.State.Combats.Add(fight);
		game.State.Playthrough.RunHour(game.State, game.State.Date);

		var wiki = new CWiki(Localise);
		var r = new CWikiRecord(game.State, wiki.Words);
		int battle = r.AllBattles().Single();
		Assert.True(r.Eng(battle).Ongoing);
		// No unit of it has a row yet: the leaders the game names now, a stint each.
		Assert.Equal(new[] { 101 }, CWikiBattleCommanders.Of(r, battle, 1));
		Assert.Equal(new[] { 103 }, CWikiBattleCommanders.Of(r, battle, 2));
		Assert.Equal(1, r.LeaderBattles(101)[battle].Camp);
		Assert.Equal(2, r.LeaderBattles(103)[battle].Camp);
	}
}
