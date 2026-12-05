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
/// What a unit dealt in a land battle, the record's own count (<c>docs/mechanics/playthrough.md</c>, sections 2 and 3;
/// 2026-12-04): shared out from what each hour's settling took off its targets by what each shot asked - for every land
/// battle it fights, two at once as well, where the game's own count (<see cref="CBattleDamage"/>) keeps one; kept over a
/// save while the battle is fought; and a save from before, whose open land battles only the game's count kept, writing
/// those as before.
/// </summary>
public class PlaythroughLandDealtTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	/// <summary>Germany at war with Poland: a German division (1) at Posen, Polish divisions at Posen (2) and Lodz (3).</summary>
	private static CGameState Game(bool recorded = true)
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Posen", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(2, "Lodz", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		Division(state, Ger, 1, 1);
		Division(state, Pol, 2, 1);
		Division(state, Pol, 3, 2);
		new CStartWarCommand(Ger, Pol).Execute(state);
		if (recorded)
		{
			state.Playthrough.Start(state);
			Hour(state);
		}
		return state;
	}

	private static void Division(CGameState state, CCountryTag owner, int id, int location)
	{
		var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = location, Name = $"Division {id}" };
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = id * 10, Unit = unit, Strength = new CFixedPoint(3000) });
		state.Country(owner)!.Units.Add(unit);
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>The German division's attack out of Posen on Lodz, and the Poles' on Posen it defends: two battles at once.</summary>
	private static (CCombat Attack, CCombat Defence) Battles(CGameState state)
	{
		var attack = new CCombat(2, ECombatKind.Land);
		attack.Attacker.Add(U(state, 1));
		attack.Defender.Add(U(state, 3));
		var defence = new CCombat(1, ECombatKind.Land);
		defence.Attacker.Add(U(state, 2));
		defence.Defender.Add(U(state, 1));
		state.Combats.Add(attack);
		state.Combats.Add(defence);
		return (attack, defence);
	}

	/// <summary>A shot of the battle's, asking so much strength, and its target settled losing so much.</summary>
	private static void Fire(CGameState state, CCombat battle, int firing, int target, long asked, long taken)
	{
		CDamageTrace.ShotAtUnit(state, battle, U(state, firing), U(state, target), asked, 0);
		CDamageTrace.SettledUnit(state, battle, U(state, target), asked, 0, 3000, 0, 3000 - taken, 0);
	}

	private static Dictionary<(int Battle, int Unit), int> Dealt(CGameState state)
	{
		CPlaythroughTable units = state.Playthrough.TableNamed("battle_unit")!;
		return Enumerable.Range(0, units.Count).ToDictionary(row => (units[row, units.ColumnOf("battle")], units[row, units.ColumnOf("unit")]),
			row => units[row, units.ColumnOf("strength_dealt")]);
	}

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	private static CGameState Load(string save, Action<CGameState> asSaved)
	{
		CGameState loaded = Game(recorded: false);
		asSaved(loaded);
		loaded.Playthrough.Clear();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key), new CSaveReport());
		loaded.Playthrough.Start(loaded);
		return loaded;
	}

	private static List<string> Rows(CGameState state) => state.Playthrough.Tables.SelectMany(table => Enumerable.Range(0, table.Count)
		.Select(row => $"{table.Name} {table.Hours[row]}: " + string.Join(",", Enumerable.Range(0, table.Columns.Length)
			.Select(c => table.IsText[c] ? state.Playthrough.Texts.Text(table[row, c]) : table[row, c].ToString())))).ToList();

	[Fact]
	public void A_division_in_two_land_battles_at_once_is_told_what_it_dealt_in_each()
	{
		CGameState state = Game();
		(CCombat attack, CCombat defence) = Battles(state);
		// The game's own count keeps one battle a unit, starting again at a shot from the other.
		CBattleDamages.Note(state, attack, U(state, 1), U(state, 3), 400, 0);
		CBattleDamages.Note(state, defence, U(state, 1), U(state, 2), 100, 0);
		Fire(state, attack, 1, 3, 400, 40);
		Fire(state, defence, 1, 2, 100, 10);
		state.Playthrough.BattleEnded(state, attack);
		state.Playthrough.BattleEnded(state, defence);

		var dealt = Dealt(state);
		CPlaythroughTable started = state.Playthrough.TableNamed("battle_started")!;
		int attackNumber = Enumerable.Range(0, started.Count).Select(row => started[row, 0]).First(n => dealt.ContainsKey((n, 3)));
		int defenceNumber = Enumerable.Range(0, started.Count).Select(row => started[row, 0]).First(n => dealt.ContainsKey((n, 2)));
		// A land battle's dealt a thousand times finer than taken, as the game's count was kept there.
		Assert.Equal(40 * CBattleDamage.Fine, dealt[(attackNumber, 1)]);
		Assert.Equal(10 * CBattleDamage.Fine, dealt[(defenceNumber, 1)]);
	}

	[Fact]
	public void A_division_whose_fire_is_settled_after_it_left_is_written_on_its_own_side()
	{
		CGameState state = Game();
		(CCombat attack, _) = Battles(state);
		// It fires, leaves the battle - its row written then - and its target is settled after, in the same hour.
		CDamageTrace.ShotAtUnit(state, attack, U(state, 1), U(state, 3), 400, 0);
		attack.Attacker.Remove(state, U(state, 1));
		CDamageTrace.SettledUnit(state, attack, U(state, 3), 400, 0, 3000, 0, 2960, 0);
		state.Playthrough.BattleEnded(state, attack);

		CPlaythroughTable units = state.Playthrough.TableNamed("battle_unit")!;
		var rows = Enumerable.Range(0, units.Count).Where(row => units[row, units.ColumnOf("unit")] == 1).ToList();
		// Two rows, the second with what it dealt after it left: both the attackers'.
		Assert.Equal(2, rows.Count);
		Assert.All(rows, row => Assert.Equal(1, units[row, units.ColumnOf("side")]));
		Assert.Equal(40 * CBattleDamage.Fine, units[rows[1], units.ColumnOf("strength_dealt")]);
	}

	[Fact]
	public void A_land_battle_saved_half_fought_writes_its_whole_damage_after_a_load()
	{
		CGameState straight = Game();
		var battle = new CCombat(2, ECombatKind.Land);
		battle.Attacker.Add(U(straight, 1));
		battle.Defender.Add(U(straight, 3));
		straight.Combats.Add(battle);
		Fire(straight, battle, 1, 3, 400, 40);
		Hour(straight);
		string save = Save(straight);
		Assert.Contains("land_dealt=yes", save, StringComparison.Ordinal);

		CCombat? again = null;
		CGameState loaded = Load(save, state =>
		{
			again = new CCombat(2, ECombatKind.Land);
			again.Attacker.Add(U(state, 1));
			again.Defender.Add(U(state, 3));
			state.Combats.Add(again);
			state.AdvanceOneHour();
			state.AdvanceOneHour();
		});
		Assert.Equal(save, Save(loaded));
		foreach ((CGameState state, CCombat fought) in new[] { (straight, battle), (loaded, again!) })
		{
			Fire(state, fought, 1, 3, 400, 30);
			state.Playthrough.BattleEnded(state, fought);
		}
		Assert.Equal(70 * CBattleDamage.Fine, Dealt(straight).Single(p => p.Key.Unit == 1).Value);
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void A_land_battle_open_in_a_save_from_before_writes_the_games_count_as_then()
	{
		CGameState straight = Game();
		var battle = new CCombat(2, ECombatKind.Land);
		battle.Attacker.Add(U(straight, 1));
		battle.Defender.Add(U(straight, 3));
		straight.Combats.Add(battle);
		Hour(straight);
		// A save of 3 December 2026: no land_dealt, its open land battle's damage the game's count alone.
		string save = Save(straight).Replace("land_dealt=yes", "", StringComparison.Ordinal);

		CGameState loaded = Load(save, state =>
		{
			var kept = new CCombat(2, ECombatKind.Land);
			kept.Attacker.Add(U(state, 1));
			kept.Defender.Add(U(state, 3));
			state.Combats.Add(kept);
			U(state, 1).BattleDamage = new CBattleDamage { Combat = kept, StrengthDealt = 55 * CBattleDamage.Fine };
			state.AdvanceOneHour();
			state.AdvanceOneHour();
		});
		CCombat open = loaded.Combats.Single();
		Fire(loaded, open, 1, 3, 400, 30);
		loaded.Playthrough.BattleEnded(loaded, open);

		// As then: what the game kept, the record's own not added to it.
		Assert.Equal(55 * CBattleDamage.Fine, Dealt(loaded).Single(p => p.Key.Unit == 1).Value);
	}

	/// <summary>The battle a save of 3 December 2026 had open, as the game is made again around it with the game's count kept.</summary>
	private static void Kept(CGameState state)
	{
		var kept = new CCombat(2, ECombatKind.Land);
		kept.Attacker.Add(U(state, 1));
		kept.Defender.Add(U(state, 3));
		state.Combats.Add(kept);
		U(state, 1).BattleDamage = new CBattleDamage { Combat = kept, StrengthDealt = 55 * CBattleDamage.Fine };
		state.AdvanceOneHour();
		state.AdvanceOneHour();
	}

	[Fact]
	public void A_land_battle_open_in_a_save_from_before_stays_so_over_a_second_save_and_load()
	{
		CGameState straight = Game();
		var battle = new CCombat(2, ECombatKind.Land);
		battle.Attacker.Add(U(straight, 1));
		battle.Defender.Add(U(straight, 3));
		straight.Combats.Add(battle);
		Hour(straight);
		string before = Save(straight).Replace("land_dealt=yes", "", StringComparison.Ordinal);

		// Played on from the first load; and saved after a shot, loaded again and played on the same.
		CGameState once = Load(before, Kept);
		Fire(once, once.Combats.Single(), 1, 3, 400, 30);
		string again = Save(once);
		Assert.Contains("legacy_land", again, StringComparison.Ordinal);
		CGameState twice = Load(again, Kept);
		Assert.Equal(again, Save(twice));
		foreach (CGameState state in new[] { once, twice })
		{
			CCombat open = state.Combats.Single();
			Fire(state, open, 1, 3, 400, 20);
			state.Playthrough.BattleEnded(state, open);
		}
		Assert.Equal(55 * CBattleDamage.Fine, Dealt(twice).Single(p => p.Key.Unit == 1).Value);
		Assert.Equal(Rows(once), Rows(twice));
	}

	[Fact]
	public void A_land_battle_open_in_a_save_with_no_record_writes_the_games_count()
	{
		CGameState loaded = Game(recorded: false);
		Kept(loaded);
		// No openhoi_playthrough block: nothing read, as a save older than the record or made with it off.
		loaded.Playthrough.Clear();
		loaded.Playthrough.Start(loaded);
		CCombat open = loaded.Combats.Single();
		Fire(loaded, open, 1, 3, 400, 30);
		loaded.Playthrough.BattleEnded(loaded, open);
		Assert.Equal(55 * CBattleDamage.Fine, Dealt(loaded).Single(p => p.Key.Unit == 1).Value);
	}

	[Fact]
	public void A_save_made_with_the_record_turned_off_writes_no_block_to_claim_its_land_damage()
	{
		CGameState state = Game();
		Assert.Contains("land_dealt", Save(state));
		// The tool's noplaythrough: the record kept nothing, so the save claims nothing - no land_dealt, no tallies.
		state.Playthrough.TurnedOff = true;
		Assert.Equal("", Save(state));
	}
}
