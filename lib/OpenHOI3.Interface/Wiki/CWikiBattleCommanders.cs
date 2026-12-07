using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A battle's commanders as its infobox names them (<c>docs/mechanics/wiki.md</c>, section 4, <i>Battle</i>): each
/// camp's leaders, the most involved first. A leader's involvement is the stints his units fought - a unit of his
/// fighting in an engagement, one each, by the <c>battle_unit</c> row its leaving or the engagement's end wrote with its
/// leader - in a battle of his service (<see cref="CWikiRecord.LeaderFits"/>). The record keeps no unit's men as it
/// entered, so the stints are what it gives exactly. Of equals, the one the game named a side's leader in more of the
/// engagements - its highest-ranked as each ended - then the one whose units fought first, then the lower id. An
/// engagement still being fought has no rows for the units still in it: the leader the game names for each side now counts
/// one stint there, where none of his units has one. A camp none of whose units had a leader in any engagement has none.
/// </summary>
public static class CWikiBattleCommanders
{
	/// <summary>A battle's commanders of one camp, the most involved first.</summary>
	public static List<int> Of(CWikiRecord r, int battle, int camp) => Ranked(r, r.EngagementsOf(battle), camp);

	/// <summary>
	/// The commanders over a run of engagements in the record's order, the most involved first: of one camp of each, or of
	/// every camp where <paramref name="camp"/> is 0 - a campaign's, whose sides are its countries' and not its battles' camps.
	/// </summary>
	public static List<int> Ranked(CWikiRecord r, IEnumerable<int> engagements, int camp)
	{
		CPlaythroughTable units = r.T("battle_unit");
		int cBattle = CWikiRecord.C(units, "battle"), cUnit = CWikiRecord.C(units, "unit"), cLeader = CWikiRecord.C(units, "leader");
		var tallies = new Dictionary<int, Tally>();
		int order = 0;
		Tally Of(int leader) => tallies.TryGetValue(leader, out Tally? t) ? t : tallies[leader] = new Tally(leader);
		foreach (int n in engagements)
		{
			order++;
			CWikiRecord.CEngagement e = r.Eng(n);
			// A unit once an engagement: a record written before 2026-12-05 may give it two rows in one.
			var seen = new HashSet<int>();
			foreach (int row in units.Where(cBattle, n))
			{
				int leader = units[row, cLeader];
				if (leader == 0 || (camp != 0 && r.UnitCamp(units, row) != camp) || !seen.Add(units[row, cUnit]) || !r.LeaderFits(leader, e.Kind))
				{
					continue;
				}
				Tally t = Of(leader);
				t.Stints++;
				t.First = System.Math.Min(t.First, order);
				t.In = n;
			}
			foreach ((int leader, int side) in new[] { (e.AttackerLeader, 1), (e.DefenderLeader, 2) })
			{
				if (leader == 0 || (camp != 0 && r.Camp(n, side) != camp) || !r.LeaderFits(leader, e.Kind))
				{
					continue;
				}
				Tally t = Of(leader);
				t.Named++;
				// Still being fought: his units still in it have no rows yet.
				if (t.In != n)
				{
					t.Stints++;
					t.First = System.Math.Min(t.First, order);
					t.In = n;
				}
			}
		}
		return tallies.Values.OrderByDescending(t => t.Stints).ThenByDescending(t => t.Named).ThenBy(t => t.First).ThenBy(t => t.Leader)
			.Select(t => t.Leader).ToList();
	}

	/// <summary>A leader's count over the engagements: his stints, the engagements he was named in, the first he fought in.</summary>
	private sealed class Tally
	{
		public Tally(int leader) => Leader = leader;

		public int Leader { get; }
		public int Stints { get; set; }
		public int Named { get; set; }
		public int First { get; set; } = int.MaxValue;

		/// <summary>The last engagement he was counted a stint in.</summary>
		public int In { get; set; }
	}
}
