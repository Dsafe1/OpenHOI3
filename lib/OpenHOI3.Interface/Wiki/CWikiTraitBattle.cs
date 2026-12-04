using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The battle a commander earned a trait in (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*). A battle earns
/// a trait as its hours are counted - when a unit leaves a side, and as the battle ends (<c>docs/mechanics/leaders.md</c>,
/// section 11) - so the hour <c>leader_trait</c> told it in is an hour of a battle of the trait's kind he was fighting:
/// one of his battles (<see cref="CWikiRecord.LeaderBattles"/>) with an engagement of a kind
/// <c>common/gainable_traits.txt</c> earns it in, begun by that hour and not ended before it. Named only where exactly one
/// battle is; a trait no battle earns, given by a script or his history, has none.
/// </summary>
public static class CWikiTraitBattle
{
	/// <summary>The battle a leader earned a trait in at an hour, or 0 where the record does not tie it to one.</summary>
	public static int EarnedIn(CWikiRecord r, int leader, string key, long hour)
	{
		var kinds = r.State.GainableTraits.All.Where(g => g.Trait.Key == key).Select(g => g.Combat).ToHashSet();
		if (kinds.Count == 0)
		{
			return 0;
		}
		var found = new HashSet<int>();
		foreach ((int battle, var b) in r.LeaderBattles(leader))
		{
			foreach (int engagement in b.Engagements)
			{
				var e = r.Eng(engagement);
				if (kinds.Contains(e.Kind) && e.Start <= hour && hour <= e.End)
				{
					found.Add(battle);
				}
			}
		}
		return found.Count == 1 ? found.First() : 0;
	}

	/// <summary>When a trait was earned, for the leader's page: "3 May 1941", or "3 May 1941, in the Battle of Sedan".</summary>
	public static List<CWikiRun> When(CWikiRecord r, int leader, string key, long hour)
	{
		var runs = Plain(r.Words.Date(hour));
		runs.AddRange(In(r, leader, key, hour));
		return runs;
	}

	/// <summary>", in the Battle of Sedan", or nothing where the record does not tie the trait to one battle.</summary>
	public static List<CWikiRun> In(CWikiRecord r, int leader, string key, long hour)
	{
		int battle = EarnedIn(r, leader, key, hour);
		return battle == 0 ? new List<CWikiRun>() : r.Words.Runs("WIKI_TRAIT_IN_BATTLE", ", in the $BATTLE$", ("BATTLE", Battle(r, battle)));
	}
}
