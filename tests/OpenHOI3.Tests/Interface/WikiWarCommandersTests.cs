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
/// A war's commanders in its infobox (<c>docs/mechanics/wiki.md</c>, section 4, the war page; the maintainer's): the
/// leaders of a side's highest headquarters by rank, not those who led most battles; a side whose headquarters the record
/// never saw led keeps the commander who led most battles.
/// </summary>
public class WikiWarCommandersTests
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
	public void A_sides_commanders_are_its_theatres_leaders_by_rank()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		CLeader Leader(int id, string name, CCountryTag country, int rank)
		{
			var leader = new CLeader(id) { Name = name, Country = country, Type = ELeaderType.Land, Rank = rank, Skill = 3, MaxSkill = 9 };
			state.Leaders[id] = leader;
			state.Country(country)!.ActiveLeaders.Add(leader);
			return leader;
		}
		CUnit Unit(CCountryTag owner, int id, EUnitKind kind, string name, CLeader leader)
		{
			var unit = new CUnit(kind, owner) { Id = id, Location = 1, Name = name, Leader = leader };
			if (kind == EUnitKind.Division)
			{
				unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			}
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		// Two German theatres, an army group, and a division whose leader fights
		// every battle; the Polish side has a division alone.
		Unit(Ger, 1, EUnitKind.Theatre, "Ostfront", Leader(101, "Rundstedt", Ger, 4));
		Unit(Ger, 2, EUnitKind.Theatre, "Westfront", Leader(102, "Leeb", Ger, 3));
		Unit(Ger, 3, EUnitKind.ArmyGroup, "Heeresgruppe Nord", Leader(103, "Bock", Ger, 4));
		CUnit german = Unit(Ger, 4, EUnitKind.Division, "1. Infanterie-Division", Leader(104, "Kluge", Ger, 1));
		CUnit polish = Unit(Pol, 5, EUnitKind.Division, "8 Dywizja Piechoty", Leader(105, "Kutrzeba", Pol, 1));
		state.Playthrough.Start(state);
		long start = state.TotalHours;
		var war = new CWar("Fall Weiss");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);
		for (int i = 0; i < 3; i++)
		{
			state.SetClock(start + i * 48 + 1);
			var battle = new CCombat(1, ECombatKind.Land);
			battle.Attacker.Add(german);
			battle.Defender.Add(polish);
			state.Combats.Add(battle);
			CStrengthTrace.Lost(state, polish.SubUnits[0], 1_000, ELossCause.Combat, battle);
			state.SetClock(start + i * 48 + 12);
			battle.IsConcluded = true;
			state.Playthrough.BattleEnded(state, battle);
			state.Combats.Remove(battle);
		}

		CWikiPage page = new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		int band = page.Infobox.FindIndex(row => row.Label == "Commanders and leaders");
		CWikiInfoRow commanders = page.Infobox[band + 1];
		// The theatres' leaders, highest rank first; not the army group's, nor the division's who led every battle.
		Assert.Equal("Rundstedt\nLeeb", Says(commanders.Left!));
		Assert.Equal(new CWikiAddress(EWikiKind.Leader, "101"), commanders.Left![0].Link);
		// Poland's side had no headquarters: its commander who led most battles.
		Assert.Equal("Kutrzeba", Says(commanders.Right!));
	}
}
