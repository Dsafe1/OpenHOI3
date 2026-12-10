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
	internal readonly record struct CFact(int Kind, int Value);

	/// <summary>The unusual battles, the most unusual first: each battle and the facts no other battle shares, as words ("won by its attackers in the mountains, in snow, at night").</summary>
	public static List<(int Battle, List<CWikiRun> Words, int Of)> Find(CWikiRecord r, CWikiStoryFacts facts) => Find(r, facts, null, null, out _);

	/// <summary>
	/// The unusual battles, as <see cref="Find(CWikiRecord, CWikiStoryFacts)"/> finds them, from what a sifting before kept
	/// (<paramref name="was"/>): a battle's facts kept where it was settled then and untouched since,
	/// every other battle over now told again; the counts of each fact and each set of facts moved by them; and the battles
	/// with a set no other has found among those holding a set held once. Sifted whole where that cannot be told so.
	/// </summary>
	/// <param name="touched">The battles whose engagements were placed again or begun since, or whose units' rows grew; null where unknown.</param>
	internal static List<(int Battle, List<CWikiRun> Words, int Of)> Find(CWikiRecord r, CWikiStoryFacts facts, CWikiUnusualKept? was, IReadOnlySet<int>? touched,
		out CWikiUnusualKept now)
	{
		var battles = r.AllBattles().Where(b => r.Eng(b).Kind == ECombatKind.Land && r.BattleOver(b)).OrderBy(b => b).ToList();
		// A battle's facts hold for good where it was settled as they were told - over, and two days past its end, the ground
		// taken in them its attackers' victory - and none of its engagements or units' rows was touched since.
		long hour = was?.Hour ?? 0;
		bool Kept(int b) => !touched!.Contains(b) && r.BattleOverAt(b) <= hour && r.BattleEnd(b) + 48 < hour;
		now = was is not null && touched is not null && Grow(r, facts, was, Kept, battles) ? was : Whole(r, facts, battles);
		now.Hour = r.Now;
		var found = new List<(int Battle, List<CFact> Set, double Expected)>();
		var sets = now.Sets;
		var single = now.Single;
		foreach (int b in now.Holders.Where(p => sets[p.Key] == 1).Select(p => p.Value[0]).Distinct())
		{
			var list = now.Told[b];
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

	/// <summary>A battle's facts: its victor, the ground it was fought on where a page names it, a sky of rain or snow, the night.</summary>
	private static List<CFact> FactsOf(CWikiRecord r, CWikiStoryFacts facts, int b, Dictionary<string, int> terrains)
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
		return list;
	}

	/// <summary>Every battle over told, in the order of their numbers: its facts, and every set of them counted.</summary>
	private static CWikiUnusualKept Whole(CWikiRecord r, CWikiStoryFacts facts, List<int> battles)
	{
		var kept = new CWikiUnusualKept();
		foreach (int b in battles)
		{
			Add(kept, b, FactsOf(r, facts, b, kept.Terrains));
		}
		return kept;
	}

	/// <summary>
	/// The battles over told again where they were not kept, and those over since told; false where a set's holders were
	/// lost - one held by more battles than are kept before is held by as many as are now, and which they are is not known.
	/// </summary>
	private static bool Grow(CWikiRecord r, CWikiStoryFacts facts, CWikiUnusualKept was, System.Func<int, bool> kept, List<int> battles)
	{
		var over = new HashSet<int>(battles);
		foreach (int b in was.Told.Keys.Where(b => !kept(b) || !over.Contains(b)).ToList())
		{
			// Told again the same - most are - it moves no count.
			if (over.Contains(b) && FactsOf(r, facts, b, was.Terrains).SequenceEqual(was.Told[b]))
			{
				continue;
			}
			if (!Remove(was, b))
			{
				return false;
			}
		}
		foreach (int b in battles)
		{
			if (!was.Told.ContainsKey(b))
			{
				Add(was, b, FactsOf(r, facts, b, was.Terrains));
			}
		}
		return true;
	}

	/// <summary>A battle's facts counted: each fact, and each set of them, its holders kept while few hold it (<see cref="CWikiUnusualKept.HoldersKept"/>).</summary>
	private static void Add(CWikiUnusualKept kept, int b, List<CFact> list)
	{
		kept.Told[b] = list;
		foreach (CFact f in list)
		{
			kept.Single[f] = kept.Single.GetValueOrDefault(f) + 1;
		}
		foreach (var set in Subsets(list))
		{
			string key = KeyOf(set);
			int count = kept.Sets.GetValueOrDefault(key) + 1;
			kept.Sets[key] = count;
			if (count == 1)
			{
				kept.Holders[key] = new List<int> { b };
			}
			else if (count <= CWikiUnusualKept.HoldersKept)
			{
				kept.Holders[key].Add(b);
			}
			else
			{
				kept.Holders.Remove(key);
			}
		}
	}

	/// <summary>A battle's facts taken out of the counts; false where a set held by more than are kept is held by as many as are now, whose holders are not known.</summary>
	private static bool Remove(CWikiUnusualKept kept, int b)
	{
		List<CFact> list = kept.Told[b];
		kept.Told.Remove(b);
		foreach (CFact f in list)
		{
			if (--kept.Single[f] == 0)
			{
				kept.Single.Remove(f);
			}
		}
		foreach (var set in Subsets(list))
		{
			string key = KeyOf(set);
			int count = kept.Sets[key] - 1;
			if (count == 0)
			{
				kept.Sets.Remove(key);
				kept.Holders.Remove(key);
				continue;
			}
			kept.Sets[key] = count;
			if (count == CWikiUnusualKept.HoldersKept)
			{
				return false;
			}
			if (count < CWikiUnusualKept.HoldersKept)
			{
				kept.Holders[key].Remove(b);
			}
		}
		return true;
	}

	internal static string KeyOf(IEnumerable<CFact> set) => string.Join(",", set.Select(f => f.Kind + ":" + f.Value));

	private static IEnumerable<List<CFact>> Subsets(List<CFact> list)
	{
		for (int mask = 1; mask < 1 << list.Count; mask++)
		{
			yield return Enumerable.Range(0, list.Count).Where(i => (mask & (1 << i)) != 0).Select(i => list[i]).ToList();
		}
	}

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
