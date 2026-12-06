using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The lists of two's battles reached by links (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*): from a
/// country's enemies, a war's "See also" and a battle's trivia; and a battle's infobox naming its terrain alone.
/// </summary>
public class WikiVersusLinksTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		"POL" => "Poland",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		"LAND_RANK1" => "Maj. General",
		"hills" => "Hills",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Germany at war with Poland from 1 September 1939, in ten provinces of hills that take 30% off an attack: a German
	/// division (1) under Rommel (1) and a Polish one (2) under Kutrzeba (2). The record begun.
	/// </summary>
	private static CGameState Game()
	{
		var hills = new CTerrain("hills", false, default) { Attack = CFixedPoint.Parse("-0.3"), Defence = CFixedPoint.Parse("0.2") };
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int i = 1; i <= 10; i++)
		{
			provinces.Add(new CProvince(i, "Place " + i, isSea: false) { Owner = Pol, Controller = Pol, Terrain = hills });
		}
		var state = new CGameState(new CDate(1939, 9, 1), provinces.ToArray(),
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		foreach ((int id, string name, CCountryTag tag) in new[] { (1, "Rommel", Ger), (2, "Kutrzeba", Pol) })
		{
			var leader = new CLeader(id) { Name = name, Country = tag, Type = ELeaderType.Land, Rank = 1, Skill = 3, MaxSkill = 5 };
			state.Leaders[id] = leader;
			state.Country(tag)!.ActiveLeaders.Add(leader);
			var unit = new CUnit(EUnitKind.Division, tag) { Id = id, Location = 1, Name = tag == Ger ? "1. Panzer-Division" : "8 Dywizja Piechoty", Leader = leader };
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = id * 10, Unit = unit,
				Strength = new CFixedPoint(3_000_000), Organisation = new CFixedPoint(30000) });
			state.Country(tag)!.Units.Add(unit);
		}
		new CStartWarCommand(Ger, Pol).Execute(state);
		state.Playthrough.Start(state);
		To(state, state.TotalHours + 1);
		return state;
	}

	private static void To(CGameState state, long hour)
	{
		CDate before = state.Date;
		state.SetClock(hour);
		state.Playthrough.RunHour(state, before);
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	/// <summary>A German attack at a place, so many days after the last, each side losing a little to the other's fire.</summary>
	private static void Fight(CGameState state, int day, int place, bool won)
	{
		long start = state.TotalHours - state.TotalHours % 24 + day * 24L + 1;
		To(state, start);
		var fight = new CCombat(place, ECombatKind.Land);
		fight.Attacker.Add(U(state, 1));
		fight.Defender.Add(U(state, 2));
		state.Combats.Add(fight);
		foreach ((CUnit firing, CUnit hit) in new[] { (U(state, 2), U(state, 1)), (U(state, 1), U(state, 2)) })
		{
			CSubUnit target = hit.SubUnits[0];
			CDamageTrace.ShotAtUnit(state, fight, firing, hit, 1_000, 1000);
			target.Strength = new CFixedPoint(target.Strength.Raw - 1_000);
			CDamageTrace.SettledUnit(state, fight, hit, 1_000, 1000, target.Strength.Raw + 1_000, target.Organisation.Raw, target.Strength.Raw, target.Organisation.Raw);
			CStrengthTrace.Lost(state, target, 1_000, ELossCause.Combat, fight);
		}
		To(state, start + 5);
		fight.IsConcluded = true;
		fight.AttackerLost = !won;
		state.Playthrough.BattleEnded(state, fight);
		state.Combats.Remove(fight);
		To(state, start + 6);
	}

	/// <summary>A page, the clock first moved past the last battle's lull (<see cref="PastLull"/>).</summary>
	private static CWikiPage Page(CGameState state, EWikiKind kind, string id)
	{
		PastLull(state);
		return new CWiki(Localise).Page(state, new CWikiAddress(kind, id))!;
	}

	/// <summary>The clock moved past the last battle's lull, in which an engagement at its place would still be the same battle: every battle over.</summary>
	private static void PastLull(CGameState state)
	{
		var ended = state.Playthrough.TableNamed("battle_ended")!;
		long over = ended.Count > 0 ? ended.Hours[ended.Count - 1] + CWikiRecord.SameBattleHours : 0;
		if (state.TotalHours < over)
		{
			To(state, over);
		}
	}

	private static readonly CWikiAddress GerPol = new(EWikiKind.Versus, "country-GER-POL");

	[Fact]
	public void A_battles_infobox_names_its_terrain_alone()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		CWikiPage page = Page(state, EWikiKind.Battle, r.AllBattles().Single().ToString());
		Assert.Equal("Hills", Says(page.Infobox.Single(x => x.Label == "Terrain").Value!));
	}

	[Fact]
	public void A_countrys_enemies_lead_by_their_battles_to_the_list_of_the_twos_battles()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		Fight(state, 10, 2, won: false);
		CWikiSection enemies = Page(state, EWikiKind.Country, "GER").Sections.Single(s => s.Heading == "Enemies");
		CWikiTable table = enemies.Blocks.Single(b => b.Table is not null).Table!;
		CWikiRun battles = table.Rows.Single().Cells[1].Single();
		Assert.Equal("2", battles.Text);
		Assert.Equal(GerPol, battles.Link);
		Assert.Equal("Germany and Poland met in two battles, 2–12 September 1939. Of these, Germany won one and Poland one.",
			Says(Page(state, EWikiKind.Versus, "country-GER-POL").Lead));
	}

	[Fact]
	public void The_list_of_the_twos_battles_with_its_casualties_total_stays_sortable()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		Fight(state, 10, 2, won: false);
		CWikiTable table = Page(state, EWikiKind.Versus, "country-GER-POL").Sections.Single(s => s.Heading == "Battles")
			.Blocks.Single(b => b.Table is not null).Table!;
		Assert.True(table.Sortable);
		Assert.Contains(table.Columns, c => c.Header == "Casualties");
		Assert.Equal(3, table.Rows.Count);
		Assert.True(table.Rows[^1].Total);
		Assert.Equal("Total", Says(table.Rows[^1].Cells[0]));
		// One key for every row, the total's too, of the same kinds as the others': the window and sort= sort it.
		Assert.Equal(table.Rows.Count, table.Keys.Count);
		for (int c = 0; c < table.Keys[0].Length; c++)
		{
			Assert.Equal(table.Keys[0][c].GetType(), table.Keys[^1][c].GetType());
		}
	}

	[Fact]
	public void A_war_sees_also_the_lists_of_battles_of_its_belligerents_with_no_figure()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		CWikiSection see = Page(state, EWikiKind.War, "1").Sections.Single(s => s.Heading == "See also");
		CWikiRun item = see.Blocks.Single().List!.Items.Single().Single();
		Assert.Equal("Battles between Germany and Poland", item.Text);
		Assert.Equal(GerPol, item.Link);
	}

	[Fact]
	public void A_battles_trivia_counts_its_leading_commanders_meetings_from_the_second_on()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.DoesNotContain(Page(state, EWikiKind.Battle, r.AllBattles().Single().ToString()).Trivia, s => s.Heading == "Head-to-head");

		Fight(state, 10, 2, won: false);
		Fight(state, 20, 3, won: true);
		r = new CWikiRecord(state, new CWikiWords(Localise));
		int last = r.AllBattles().OrderBy(b => r.Eng(b).Start).Last();
		CWikiSection meetings = Page(state, EWikiKind.Battle, last.ToString()).Trivia.Single(s => s.Heading == "Head-to-head");
		List<CWikiRun> said = meetings.Blocks[0].Paragraph!;
		Assert.Equal("Its leading commanders, Rommel and Kutrzeba, met in three battles in all.", Says(said));
		Assert.Equal(new CWikiAddress(EWikiKind.Versus, "leader-1-2"), said.Single(x => x.Text == "three battles").Link);
		Assert.NotNull(meetings.Hint);
	}
}
