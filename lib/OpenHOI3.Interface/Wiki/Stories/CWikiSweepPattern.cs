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

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts) => Find(r, facts, new CWikiStoryGrowth());

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts, CWikiStoryGrowth growth)
	{
		CWikiRecordBook book = r.Book;
		// Each winner's sweeps: those of the commanders whose bouts the book made again found again, the rest as they were.
		var kept = new CWikiSweepKept { Book = book.Token };
		Dictionary<(int, string), (CWikiStory Story, int First, int Last)>? told = null;
		if (growth.Was is CWikiSweepKept was && ReferenceEquals(was.Book, book.GrownFrom) && book.ChangedLeaders is { } changed)
		{
			growth.Grew = true;
			foreach ((int winner, var sweeps) in was.Found)
			{
				if (!changed.Contains(winner))
				{
					kept.Found[winner] = sweeps;
				}
			}
			// A story of a commander whose bouts stand as they were, naming battles whose titles stand, is told as it was.
			if (growth.Renamed is { } renamed)
			{
				told = was.Told;
				foreach (var key in told.Keys.Where(k => changed.Contains(k.Item1) || renamed.Contains(told[k].First) || renamed.Contains(told[k].Last)).ToList())
				{
					told.Remove(key);
				}
			}
			foreach (int winner in changed)
			{
				if (Sweeps(book, winner) is { Count: > 0 } sweeps)
				{
					kept.Found[winner] = sweeps;
				}
			}
		}
		else
		{
			foreach (int winner in book.Leaders().OrderBy(l => l))
			{
				if (Sweeps(book, winner) is { Count: > 0 } sweeps)
				{
					kept.Found[winner] = sweeps;
				}
			}
		}
		growth.Now = r.Past ? null : kept;
		var found = new List<CWikiStory>();
		foreach ((int winner, var sweeps) in kept.Found)
		{
			foreach ((string loser, int met) in sweeps)
			{
				if (told?.GetValueOrDefault((winner, loser)) is { Story: not null } known)
				{
					found.Add(known.Story);
					kept.Told[(winner, loser)] = known;
				}
				else if (Tell(r, book, winner, loser, met, out int first, out int last) is { } story)
				{
					found.Add(story);
					kept.Told[(winner, loser)] = (story, first, last);
				}
			}
		}
		return found.OrderBy(s => s.Hour).ToList();
	}

	/// <summary>A commander's opponents he beat every time they met, four times or more, in the order of his rivals.</summary>
	private static List<(string Loser, int Met)> Sweeps(CWikiRecordBook book, int winner)
	{
		var sweeps = new List<(string, int)>();
		// One who won fewer battles than a sweep's meetings has none: his opponents are not counted.
		if (book.LeaderBouts(winner).Count(b => b.Result > 0) < LeastMeetings)
		{
			return sweeps;
		}
		string id = winner.ToString(CultureInfo.InvariantCulture);
		foreach (CWikiRival o in CWikiRivals.Opponents(book, 'L', id).Where(o => o.Met >= LeastMeetings && o.Won == o.Met))
		{
			sweeps.Add((o.Id, o.Met));
		}
		return sweeps;
	}

	/// <summary>A sweep's story, and the first and last battles it names; null where the two met in none.</summary>
	private CWikiStory? Tell(CWikiRecord r, CWikiRecordBook book, int winner, string lost, int met, out int first, out int last)
	{
		(first, last) = (0, 0);
		CWikiWords w = r.Words;
		string id = winner.ToString(CultureInfo.InvariantCulture);
		int loser = int.Parse(lost, CultureInfo.InvariantCulture);
		var battles = book.LeaderBouts(winner).Where(b => book.LeadersIn(b.Battle).TryGetValue(loser, out int camp) && camp != b.Camp)
			.OrderBy(b => b.Start).ToList();
		if (battles.Count == 0)
		{
			return null;
		}
		(first, last) = (battles[0].Battle, battles[^1].Battle);
		var story = new CWikiStory(this, $"{winner}-{loser}", w.Text("WIKI_STORY_SWEEP_TITLE", "$A$ against $B$", ("A", r.Leader(winner)), ("B", r.Leader(loser))))
		{
			Hour = battles[^1].End,
		};
		story.Hook.AddRange(w.Runs("WIKI_STORY_SWEEP_HOOK", "$A$ beat $B$ $TOLD$", ("A", Leader(r, winner)), ("B", Leader(r, loser)),
			("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_SWEEP_TOLD", "in all $N$ of their meetings in battle", ("N", w.Count(met)))))));
		int from = CWikiRecord.DateOf(battles[0].Start).Year, to = CWikiRecord.DateOf(battles[^1].End).Year;
		story.Telling.Add(w.Runs(from == to ? "WIKI_STORY_SWEEP_1_YEAR" : "WIKI_STORY_SWEEP_1",
			from == to ? "$A$ and $B$ met in $N$ battles in $FROM$, and $A2$'s side won every one: the first was the $FIRST$, the last the $LAST$."
				: "$A$ and $B$ met in $N$ battles between $FROM$ and $TO$, and $A2$'s side won every one: the first was the $FIRST$, the last the $LAST$.",
			("A", Leader(r, winner)), ("B", Leader(r, loser)), ("N", Plain(w.Count(met))), ("FROM", Plain(from.ToString(CultureInfo.InvariantCulture))),
			("TO", Plain(to.ToString(CultureInfo.InvariantCulture))), ("A2", Plain(r.Leader(winner))), ("FIRST", Battle(r, battles[0].Battle)),
			("LAST", Battle(r, battles[^1].Battle))));
		var section = new CWikiSection(w.Text("WIKI_STORY_SWEEP_MEETINGS", "Their battles"));
		section.Text(new List<CWikiRun> { new(w.Text("WIKI_VERSUS_TITLE", "Battles between $A$ and $B$", ("A", r.Leader(winner)), ("B", r.Leader(loser))),
			CWikiVersusPage.Address('L', id, lost)) });
		story.Sections.Add(section);
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_WINNER", "Won every time"), Value = Leader(r, winner) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_OPPONENT", "Opponent"), Value = Leader(r, loser) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_MEETINGS", "Meetings"), Value = Plain(CWikiWords.Figure(met)) });
		story.Subjects.Add(new CWikiAddress(EWikiKind.Leader, id));
		story.Subjects.Add(new CWikiAddress(EWikiKind.Leader, lost));
		return story;
	}
}
