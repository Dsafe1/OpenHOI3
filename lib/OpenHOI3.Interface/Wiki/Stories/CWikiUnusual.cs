using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// The unusual battles: land battles that no other land battle of the playthrough matches in what is told of them - who
/// won, the ground, the weather and the hour as the first engagement began. For each, the fewest of those facts that
/// no other battle shares; ranked by how many battles each fact alone would let in, so that a battle set apart by common
/// facts comes before one set apart by a rare one (after Kreminski's "Select the Unexpected"). The rank is never shown:
/// a battle is told only as "the only one".
/// </summary>
public static class CWikiUnusual
{
	/// <summary>A fact of a battle: its kind - 0 the victor, 1 the ground, 2 the weather, 3 the hour - and its value.</summary>
	private readonly record struct CFact(int Kind, int Value);

	/// <summary>The unusual battles, the most unusual first: each battle and the facts no other battle shares, as words ("won by its attackers in the mountains, in snow, at night").</summary>
	public static List<(int Battle, List<CWikiRun> Words, int Of)> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		var battles = r.AllBattles().Where(b => r.Eng(b).Kind == ECombatKind.Land && r.BattleOver(b)).OrderBy(b => b).ToList();
		var terrains = new Dictionary<string, int>();
		var told = new Dictionary<int, List<CFact>>();
		foreach (int b in battles)
		{
			var first = r.Eng(b);
			var list = new List<CFact>();
			int victor = facts.Victor(b);
			if (victor != 0)
			{
				list.Add(new CFact(0, victor));
			}
			string? terrain = first.Province > 0 && first.Province < r.State.Provinces.Count ? r.State.Province(first.Province).Terrain?.Name : null;
			if (terrain is not null && r.TerrainPhrase(first.Province).Length > 0)
			{
				if (!terrains.TryGetValue(terrain, out int t))
				{
					terrains[terrain] = t = terrains.Count;
				}
				list.Add(new CFact(1, t));
			}
			if (first.Weather is >= 4 and <= 7)
			{
				list.Add(new CFact(2, first.Weather));
			}
			if (first.Night == 1)
			{
				list.Add(new CFact(3, 1));
			}
			told[b] = list;
		}
		var single = new Dictionary<CFact, int>();
		foreach (var list in told.Values)
		{
			foreach (CFact f in list)
			{
				single[f] = single.GetValueOrDefault(f) + 1;
			}
		}
		// How many battles hold each set of facts, every subset of each battle's counted.
		var sets = new Dictionary<string, int>();
		static string KeyOf(IEnumerable<CFact> set) => string.Join(",", set.Select(f => f.Kind + ":" + f.Value));
		static IEnumerable<List<CFact>> Subsets(List<CFact> list)
		{
			for (int mask = 1; mask < 1 << list.Count; mask++)
			{
				yield return Enumerable.Range(0, list.Count).Where(i => (mask & (1 << i)) != 0).Select(i => list[i]).ToList();
			}
		}
		foreach (var list in told.Values)
		{
			foreach (var set in Subsets(list))
			{
				string key = KeyOf(set);
				sets[key] = sets.GetValueOrDefault(key) + 1;
			}
		}
		var found = new List<(int Battle, List<CFact> Set, double Expected)>();
		foreach ((int b, var list) in told)
		{
			// The fewest facts no other battle shares - two at least, one alone being a rarity of the ground, not of the battle.
			var unique = Subsets(list).Where(s => s.Count >= 2 && sets[KeyOf(s)] == 1).OrderBy(s => s.Count)
				.ThenByDescending(s => s.Aggregate(1.0, (p, f) => p * single[f] / battles.Count)).FirstOrDefault();
			if (unique is null)
			{
				continue;
			}
			double expected = unique.Aggregate((double)battles.Count, (p, f) => p * single[f] / battles.Count);
			found.Add((b, unique, expected));
		}
		return found.OrderByDescending(f => f.Expected).ThenBy(f => f.Battle)
			.Select(f => (f.Battle, Words(r, f.Battle, f.Set), battles.Count)).ToList();
	}

	/// <summary>The facts in words, in a sentence's order: who won, the ground, the weather, the hour.</summary>
	private static List<CWikiRun> Words(CWikiRecord r, int battle, List<CFact> set)
	{
		CWikiWords w = r.Words;
		var parts = new List<string>();
		foreach (CFact f in set.OrderBy(f => f.Kind))
		{
			parts.Add(f.Kind switch
			{
				0 => f.Value == 1 ? w.Text("WIKI_UNUSUAL_ATTACKERS", "won by its attackers") : w.Text("WIKI_UNUSUAL_DEFENDERS", "won by its defenders"),
				1 => r.TerrainPhrase(r.Eng(battle).Province),
				2 => f.Value switch
				{
					4 => w.Text("WIKI_SKY_4", "in rain"),
					5 => w.Text("WIKI_SKY_5", "in a storm"),
					6 => w.Text("WIKI_SKY_6", "in snow"),
					_ => w.Text("WIKI_SKY_7", "in a blizzard"),
				},
				_ => w.Text("WIKI_UNUSUAL_NIGHT", "at night"),
			});
		}
		// "won by its attackers in the mountains, in snow, at night": the victor runs into the first place, the rest by commas.
		string text = set.Any(f => f.Kind == 0) && parts.Count > 1
			? parts[0] + " " + string.Join(", ", parts.Skip(1))
			: string.Join(", ", parts);
		return Plain(text);
	}
}
