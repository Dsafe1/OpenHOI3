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
/// Each ship in a battle at sea (<c>battle_ship</c>, <c>docs/mechanics/playthrough.md</c>, section 3; 2026-12-07): its
/// strength and organisation at its first settling and its last, what the battle took off it, and its fate - sunk, its
/// fleet gone before the end, or there at the end; written as its fleet leaves or the battle ends, the same after a save
/// and a load half way, and none for a battle a save from before had open.
/// </summary>
public class PlaythroughShipDamageTests
{
	private static readonly CCountryTag Jap = new("JAP");
	private static readonly CCountryTag Chi = new("CHI");

	/// <summary>Japan at war with China: a Japanese fleet of two ships (1), Chinese fleets of three (3) and of one (5), at sea.</summary>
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
		Fleet(state, Jap, 1, "heavy_cruiser", 2);
		Fleet(state, Chi, 3, "light_cruiser", 3);
		Fleet(state, Chi, 5, "destroyer", 1);
		new CStartWarCommand(Jap, Chi).Execute(state);
		if (recorded)
		{
			state.Playthrough.Start(state);
			Hour(state);
		}
		return state;
	}

	private static void Fleet(CGameState state, CCountryTag owner, int id, string type, int ships)
	{
		var unit = new CUnit(EUnitKind.Navy, owner) { Id = id, Location = 2, Name = $"Fleet {id}" };
		for (int i = 0; i < ships; i++)
		{
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType(type, EUnitBranch.Naval))
			{
				Id = id * 10 + i, Unit = unit, Strength = new CFixedPoint(100000), Organisation = new CFixedPoint(30000),
			});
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

	private static CCombat SeaBattle(CGameState state)
	{
		var battle = new CCombat(2, ECombatKind.Naval);
		battle.Attacker.Add(U(state, 1));
		battle.Defender.Add(U(state, 3));
		battle.Defender.Add(U(state, 5));
		state.Combats.Add(battle);
		return battle;
	}

	/// <summary>A round's settling, each side's ships settled as the battle's hour settles them, the sunk taken off: what each ship's notes ask.</summary>
	private static void Round(CGameState state, CCombat battle, params (int Ship, long Strength, long Organisation)[] notes)
	{
		foreach ((int id, long strength, long organisation) in notes)
		{
			CSubUnit ship = battle.Attacker.Units.Concat(battle.Defender.Units).SelectMany(u => u.SubUnits).Single(s => s.Id == id);
			ship.PendingStrengthDamage = strength;
			ship.PendingOrganisationDamage = organisation;
		}
		CNavalLosses.Settle(state, battle.Attacker);
		CNavalLosses.Settle(state, battle.Defender);
		CNavalLosses.RemoveSunk(state, battle.Attacker);
		CNavalLosses.RemoveSunk(state, battle.Defender);
	}

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	/// <summary>The battle_ship rows, each "ship unit owner side fate: strength start-end, organisation start-end, taken s/o".</summary>
	private static List<string> Ships(CGameState state)
	{
		CPlaythroughTable t = state.Playthrough.TableNamed("battle_ship")!;
		int C(string column) => t.ColumnOf(column);
		return Enumerable.Range(0, t.Count).Select(row =>
			$"{t[row, C("ship")]} {t[row, C("unit")]} {state.Playthrough.Texts.Text(t[row, C("owner")])} {t[row, C("side")]} {(EShipFate)t[row, C("fate")]}: " +
			$"{t[row, C("strength_start")]}-{t[row, C("strength_end")]}, {t[row, C("organisation_start")]}-{t[row, C("organisation_end")]}, " +
			$"{t[row, C("strength_taken")]}/{t[row, C("organisation_taken")]}").ToList();
	}

	private static List<string> Rows(CGameState state) => state.Playthrough.Tables.SelectMany(table => Enumerable.Range(0, table.Count)
		.Select(row => $"{table.Name} {table.Hours[row]}: " + string.Join(",", Enumerable.Range(0, table.Columns.Length)
			.Select(c => table.IsText[c] ? state.Playthrough.Texts.Text(table[row, c]) : table[row, c].ToString())))).ToList();

	[Fact]
	public void The_table_is_one_row_a_ship_a_battle()
	{
		Assert.Equal(new[] { "battle", "ship", "unit", "owner", "side", "fate", "strength_start", "strength_end", "organisation_start",
			"organisation_end", "strength_taken", "organisation_taken" }, Game().Playthrough.TableNamed("battle_ship")!.Columns);
	}

	[Fact]
	public void Each_ship_is_told_with_its_damage_and_fate_sunk_left_or_there_at_the_end()
	{
		CGameState state = Game();
		CCombat battle = SeaBattle(state);
		// Round one: ship 30 hit hard, 10 lightly, 31 rattled alone; round two: 30 sunk, 11 hit.
		Round(state, battle, (30, 60000, 10000), (10, 5500, 2000), (31, 0, 4000));
		Hour(state);
		Round(state, battle, (30, 45000, 5000), (11, 12000, 0));
		Hour(state);
		// The destroyer's fleet falls back before the end; the battle then ends with the rest still on it.
		battle.Defender.Remove(state, U(state, 5));
		Round(state, battle, (32, 1000, 1000));
		state.Playthrough.BattleEnded(state, battle);

		Assert.Equal(new[]
		{
			// Gone with its fleet, never hit: its figures unchanged.
			"50 5 CHI 2 Left: 100000-100000, 30000-30000, 0/0",
			// At the end, by ship: the Japanese two, then the Chinese cruisers - the sunk one with its last strength, under a tenth.
			"10 1 JAP 1 Stayed: 100000-94500, 30000-28000, 5500/2000",
			"11 1 JAP 1 Stayed: 100000-88000, 30000-30000, 12000/0",
			"30 3 CHI 2 Sunk: 100000-0, 30000-15000, 100000/15000",
			"31 3 CHI 2 Stayed: 100000-100000, 30000-26000, 0/4000",
			"32 3 CHI 2 Stayed: 100000-99000, 30000-29000, 1000/1000",
		}, Ships(state));
	}

	[Fact]
	public void A_ship_gone_from_its_fleet_afloat_in_the_battle_is_told_gone_not_there_or_with_its_fleet()
	{
		CGameState state = Game();
		CCombat battle = SeaBattle(state);
		Round(state, battle, (31, 3000, 0), (32, 2000, 0));
		Hour(state);
		// Between rounds, 31 is sunk by aircraft over the same sea and 32 moved out; neither is settled in the battle again.
		CUnit chinese = U(state, 3);
		foreach (CSubUnit ship in chinese.SubUnits.Where(s => s.Id is 31 or 32).ToList())
		{
			chinese.SubUnits.Remove(ship);
		}
		Round(state, battle);
		battle.Defender.Remove(state, chinese);
		state.Playthrough.BattleEnded(state, battle);

		Assert.Equal(new[]
		{
			"30 3 CHI 2 Left: 100000-100000, 30000-30000, 0/0",
			"31 3 CHI 2 Gone: 100000-97000, 30000-30000, 3000/0",
			"32 3 CHI 2 Gone: 100000-98000, 30000-30000, 2000/0",
			"10 1 JAP 1 Stayed: 100000-100000, 30000-30000, 0/0",
			"11 1 JAP 1 Stayed: 100000-100000, 30000-30000, 0/0",
			"50 5 CHI 2 Stayed: 100000-100000, 30000-30000, 0/0",
		}, Ships(state));
	}

	[Fact]
	public void No_ship_is_told_of_a_land_battle_or_a_raid_on_a_convoy()
	{
		CGameState state = Game();
		var raid = new CCombat(2, ECombatKind.Naval) { IsConvoyBattle = true };
		raid.Attacker.Add(U(state, 1));
		raid.Defender.Add(U(state, 3));
		state.Combats.Add(raid);
		Round(state, raid, (30, 5000, 0));
		state.Combats.Remove(raid);
		Hour(state);
		Assert.Empty(Ships(state));
	}

	[Fact]
	public void A_battle_saved_half_fought_tells_each_ship_whole_as_without_the_load()
	{
		CGameState straight = Game();
		CCombat battle = SeaBattle(straight);
		Round(straight, battle, (30, 60000, 10000), (10, 5500, 2000));
		Hour(straight);
		string save = Save(straight);
		Assert.Contains("ships_kept=yes", save, StringComparison.Ordinal);
		Assert.Contains("open_battle_ships=", save, StringComparison.Ordinal);

		CGameState loaded = Load(save, straight, out CCombat again);
		Assert.Equal(save, Save(loaded));

		foreach ((CGameState state, CCombat fought) in new[] { (straight, battle), (loaded, again) })
		{
			Round(state, fought, (30, 45000, 5000), (11, 12000, 0));
			Hour(state);
			fought.Defender.Remove(state, U(state, 5));
			state.Playthrough.BattleEnded(state, fought);
		}
		Assert.Equal(6, Ships(straight).Count);
		Assert.Equal(Ships(straight), Ships(loaded));
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void A_battle_a_save_from_before_had_open_tells_no_ship_and_says_so_over_a_second_save()
	{
		CGameState straight = Game();
		CCombat battle = SeaBattle(straight);
		Round(straight, battle, (30, 60000, 10000));
		Hour(straight);
		// The save as one from before wrote it: no word that ships are kept, and none of them.
		string before = System.Text.RegularExpressions.Regex.Replace(Save(straight), @"\s*(ships_kept=yes|open_battle_ships=\s*\{[^}]*\})", "");
		Assert.DoesNotContain("ships_kept", before, StringComparison.Ordinal);
		Assert.DoesNotContain("open_battle_ships", before, StringComparison.Ordinal);

		CGameState loaded = Load(before, straight, out _);
		string second = Save(loaded);
		Assert.Matches(@"partial_ships=\s*\{\s*1\s*\}", second);
		CGameState reloaded = Load(second, straight, out CCombat third);
		Assert.Equal(second, Save(reloaded));

		Round(reloaded, third, (31, 2000, 0));
		reloaded.Playthrough.BattleEnded(reloaded, third);
		Assert.Empty(Ships(reloaded));
		// A battle begun after the load keeps its ships again.
		CCombat next = SeaBattle(reloaded);
		Round(reloaded, next, (31, 2000, 0));
		reloaded.Playthrough.BattleEnded(reloaded, next);
		Assert.Equal(6, Ships(reloaded).Count);
	}

	/// <summary>
	/// A game made again as the save's - its ships' strength and organisation the saved game's - and the save's record read
	/// into it, the battle being fought set back.
	/// </summary>
	private static CGameState Load(string save, CGameState saved, out CCombat battle)
	{
		CGameState loaded = Game(recorded: false);
		battle = SeaBattle(loaded);
		foreach (CSubUnit ship in loaded.Countries.SelectMany(c => c.Units).SelectMany(u => u.SubUnits))
		{
			CSubUnit was = saved.Countries.SelectMany(c => c.Units).SelectMany(u => u.SubUnits).Single(s => s.Id == ship.Id);
			(ship.Strength, ship.Organisation) = (was.Strength, was.Organisation);
		}
		loaded.AdvanceOneHour();
		loaded.AdvanceOneHour();
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		loaded.Playthrough.Start(loaded);
		return loaded;
	}
}
