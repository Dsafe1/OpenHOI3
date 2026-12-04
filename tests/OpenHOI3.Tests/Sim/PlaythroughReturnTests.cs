using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A division that leaves a land battle and comes back into it (<c>docs/mechanics/playthrough.md</c>, section 8, *A
/// battle's men lost against the units' strength*): each stint is a <c>battle_unit</c> row of what it lost in that stint
/// alone, so a unit refitted and sent in again counts what it lost each time and nothing twice - what made BlackICE's long
/// assaults cost a side more men than it ever had in the field at once.
/// </summary>
public class PlaythroughReturnTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Fra = new("FRA");

	[Fact]
	public void A_division_sent_back_into_a_battle_writes_each_stints_losses_once()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Cattenom", isSea: false) { Owner = Fra, Controller = Fra } },
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Fra, Name = "France", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new OpenHOI3.Sim.Wars.CWar("The war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Fra);
		state.Wars.Add(war);
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = 1 };
			unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10, Unit = unit });
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit german = Division(Ger, 1), french = Division(Fra, 2);
		state.Playthrough.Start(state);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(german);
		battle.Defender.Add(french);
		state.Combats.Add(battle);

		// First stint: 60 points lost, then it falls back to refit.
		CStrengthTrace.Lost(state, german.SubUnits[0], 60_000, ELossCause.Combat, battle);
		battle.Attacker.Remove(state, german);
		// Refitted - which no loss is - and sent in again: 45 points more; the battle ends with it still there.
		battle.Attacker.Add(german);
		CStrengthTrace.Lost(state, german.SubUnits[0], 45_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, french.SubUnits[0], 400, ELossCause.Combat, battle);
		state.Playthrough.BattleEnded(state, battle);

		CPlaythroughTable units = state.Playthrough.TableNamed("battle_unit")!;
		int[] germanRows = Enumerable.Range(0, units.Count).Where(row => units[row, units.ColumnOf("unit")] == german.Id).ToArray();
		Assert.Equal(new[] { 60_000, 45_000 }, germanRows.Select(row => units[row, units.ColumnOf("strength_lost")]));
		Assert.Equal(105_000, germanRows.Sum(row => units[row, units.ColumnOf("strength_lost")]));
		int frenchRow = Enumerable.Range(0, units.Count).Single(row => units[row, units.ColumnOf("unit")] == french.Id);
		Assert.Equal(400, units[frenchRow, units.ColumnOf("strength_lost")]);
	}
}
