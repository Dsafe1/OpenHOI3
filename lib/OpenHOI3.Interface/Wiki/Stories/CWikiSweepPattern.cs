using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A commander who beat one opponent every time they met: four meetings or more, as the record book counts two
/// commanders' meetings (<see cref="CWikiRivals.Opponents"/>) - the same "met" and "won" as the Rivals of a commander's
/// Trivia chapter and the battles between them (<see cref="CWikiVersusPage"/>), so the figures agree - and the first's
/// side won each. A head-to-head won and lost is the Trivia chapter's; this pattern tells only the clean sweeps, and on
/// no commander's page.
/// </summary>
public sealed class CWikiSweepPattern : CWikiStoryPattern
{
	/// <summary>The fewest meetings.</summary>
	public const int LeastMeetings = 4;

	public override string Key => "sweeps";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_SWEEPS", "Commanders who beat one opponent every time");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_SWEEPS_DEF",
		"Two commanders met where they fought in opposing camps of one battle, each having led a side in it or a unit under each having fought there, as a commander's rivals are counted; one beat the other where his camp won the battle. Told here: two who met four times or more, one winning every meeting.");

	public override bool OnSubjectPages => false;

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		CWikiWords w = r.Words;
		CWikiRecordBook book = r.Book;
		var found = new List<CWikiStory>();
		foreach (int winner in book.Leaders().OrderBy(l => l))
		{
			// One who won fewer battles than a sweep's meetings has none: his opponents are not counted.
			if (book.LeaderBouts(winner).Count(b => b.Result > 0) < LeastMeetings)
			{
				continue;
			}
			string id = winner.ToString(CultureInfo.InvariantCulture);
			foreach (CWikiRival o in CWikiRivals.Opponents(book, 'L', id).Where(o => o.Met >= LeastMeetings && o.Won == o.Met))
			{
				int loser = int.Parse(o.Id, CultureInfo.InvariantCulture);
				var battles = book.LeaderBouts(winner).Where(b => book.LeadersIn(b.Battle).TryGetValue(loser, out int camp) && camp != b.Camp)
					.OrderBy(b => b.Start).ToList();
				if (battles.Count == 0)
				{
					continue;
				}
				var story = new CWikiStory(this, $"{winner}-{loser}", w.Text("WIKI_STORY_SWEEP_TITLE", "$A$ against $B$", ("A", r.Leader(winner)), ("B", r.Leader(loser))))
				{
					Hour = battles[^1].End,
				};
				story.Hook.AddRange(w.Runs("WIKI_STORY_SWEEP_HOOK", "$A$ beat $B$ $TOLD$", ("A", Leader(r, winner)), ("B", Leader(r, loser)),
					("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_SWEEP_TOLD", "in all $N$ of their meetings in battle", ("N", w.Count(o.Met)))))));
				int from = CWikiRecord.DateOf(battles[0].Start).Year, to = CWikiRecord.DateOf(battles[^1].End).Year;
				story.Telling.Add(w.Runs(from == to ? "WIKI_STORY_SWEEP_1_YEAR" : "WIKI_STORY_SWEEP_1",
					from == to ? "$A$ and $B$ met in $N$ battles in $FROM$, and $A2$'s side won every one: the first was the $FIRST$, the last the $LAST$."
						: "$A$ and $B$ met in $N$ battles between $FROM$ and $TO$, and $A2$'s side won every one: the first was the $FIRST$, the last the $LAST$.",
					("A", Leader(r, winner)), ("B", Leader(r, loser)), ("N", Plain(w.Count(o.Met))), ("FROM", Plain(from.ToString(CultureInfo.InvariantCulture))),
					("TO", Plain(to.ToString(CultureInfo.InvariantCulture))), ("A2", Plain(r.Leader(winner))), ("FIRST", Battle(r, battles[0].Battle)),
					("LAST", Battle(r, battles[^1].Battle))));
				var section = new CWikiSection(w.Text("WIKI_STORY_SWEEP_MEETINGS", "Their battles"));
				section.Text(new List<CWikiRun> { new(w.Text("WIKI_VERSUS_TITLE", "Battles between $A$ and $B$", ("A", r.Leader(winner)), ("B", r.Leader(loser))),
					CWikiVersusPage.Address('L', id, o.Id)) });
				story.Sections.Add(section);
				story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_WINNER", "Won every time"), Value = Leader(r, winner) });
				story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_OPPONENT", "Opponent"), Value = Leader(r, loser) });
				story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_MEETINGS", "Meetings"), Value = Plain(CWikiWords.Figure(o.Met)) });
				story.Subjects.Add(new CWikiAddress(EWikiKind.Leader, id));
				story.Subjects.Add(new CWikiAddress(EWikiKind.Leader, o.Id));
				found.Add(story);
			}
		}
		return found.OrderBy(s => s.Hour).ToList();
	}
}
