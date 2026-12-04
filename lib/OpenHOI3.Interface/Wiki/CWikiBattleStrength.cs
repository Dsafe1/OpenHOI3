using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The most men each camp of a land battle had at the start of any day of its fighting (<c>docs/mechanics/wiki.md</c>,
/// section 5, <i>Battle</i>): the largest of its sides' <c>battle_day</c> rows over every engagement of the battle, the
/// first day's being its opening. A side's last row of an engagement, taken as the engagement ended, is not the start of a
/// day and is passed over. Exact for what it says, or none: where an engagement of the battle has no rows - a save from
/// before they were kept, a battle that was being fought as such a save was loaded, or on a past day one still being
/// fought, whose rows are written as it ends - the most over the rest would claim more than is known.
/// </summary>
public static class CWikiBattleStrength
{
	/// <summary>Each camp's most, in thousandths of strength as the record keeps it (a tenth of it men); null where not known.</summary>
	public static long[]? Most(CWikiRecord r, IReadOnlyList<int> engagements)
	{
		if (r.Record.TableNamed("battle_day") is null)
		{
			return null;
		}
		CPlaythroughTable day = r.T("battle_day");
		int cSide = CWikiRecord.C(day, "side"), cStrength = CWikiRecord.C(day, "strength");
		var most = new long[2];
		foreach (int n in engagements)
		{
			List<int> rows = day.Where(CWikiRecord.C(day, "battle"), n);
			if (rows.Count > 0)
			{
				// Each side's last row is its end's.
				int last1 = -1, last2 = -1;
				foreach (int row in rows)
				{
					if (day[row, cSide] == 1)
					{
						last1 = row;
					}
					else
					{
						last2 = row;
					}
				}
				foreach (int row in rows)
				{
					if (row != last1 && row != last2)
					{
						int camp = r.Camp(n, day[row, cSide]) - 1;
						most[camp] = Math.Max(most[camp], day[row, cStrength]);
					}
				}
				continue;
			}
			if (r.Past || r.Record.OpenAnalysisOf(n) is not { } open || open.Days.Count == 0)
			{
				return null;
			}
			// Being fought: every row so far is a day's start.
			foreach (CPlaythroughBattleAnalysis.CDay d in open.Days)
			{
				int camp = r.Camp(n, d.Side) - 1;
				most[camp] = Math.Max(most[camp], d.Strength);
			}
		}
		return most;
	}
}
