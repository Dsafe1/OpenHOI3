using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

/// <summary>
/// <c>wiki ... arrows</c>: the land battles' maps (<c>docs/mechanics/wiki.md</c>, section 4, <i>The battle's map</i>) - how
/// many have a map, how many of those draw an attack's arrow, and of those with none where their attackers' land units
/// stood as each engagement began: beside the battle's province on land, in a sea zone beside it, in the province itself,
/// further off on land or at sea, nowhere yet; and how many of those were landed or dropped into it. A few of each for a look.
/// </summary>
internal static class CWikiBattleArrowsCheck
{
	public static void Run(CGameState state, CWikiWords words, CMap map, bool all, bool details)
	{
		var r = new CWikiRecord(state, words) { Map = map };
		var clock = System.Diagnostics.Stopwatch.StartNew();
		int land = 0, mapped = 0, arrowed = 0, bare = 0;
		var arrowsFrom = new Dictionary<string, int>();
		var reasons = new Dictionary<string, List<int>>();
		CPlaythroughTable carried = r.T("unit_carried");
		int carriedUnit = CWikiRecord.C(carried, "unit"), carriedProvince = CWikiRecord.C(carried, "province"), carriedLanding = CWikiRecord.C(carried, "landing"),
			carriedBy = CWikiRecord.C(carried, "carrier");
		foreach (int b in r.AllBattles())
		{
			if (r.Eng(b).Kind != ECombatKind.Land)
			{
				continue;
			}
			land++;
			if (CWikiBattleMap.Scene(r, b) is not { } scene)
			{
				continue;
			}
			mapped++;
			int place = r.Eng(b).Province;
			var arrows = scene.Moments[0].Layers.OfType<CWikiMapItems<CWikiMapArrow>>().SelectMany(l => l.Items).ToList();
			// Counters off any province's point: attackers standing in the battle's province, beside its defenders.
			if (scene.Moments[0].Layers.OfType<CWikiMapItems<CWikiMapMarker>>().SelectMany(l => l.Items).Any(m => m.At.Province == 0))
			{
				arrowsFrom["(battles with attackers standing in the province)"] = arrowsFrom.GetValueOrDefault("(battles with attackers standing in the province)") + 1;
			}
			if (arrows.Count > 0)
			{
				arrowed++;
				foreach (CWikiMapArrow arrow in arrows)
				{
					string kind = arrow.From.Province == 0 ? "from no province" : map.IsSea(arrow.From.Province) ? "from the sea"
						: map.Neighbours[place].Contains(arrow.From.Province) ? "from land beside" : "from land further off";
					arrowsFrom[kind] = arrowsFrom.GetValueOrDefault(kind) + 1;
				}
				continue;
			}
			bare++;
			// Where its attackers' land units stood as each engagement began.
			var stood = new SortedSet<string>();
			foreach (int engagement in r.EngagementsOf(b))
			{
				long start = r.Eng(engagement).Start;
				int attacking = r.Camp(engagement, CWikiBattleMap.Attacker);
				foreach ((int unit, int camp) in CWikiBattleMap.Fought(r, engagement))
				{
					if (camp != attacking || r.UnitKind(unit) is EUnitKind.Air or EUnitKind.Navy)
					{
						continue;
					}
					int at = CWikiBattleMap.PlaceAt(r, unit, start);
					var road = r.Road(unit);
					bool made = road.Count > 0 && road[0].Province == place && road[0].Hour >= start - 1 && road[0].Hour <= start + 1;
					bool neighbour = map.Neighbours[place].Contains(at);
					bool edge = at > 0 && (map.Edges[place].Any(e => e.To == at) || map.Edges[at].Any(e => e.To == place));
					string where = made ? "made in the province as it began"
						: at <= 0 ? "nowhere"
						: at == place ? "in the province before"
						: map.IsSea(at) ? (neighbour ? "sea beside" : edge ? "sea by an edge" : "sea further off")
						: neighbour ? "land beside" : edge ? "land by an edge" : "land further off";
					// Landed or dropped into the battle's province up to a day before the engagement began.
					foreach (int row in carried.Where(carriedUnit, unit))
					{
						if (carried[row, carriedLanding] == 1 && carried[row, carriedProvince] == place && carried.Hours[row] <= start && carried.Hours[row] >= start - 24)
						{
							where += r.UnitKind(carried[row, carriedBy]) == EUnitKind.Air ? ", dropped" : ", landed";
						}
					}
					stood.Add(where);
				}
			}
			string reason = stood.Count == 0 ? "no attacking land unit" : string.Join(" + ", stood);
			if (!reasons.TryGetValue(reason, out var list))
			{
				reasons[reason] = list = new List<int>();
			}
			list.Add(b);
		}
		Console.WriteLine($"==== {land} land battles, {mapped} with a map: {arrowed} with an attack's arrow, {bare} with none ({clock.ElapsedMilliseconds} ms)");
		Console.WriteLine($"  arrows: {string.Join(", ", arrowsFrom.OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}"))}");
		foreach ((string reason, List<int> battles) in reasons.OrderByDescending(p => p.Value.Count))
		{
			Console.WriteLine($"  {battles.Count,6}  attackers {reason}: {string.Join(", ", battles.Take(all ? battles.Count : 6).Select(x => $"{x} {r.BattleName(x)}"))}");
			if (details)
			{
				foreach (int b in battles.Where((_, i) => i % Math.Max(1, battles.Count / 4) == 0).Take(4))
				{
					Detail(r, map, b);
				}
			}
		}
	}

	/// <summary>A battle's attackers, each engagement's: each land unit's steps from two days before it began to its start.</summary>
	private static void Detail(CWikiRecord r, CMap map, int battle)
	{
		int place = r.Eng(battle).Province;
		Console.WriteLine($"          {battle} {r.BattleName(battle)} at {place}, {r.EngagementsOf(battle).Count} engagements");
		foreach (int engagement in r.EngagementsOf(battle).Take(3))
		{
			long start = r.Eng(engagement).Start;
			int attacking = r.Camp(engagement, CWikiBattleMap.Attacker);
			foreach ((int unit, int camp) in CWikiBattleMap.Fought(r, engagement).Where(f => f.Camp == attacking && r.UnitKind(f.Unit) is not (EUnitKind.Air or EUnitKind.Navy)).Take(4))
			{
				var road = r.Road(unit);
				string steps = string.Join(" ", road.Where(s => s.Hour >= start - 48 && s.Hour <= start + 2).Select(s => $"{s.Hour - start:+0;-0}h:{s.Province}{(s.Province > 0 && map.IsSea(s.Province) ? "s" : "")}"));
				int at = CWikiBattleMap.PlaceAt(r, unit, start);
				Console.WriteLine($"            e{engagement} {r.UnitKind(unit)} {unit} {r.UnitName(unit)}: at {at}{(at > 0 && map.IsSea(at) ? "s" : "")}, made {(road.Count > 0 ? road[0].Hour - start : 0):+0;-0}h; {steps}");
			}
		}
	}
}
