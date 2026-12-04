using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// An encirclement still holding: a developing story with no page of its own - its pocket's page tells it - its line
/// the divisions cut off as it formed, the days since, and the longest an encirclement that has ended lasted.
/// </summary>
public sealed class CWikiPocketPattern : CWikiStoryPattern
{
	public override string Key => "pockets";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_POCKETS", "Encirclements holding");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_POCKETS_DEF",
		"An encirclement that has not ended: its divisions as it formed, and its days from the day it formed to today, as its page counts them. The longest is of those that have ended.");

	public override bool OnSubjectPages => false;

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable started = r.T("pocket_started"), ended = r.T("pocket_ended");
		int cPocket = CWikiRecord.C(started, "pocket"), cFormed = CWikiRecord.C(started, "formed");
		var ends = new Dictionary<int, long>();
		for (int row = 0; row < ended.Count; row++)
		{
			ends[ended[row, CWikiRecord.C(ended, "pocket")]] = ended.Hours[row];
		}
		long longest = 0;
		for (int row = 0; row < started.Count; row++)
		{
			if (ends.TryGetValue(started[row, cPocket], out long end))
			{
				longest = System.Math.Max(longest, CWikiRecord.Days(started[row, cFormed], end));
			}
		}
		var found = new List<CWikiStory>();
		// A pocket whose place is under a siege still going is told as the siege (CWikiSiegePattern), once.
		var besieged = CWikiSiegePage.Sieges(r).Where(s => s.End < 0).Select(s => s.Pocket).ToHashSet();
		for (int row = 0; row < started.Count; row++)
		{
			int pocket = started[row, cPocket];
			if (ends.ContainsKey(pocket) || besieged.Contains(pocket))
			{
				continue;
			}
			long formed = started[row, cFormed];
			long days = CWikiRecord.Days(formed, r.State.TotalHours);
			int divisions = started[row, CWikiRecord.C(started, "divisions")];
			var line = Join(new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket, pocket.ToString())) },
				w.Runs("WIKI_STORY_POCKET_DEVELOPING", ": $D$ cut off for $DAYS$", ("D", Plain(w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions"))),
					("DAYS", Plain(w.Counted(days, "WIKI_N_DAYS", "day", "days")))));
			if (longest > 0)
			{
				line.AddRange(w.Runs(days > longest ? "WIKI_STORY_POCKET_PASSED" : "WIKI_STORY_POCKET_LONGEST",
					days > longest ? "; no encirclement that has ended lasted as long" : "; the longest lasted $DAYS$", ("DAYS", Plain(CWikiWords.Figure(longest)))));
			}
			found.Add(new CWikiStory(this, pocket.ToString(), CWikiPocketPage.Name(r, row))
			{
				Hour = formed,
				Open = true,
				Weight = days,
				Developing = line,
				Link = new CWikiAddress(EWikiKind.Pocket, pocket.ToString()),
			});
		}
		return found;
	}
}
