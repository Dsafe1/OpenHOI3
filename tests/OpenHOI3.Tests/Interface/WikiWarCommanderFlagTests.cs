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
/// A war's commanders (<c>docs/mechanics/wiki.md</c>, section 4, <i>War</i>): each flagged by the country he led for in
/// the war's battles - the owner of the units he led - not by his side's leader, and not by his country in the game today.
/// </summary>
public class WikiWarCommanderFlagTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Hun = new("HUN");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"POL" => "Poland",
		"HUN" => "Hungary",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	/// <summary>
	/// Fall Weiss, Germany on Poland, Hungary with Germany; a Hungarian division under Szombathelyi attacking a Polish one
	/// at Mlawa - Szombathelyi since gone over to Germany in the game.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Mlawa()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Mlawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Berlin", isSea: false) { Owner = Ger, Controller = Ger }, new CProvince(3, "Budapest", isSea: false) { Owner = Hun, Controller = Hun } },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
				new CCountry { Tag = Hun, Name = "Hungary", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var szombathelyi = new CLeader(5) { Name = "Szombathelyi", Country = Ger, Type = ELeaderType.Land, Rank = 1 };
		state.Leaders[5] = szombathelyi;
		CUnit Division(CCountryTag owner, int id, string name)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1, Name = name };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit hungarian = Division(Hun, 1, "1. Gyalogos Hadosztaly"), polish = Division(Pol, 2, "8 Dywizja Piechoty");
		hungarian.Leader = szombathelyi;
		state.Playthrough.Start(state);
		long start = state.TotalHours;

		var war = new CWar("Fall Weiss");
		war.Attackers.AddRange(new[] { Ger, Hun });
		war.Defenders.Add(Pol);
		state.Wars.Add(war);
		state.Playthrough.RunHour(state, state.Date);

		state.SetClock(start + 25);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(hungarian);
		battle.Defender.Add(polish);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, hungarian.SubUnits[0], 1_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, polish.SubUnits[0], 2_000, ELossCause.Combat, battle);
		state.SetClock(start + 36);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);
		return (state, new CWiki(Localise));
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	[Fact]
	public void A_commander_is_flagged_by_the_country_whose_units_he_led_in_the_war()
	{
		(CGameState state, CWiki wiki) = Mlawa();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.War, "1"))!;
		CWikiTable table = page.Sections.Single(s => s.Heading == "Commanders").Blocks.First(b => b.Table is not null).Table!;
		Assert.Equal("Country", table.Columns[1].Header);
		var row = table.Rows.Single(x => Says(x.Cells[0]) == "Szombathelyi");
		Assert.Equal("HUN", row.Cells[1].Single().Flag);
	}
}
