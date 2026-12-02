using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The units a battle's end writes that lost strength in it and are on neither side by then (<c>docs/mechanics/playthrough.md</c>):
/// written by their id, so that the same battle ends with its rows in the same order whether or not the game was saved
/// and loaded while it was fought - the save keeps them sorted by id.
/// </summary>
public class PlaythroughBattleLeftoverTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Eng = new("ENG");

	/// <summary>A sea battle of three German fleets - numbered 9, 4 and 7 - against an English one.</summary>
	private static (CGameState State, CCombat Battle, CUnit[] German) Battle()
	{
		var state = new CGameState(new CDate(1940, 6, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "North Sea", isSea: true) },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Eng, Name = "England", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new OpenHOI3.Sim.Wars.CWar("The war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Eng);
		state.Wars.Add(war);
		var cruiser = new CSubUnitType("light_cruiser", EUnitBranch.Naval);
		CUnit Fleet(CCountryTag owner, int id)
		{
			var fleet = new CUnit(EUnitKind.Navy, owner) { Id = id, Location = 1 };
			fleet.SubUnits.Add(new CSubUnit(cruiser) { Id = id * 10, Unit = fleet });
			state.Country(owner)!.Units.Add(fleet);
			return fleet;
		}
		CUnit[] german = { Fleet(Ger, 9), Fleet(Ger, 4), Fleet(Ger, 7) };
		CUnit english = Fleet(Eng, 1);
		state.Playthrough.Start(state);
		var battle = new CCombat(1, ECombatKind.Naval);
		foreach (CUnit fleet in german)
		{
			battle.Attacker.Add(fleet);
		}
		battle.Defender.Add(english);
		state.Combats.Add(battle);
		return (state, battle, german);
	}

	/// <summary>Each German fleet loses strength in the battle, in their order: the 9th first, then the 4th and the 7th.</summary>
	private static void Lose(CGameState state, CCombat battle, IEnumerable<CUnit> german)
	{
		foreach (CUnit fleet in german)
		{
			CStrengthTrace.Lost(state, fleet.SubUnits[0], 100 * fleet.Id, ELossCause.Combat, battle);
		}
	}

	private static List<int> Written(CGameState state)
	{
		CPlaythroughTable units = state.Playthrough.TableNamed("battle_unit")!;
		return Enumerable.Range(0, units.Count).Select(row => units[row, units.ColumnOf("unit")]).Where(unit => unit != 1).ToList();
	}

	[Fact]
	public void Units_gone_from_a_battle_are_written_at_its_end_by_id_with_a_load_or_without()
	{
		// Unsaved: losses met 9, 4, 7; the fleets gone from the side without being told; the battle ends.
		(CGameState state, CCombat battle, CUnit[] german) = Battle();
		Lose(state, battle, german);
		foreach (CUnit fleet in german)
		{
			battle.Attacker.Units.Remove(fleet);
		}
		state.Playthrough.BattleEnded(state, battle);
		Assert.Equal(new[] { 4, 7, 9 }, Written(state));

		// Saved half fought and loaded: the same rows in the same order.
		(CGameState saved, CCombat savedBattle, CUnit[] savedGerman) = Battle();
		Lose(saved, savedBattle, savedGerman);
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, saved);
		(CGameState loaded, CCombat sameBattle, CUnit[] sameGerman) = Battle();
		loaded.Playthrough.Clear();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), new CSaveReport());
		loaded.Playthrough.Start(loaded);
		foreach (CUnit fleet in sameGerman)
		{
			sameBattle.Attacker.Units.Remove(fleet);
		}
		loaded.Playthrough.BattleEnded(loaded, sameBattle);
		Assert.Equal(new[] { 4, 7, 9 }, Written(loaded));
	}
}
