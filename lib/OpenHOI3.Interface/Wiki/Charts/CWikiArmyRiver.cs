using System.Collections.Generic;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// The world's armies as a river of nations (<c>wiki.md</c>, section 4, *Countries*), beside its industry and drawn the
/// same way (<see cref="CWikiIndustryRiver"/>): each country's men under arms on the first of each month - its divisions'
/// strength in the record's month rows of units (<c>unit_month</c>), a point of a brigade's strength a hundred men, the
/// figure of a country's own page and its "Men under arms" - the forty with the most at their peak streams of their
/// own, the rest together in grey.
/// </summary>
public static class CWikiArmyRiver
{
	public static void Add(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("unit_month");
		int owner = CWikiRecord.C(units, "owner"), unit = CWikiRecord.C(units, "unit"), strength = CWikiRecord.C(units, "strength");
		// Summed in thousandths of a point by month and owner's code, made men once a sum, as a country's page sums them.
		var sums = new SortedDictionary<long, Dictionary<int, long>>();
		for (int row = 0; row < units.Count; row++)
		{
			if (!r.IsDivision(units[row, unit]))
			{
				continue;
			}
			var at = sums.TryGetValue(units.Hours[row], out var m) ? m : sums[units.Hours[row]] = new Dictionary<int, long>();
			at[units[row, owner]] = at.GetValueOrDefault(units[row, owner]) + units[row, strength];
		}
		var byMonth = new SortedDictionary<long, Dictionary<string, long>>();
		foreach ((long hour, var owners) in sums)
		{
			var men = byMonth[hour] = new Dictionary<string, long>();
			foreach ((int code, long sum) in owners)
			{
				string tag = r.Text(code);
				if (sum / 10 > 0 && tag.Length > 0)
				{
					men[tag] = men.GetValueOrDefault(tag) + sum / 10;
				}
			}
		}
		var section = CWikiIndustryRiver.River(r, byMonth, w.Text("WIKI_MEN", "men"), w.Text("WIKI_STAT_ARMY_RIVER", "Army sizes of the world"),
			w.Text("WIKI_NOTE_ARMY_RIVER", "On the first of each month, each country's men under arms - its divisions' strength, a point of a brigade's strength a hundred men - stacked about a middle line and smoothed between the months. The forty with the most at their peak are streams of their own, in their map colours; the others run together in grey."),
			w.Text("WIKI_NOTE_ARMY_RIVER_ALL", "On the first of each month, each country's men under arms - its divisions' strength, a point of a brigade's strength a hundred men - stacked about a middle line and smoothed between the months, in their map colours."));
		if (section is not null)
		{
			page.Statistics.Add(section);
		}
	}
}
