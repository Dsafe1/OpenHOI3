using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The enemy ships a unit's fire hit in a battle (<c>ship_hit</c>, <c>docs/mechanics/playthrough.md</c>, section 3;
/// 2026-12-04): a row the first time a ship is hit in the battle, however often after, none for aircraft or troops; and
/// what was told kept over a save while the battle is fought - a naval battle and a raid on a port saved half fought
/// tell no ship twice and none lost after the load.
/// </summary>
public class PlaythroughShipsHitTests
{
	private static readonly CCountryTag Jap = new("JAP");
	private static readonly CCountryTag Chi = new("CHI");

	/// <summary>Japan at war with China: a Japanese fleet (1) and bombers (4); a Chinese fleet of three ships (3) and fighters (7) at Xiamen.</summary>
	private static CGameState Game(bool recorded = true)
	{
		var state = new CGameState(new CDate(1937, 7, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Nagasaki", isSea: false) { Owner = Jap, Controller = Jap },
				new CProvince(2, "East China Sea", isSea: true),
				new CProvince(3, "Xiamen", isSea: false) { Owner = Chi, Controller = Chi },
			},
			new[]
			{
				new CCountry { Tag = Jap, Name = "Japan", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Chi, Name = "China", DefinitionFile = "", Capital = 3 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		Unit(state, Jap, EUnitKind.Navy, 1, 2, "heavy_cruiser", EUnitBranch.Naval, 1);
		Unit(state, Jap, EUnitKind.Air, 4, 1, "naval_bomber", EUnitBranch.Air, 1);
		Unit(state, Chi, EUnitKind.Navy, 3, 2, "light_cruiser", EUnitBranch.Naval, 3);
		Unit(state, Chi, EUnitKind.Air, 7, 3, "interceptor", EUnitBranch.Air, 1);
		new CStartWarCommand(Jap, Chi).Execute(state);
		if (recorded)
		{
			state.Playthrough.Start(state);
			Hour(state);
		}
		return state;
	}

	private static void Unit(CGameState state, CCountryTag owner, EUnitKind kind, int id, int location, string type, EUnitBranch branch, int parts)
	{
		var unit = new CUnit(kind, owner) { Id = id, Location = location, Name = $"Unit {id}" };
		for (int i = 0; i < parts; i++)
		{
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType(type, branch)) { Id = id * 10 + i, Unit = unit, Strength = new CFixedPoint(100000) });
		}
		state.Country(owner)!.Units.Add(unit);
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static void Hit(CGameState state, CCombat fight, int firing, CSubUnit target)
	{
		CDamageTrace.Shot(state, fight, U(state, firing), target, 5000, 1000);
		target.Strength = new CFixedPoint(target.Strength.Raw - 500);
		CDamageTrace.Settled(state, fight, target, 5000, 1000, target.Strength.Raw + 500, target.Organisation.Raw, target.Unit!.SubUnits.Count);
	}

	private static CCombat SeaBattle(CGameState state)
	{
		var battle = new CCombat(2, ECombatKind.Naval);
		battle.Attacker.Add(U(state, 1));
		battle.Defender.Add(U(state, 3));
		state.Combats.Add(battle);
		return battle;
	}

	private static CCombat PortStrike(CGameState state)
	{
		var raid = new CCombat(3, ECombatKind.GroundBombing);
		raid.Attacker.Add(U(state, 4));
		raid.Defender.Add(U(state, 3));
		raid.Defender.Add(U(state, 7));
		state.Combats.Add(raid);
		return raid;
	}

	/// <summary>The ship_hit rows of a unit's: its ships, in the order told.</summary>
	private static List<int> ShipsHit(CGameState state, int unit)
	{
		CPlaythroughTable hit = state.Playthrough.TableNamed("ship_hit")!;
		return hit.Where(hit.ColumnOf("unit"), unit).Select(row => hit[row, hit.ColumnOf("ship")]).ToList();
	}

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	private static List<string> Rows(CGameState state) => state.Playthrough.Tables.SelectMany(table => Enumerable.Range(0, table.Count)
		.Select(row => $"{table.Name} {table.Hours[row]}: " + string.Join(",", Enumerable.Range(0, table.Columns.Length)
			.Select(c => table.IsText[c] ? state.Playthrough.Texts.Text(table[row, c]) : table[row, c].ToString())))).ToList();

	[Fact]
	public void A_ship_is_told_once_in_a_battle_however_often_hit_and_aircraft_not_at_all()
	{
		CGameState state = Game();
		CCombat raid = PortStrike(state);
		CUnit chinese = U(state, 3);
		Hit(state, raid, 4, chinese.SubUnits[0]);
		Hour(state);
		Hit(state, raid, 4, chinese.SubUnits[0]);
		Hit(state, raid, 4, chinese.SubUnits[1]);
		Hit(state, raid, 4, U(state, 7).SubUnits[0]);
		state.Playthrough.BattleEnded(state, raid);

		Assert.Equal(new[] { "battle", "unit", "ship" }, state.Playthrough.TableNamed("ship_hit")!.Columns);
		Assert.Equal(new[] { 30, 31 }, ShipsHit(state, 4));
		// The fighters' guns hitting the bombers hit no ship.
		Assert.Empty(ShipsHit(state, 7));
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_battle_saved_half_fought_tells_each_ship_hit_once_as_without_the_load(bool portStrike)
	{
		Func<CGameState, CCombat> fight = portStrike ? PortStrike : SeaBattle;
		int firing = portStrike ? 4 : 1;
		CGameState straight = Game();
		CCombat battle = fight(straight);
		Hit(straight, battle, firing, U(straight, 3).SubUnits[0]);
		Hour(straight);
		string save = Save(straight);
		Assert.Contains("open_ships_hit=", save, StringComparison.Ordinal);

		CGameState loaded = Game(recorded: false);
		CCombat again = fight(loaded);
		// The ships as the save left them: what each ship's row in a battle at sea ends on (battle_ship).
		foreach (CSubUnit ship in loaded.Countries.SelectMany(c => c.Units).SelectMany(u => u.SubUnits))
		{
			ship.Strength = straight.Countries.SelectMany(c => c.Units).SelectMany(u => u.SubUnits).Single(s => s.Id == ship.Id).Strength;
		}
		loaded.AdvanceOneHour();
		loaded.AdvanceOneHour();
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		loaded.Playthrough.Start(loaded);
		Assert.Equal(save, Save(loaded));

		// The ship hit before the save hit again, and another: two ships, not three.
		foreach ((CGameState state, CCombat fought) in new[] { (straight, battle), (loaded, again) })
		{
			Hit(state, fought, firing, U(state, 3).SubUnits[0]);
			Hit(state, fought, firing, U(state, 3).SubUnits[2]);
			state.Playthrough.BattleEnded(state, fought);
		}
		Assert.Equal(new[] { 30, 32 }, ShipsHit(straight, firing));
		Assert.Equal(Rows(straight), Rows(loaded));
	}
}
