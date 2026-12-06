using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// The longest siege: of the sieges the Wiki holds (<see cref="CWikiSieges.Sieges"/> - a place of victory points held
/// inside an encirclement for thirty days or more, the same as "List of the longest sieges"), the longest ended, with the
/// siege whose record it took and every siege that held the record; and each siege still going, a developing story.
/// </summary>
public sealed class CWikiSiegePattern : CWikiStoryPattern
{
	public override string Key => "sieges";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_SIEGES", "The longest siege");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_SIEGES_DEF",
		"A siege is a place of victory points held inside an encirclement for thirty days or more, from the day the pocket formed to the day the place changed hands or the pocket ended, as the list of the longest sieges counts them. Of those ended, the longest; a siege held the record if, when it ended, no siege before it had lasted as long. One still going is counted to today.");

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		CWikiWords w = r.Words;
		var sieges = CWikiSieges.Sieges(r);
		List<CWikiRun> Link(CWikiSieges.CSiege s) => new() { new CWikiRun(CWikiSieges.Title(r, s, sieges), CWikiSieges.Address(s)) };
		var over = sieges.Where(s => s.End >= 0).OrderBy(s => s.End).ThenBy(s => s.Pocket).ToList();
		var found = new List<CWikiStory>();
		long longest = over.Count > 0 ? over.Max(s => s.Days) : 0;
		if (over.Count > 0)
		{
			// The record holders, in the order they ended.
			var holders = new List<CWikiSieges.CSiege>();
			foreach (var s in over)
			{
				if (holders.Count == 0 || s.Days > holders[^1].Days)
				{
					holders.Add(s);
				}
			}
			var top = holders[^1];
			bool alone = over.Count(s => s.Days == longest) == 1;
			// Reckoned among the sieges ended: where one still going has lasted as long already, the title says so.
			bool passed = sieges.Any(s => s.End < 0 && s.Days >= longest);
			var story = new CWikiStory(this, "longest", passed ? w.Text("WIKI_STORY_SIEGE_TITLE_ENDED_SINCE", "Longest siege to have ended since $START$", ("START", w.Date(r.Began)))
				: w.Text("WIKI_STORY_SIEGE_TITLE_SINCE", "Longest siege since $START$", ("START", w.Date(r.Began))))
			{
				Hour = top.End,
				Province = top.Province,
			};
			string days = w.Counted(longest, "WIKI_N_DAYS", "day", "days");
			if (alone && over.Count > 1)
			{
				story.Hook.AddRange(w.Runs("WIKI_STORY_SIEGE_HOOK", "the $SIEGE$ lasted $DAYS$, $TOLD$", ("SIEGE", Link(top)), ("DAYS", Plain(days)),
					("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_SIEGE_TOLD_SINCE", "longer than any other siege that has ended since $START$", ("START", w.Date(r.Began)))))));
			}
			string span = w.Span(top.Formed, top.End);
			story.Telling.Add(w.Runs(over.Count == 1 ? "WIKI_STORY_SIEGE_1_ONLY_SINCE" : alone ? "WIKI_STORY_SIEGE_1_SINCE" : "WIKI_STORY_SIEGE_1_SHARED_SINCE",
				over.Count == 1 ? "The only siege to have ended since $START$ is the $SIEGE$, which lasted $DAYS$ ($SPAN$)."
					: alone ? "The longest of the $N$ sieges that have ended since $START$ is the $SIEGE$, which lasted $DAYS$ ($SPAN$)."
					: "The $SIEGE$ ($SPAN$) lasted $DAYS$, as long as any of the $N$ sieges that have ended since $START$.",
				("START", Plain(w.Date(r.Began))), ("SIEGE", Link(top)), ("DAYS", Plain(days)), ("SPAN", Plain(span)), ("N", Plain(w.Count(over.Count)))));
			if (holders.Count > 1)
			{
				var before = holders[^2];
				story.Telling.Add(w.Runs("WIKI_STORY_SIEGE_TOOK", "As it ended it took the record from the $BEFORE$, which had lasted $DAYS$.", ("BEFORE", Link(before)),
					("DAYS", Plain(w.Counted(before.Days, "WIKI_N_DAYS", "day", "days")))));
			}
			if (holders.Count > 2)
			{
				var timeline = new CWikiTimeline();
				foreach (var s in holders)
				{
					timeline.Entries.Add(new CWikiEntry(w.ShortDate(s.End), w.Runs("WIKI_STORY_SIEGE_HELD", "The $SIEGE$ ended after $DAYS$.", ("SIEGE", Link(s)),
						("DAYS", Plain(w.Counted(s.Days, "WIKI_N_DAYS", "day", "days"))))));
				}
				var section = new CWikiSection(w.Text("WIKI_STORY_SIEGE_HOLDERS_HEADING", "Holders of the record"));
				section.Blocks.Add(new CWikiBlock { Timeline = timeline });
				story.Sections.Add(section);
			}
			var list = new CWikiSection(w.Text("WIKI_STORY_SEE_ALSO", "See also"));
			list.Text(new List<CWikiRun> { new(w.Text("WIKI_LIST_SIEGES", "List of the longest sieges"), new CWikiAddress(EWikiKind.List, "longest-sieges")) });
			story.Sections.Add(list);
			story.Subjects.Add(CWikiSieges.Address(top));
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_SIEGE", "Siege"), Value = Link(top) });
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_DAYS", "Days"), Value = Plain(CWikiWords.Figure(longest)) });
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_SIEGES", "Sieges ended"), Value = Plain(CWikiWords.Figure(over.Count)) });
			found.Add(story);
		}
		// Each siege still going, longest first: told on its own page.
		foreach (var s in sieges.Where(s => s.End < 0).OrderByDescending(s => s.Days))
		{
			var line = Join(Link(s), w.Runs("WIKI_STORY_SIEGE_DEVELOPING", ": $DAYS$ so far", ("DAYS", Plain(w.Counted(s.Days, "WIKI_N_DAYS", "day", "days")))));
			if (longest > 0)
			{
				line.AddRange(w.Runs(s.Days > longest ? "WIKI_STORY_SIEGE_PASSED" : "WIKI_STORY_SIEGE_RECORD",
					s.Days > longest ? "; no siege that has ended lasted as long" : "; the longest lasted $DAYS$", ("DAYS", Plain(CWikiWords.Figure(longest)))));
			}
			found.Add(new CWikiStory(this, s.Pocket.ToString(), CWikiSieges.Title(r, s, sieges))
			{
				Hour = s.Formed,
				Open = true,
				Weight = s.Days,
				Developing = line,
				Link = CWikiSieges.Address(s),
			});
		}
		return found;
	}

	/// <summary>A siege is told on its pocket's page (<see cref="CWikiSieges.Address"/>).</summary>
	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Pocket };
}
