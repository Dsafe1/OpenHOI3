using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Every link of a page led elsewhere, or taken off: what a past page does to lead its links to the same day
/// (<see cref="CWikiAsOf.Date"/>), and what the rule on the Wiki's intelligence does to a link to a page the reader
/// may not open (<c>wiki.md</c>, section 10) - its words kept, its link gone.
/// </summary>
public static class CWikiRelink
{
	/// <summary>
	/// Each link of <paramref name="page"/> - in its runs, tables, timelines, lists, folds, headlines and cards, its
	/// infobox, hatnotes, sections and footer, its line of categories and its revision header's steps - given to
	/// <paramref name="map"/>: the link it returns put in its place, and none where it returns null.
	/// </summary>
	public static void Each(CWikiPage page, Func<CWikiAddress, CWikiAddress?> map)
	{
		void Runs(List<CWikiRun>? runs)
		{
			if (runs is null)
			{
				return;
			}
			for (int i = 0; i < runs.Count; i++)
			{
				if (runs[i].Link is { } link && map(link) is var to && to != link)
				{
					runs[i] = runs[i] with { Link = to };
				}
			}
		}
		void Blocks(IEnumerable<CWikiBlock> blocks)
		{
			foreach (CWikiBlock block in blocks)
			{
				Runs(block.Paragraph);
				Runs(block.Headline?.Runs);
				if (block.Table is { } table)
				{
					foreach (var row in table.Rows)
					{
						row.Cells.ForEach(Runs);
					}
				}
				if (block.Timeline is { } timeline)
				{
					for (int i = 0; i < timeline.Entries.Count; i++)
					{
						Runs(timeline.Entries[i].Runs);
						if (timeline.Entries[i].WhenLink is { } when && map(when) is var to && to != when)
						{
							timeline.Entries[i] = timeline.Entries[i] with { WhenLink = to };
						}
					}
				}
				if (block.List is { } list)
				{
					list.Items.ForEach(Runs);
				}
				if (block.Fold is { } fold)
				{
					if (fold.Link is { } heading)
					{
						fold.Link = map(heading);
					}
					Blocks(fold.Blocks);
				}
				if (block.Card is { } card)
				{
					Each(card, map);
				}
			}
		}
		Runs(page.From);
		Runs(page.Lead);
		page.Hatnotes.ForEach(Runs);
		foreach (CWikiInfoRow row in page.Infobox)
		{
			Runs(row.Value);
			Runs(row.Left);
			Runs(row.Right);
		}
		foreach (CWikiSection section in page.Sections.Concat(page.Statistics).Concat(page.Trivia))
		{
			Blocks(section.Blocks);
		}
		Blocks(page.Footer);
		Runs(page.Categories);
		Runs(page.Revision?.Title);
		Runs(page.Revision?.Steps);
	}
}
