using System;
using System.Diagnostics;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;

/// <summary>
/// <c>wiki ... ships</c>: the ships of the battles at sea (<c>docs/mechanics/wiki.md</c>, section 4, <i>Battle</i>;
/// <c>playthrough.md</c>, <c>battle_ship</c>) - the record's rows of them, how many battles at sea keep their ships and how
/// many are made out of their fleets, the time the ships of every battle take, and each battle's ships: how many, sunk,
/// damaged, held the field and retreated, the largest first - every one with <c>all</c>, else twenty of each kind.
/// </summary>
internal static class CWikiShipsCheck
{
	public static void Run(CGameState state, CWikiWords words, bool all)
	{
		var r = new CWikiRecord(state, words);
		var table = state.Playthrough.TableNamed("battle_ship")!;
		Console.WriteLine($"==== battle_ship: {table.Count} rows" + (table.Count > 0
			? $", {CWikiRecord.DateOf(table.Hours[0])} to {CWikiRecord.DateOf(table.Hours[table.Count - 1])}" : ""));
		var naval = r.AllBattles().Where(b => r.Eng(b).Kind == ECombatKind.Naval).OrderBy(b => b).ToList();
		var clock = Stopwatch.StartNew();
		var lists = naval.Select(b => (Battle: b, Ships: CWikiBattleShips.Of(r, r.EngagementsOf(b)))).ToList();
		Console.WriteLine($"{naval.Count} battles at sea, their ships worked out in {clock.ElapsedMilliseconds} ms");
		foreach (bool recorded in new[] { true, false })
		{
			var these = lists.Where(l => l.Ships.Count > 0 && l.Ships.All(s => s.Recorded) == recorded).ToList();
			int ships = these.Sum(l => l.Ships.Count), sunk = these.Sum(l => l.Ships.Count(s => s.Lot == EWikiShipLot.Sunk));
			int damaged = these.Sum(l => l.Ships.Count(s => s.Lot != EWikiShipLot.Sunk && (recorded ? s.StrengthTaken > 0 : s.Hit)));
			Console.WriteLine($"== {(recorded ? "recorded" : "made out of their fleets")}: {these.Count} battles, {ships} ships, {sunk} sunk, {damaged} damaged");
			foreach (var (battle, list) in these.OrderByDescending(l => l.Ships.Count).ThenBy(l => l.Battle).Take(all ? int.MaxValue : 20))
			{
				Console.WriteLine($"  wiki://battle/{battle} {CWikiRecord.DateOf(r.Eng(battle).Start)} {r.BattleName(battle)}: {list.Count} ships, " +
					$"{list.Count(s => s.Lot == EWikiShipLot.Sunk)} sunk, {list.Count(s => s.Lot != EWikiShipLot.Sunk && (recorded ? s.StrengthTaken > 0 : s.Hit))} damaged, " +
					$"{list.Count(s => s.Lot == EWikiShipLot.HeldField)} held the field, {list.Count(s => s.Lot == EWikiShipLot.Retreated)} retreated" +
					(recorded ? $"; strength {list.Sum(s => s.StrengthTaken) / 1000} taken, start less end {list.Sum(s => s.StrengthStart - s.Strength) / 1000}" : ""));
			}
		}
		Console.WriteLine($"battles at sea with no ship: {lists.Count(l => l.Ships.Count == 0)}");
	}
}
