using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A division undefeated until its last battle: five land battles or more, its camp the loser of none until the last,
/// which it lost, and then destroyed before it fought again. Open, a division still serving with fifteen battles or more and
/// no defeat: an unbeaten run.
/// </summary>
public sealed class CWikiUndefeatedPattern : CWikiStoryPattern
{
	/// <summary>The fewest battles of a division undefeated until its last, the last counted.</summary>
	public const int LeastBattles = 5;

	/// <summary>The fewest battles of an unbeaten run still going.</summary>
	public const int LeastRun = 15;

	public override string Key => "undefeated";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_UNDEFEATED", "Undefeated until the last");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_UNDEFEATED_DEF",
		"A division that fought five land battles or more, its side losing none of them until the last, which it lost; after which it was destroyed - with no way to retreat, shattered, or cut off - before it fought again. A division still serving that has fought fifteen battles or more and lost none is told as an unbeaten run. Won and lost are the Wiki's victors of its battles; a battle with no victor is no defeat.");

	private static bool Destroyed(EUnitRemoval reason) => reason is EUnitRemoval.NoRetreat or EUnitRemoval.Shattered or EUnitRemoval.CutOff;

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		var found = new List<CWikiStory>();
		foreach (int unit in facts.LandUnits().Where(r.IsDivision))
		{
			var battles = facts.LandBattles(unit).Where(b => r.BattleOver(b.Battle)).ToList();
			var gone = facts.Removed(unit);
			if (gone is { } g && Destroyed(g.Reason) && battles.Count >= LeastBattles)
			{
				var last = battles[^1];
				if (facts.Lost(last.Battle, last.Camp) && g.Hour >= r.Eng(last.Battle).Start
					&& battles.Take(battles.Count - 1).All(b => !facts.Lost(b.Battle, b.Camp)))
				{
					found.Add(Last(r, facts, unit, battles, g.Hour, g.Reason));
				}
			}
			else if (gone is null && battles.Count >= LeastRun && battles.All(b => !facts.Lost(b.Battle, b.Camp)))
			{
				found.Add(Run(r, facts, unit, battles));
			}
		}
		return found.OrderBy(s => s.Hour).ToList();
	}

	private CWikiStory Last(CWikiRecord r, CWikiStoryFacts facts, int unit, List<(int Battle, int Camp)> battles, long goneAt, EUnitRemoval reason)
	{
		CWikiWords w = r.Words;
		var before = battles.Take(battles.Count - 1).ToList();
		int last = battles[^1].Battle;
		int won = before.Count(b => facts.Victor(b.Battle) == b.Camp);
		string why = CWikiUnitPage.Why(w, reason);
		why = why.Length > 0 ? char.ToLowerInvariant(why[0]) + why[1..] : why;
		bool inIt = goneAt <= r.BattleEnd(last);
		var story = new CWikiStory(this, unit.ToString(), w.Text("WIKI_STORY_UNDEFEATED_TITLE", "Last battle of the $UNIT$", ("UNIT", r.UnitName(unit))))
		{
			Hour = goneAt,
			Province = r.Eng(last).Province,
		};
		long after = CWikiStoryFacts.DaysBetween(r.BattleEnd(last), goneAt);
		story.Hook.AddRange(w.Runs(inIt ? "WIKI_STORY_UNDEFEATED_HOOK_IN" : "WIKI_STORY_UNDEFEATED_HOOK",
			inIt ? "$UNIT$ $TOLD$ before the $BATTLE$, in which it was $WHY$"
				: "$UNIT$ $TOLD$ before losing the $BATTLE$, and was $WHY$ $AFTER$",
			("UNIT", CWikiStoryFacts.The(r, unit)), ("BATTLE", Battle(r, last)), ("WHY", Plain(why)),
			("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_UNDEFEATED_TOLD", "fought $N$ battles without a defeat", ("N", w.Count(before.Count))))),
			("AFTER", Plain(after == 0 ? w.Text("WIKI_STORY_SAME_DAY", "the same day")
				: w.Text("WIKI_STORY_DAYS_LATER", "$DAYS$ later", ("DAYS", w.Counted(after, "WIKI_N_DAYS", "day", "days")))))));
		int year = CWikiRecord.DateOf(r.Eng(before[0].Battle).Start).Year, year2 = CWikiRecord.DateOf(r.Eng(before[^1].Battle).Start).Year;
		story.Telling.Add(Join(w.Runs(year == year2 ? "WIKI_STORY_UNDEFEATED_1_YEAR" : "WIKI_STORY_UNDEFEATED_1",
				year == year2 ? "In $YEAR$, from the $FIRST$ to the $PREVIOUS$, " : "From the $FIRST$ in $YEAR$ to the $PREVIOUS$ in $YEAR2$, ",
				("FIRST", Battle(r, before[0].Battle)), ("YEAR", Plain(year.ToString())), ("PREVIOUS", Battle(r, before[^1].Battle)), ("YEAR2", Plain(year2.ToString()))),
			Plain(r.Words.Text("WIKI_STORY_THE", "the ")), Unit(r, unit),
			won == before.Count
				? w.Runs("WIKI_STORY_UNDEFEATED_ALL", " fought $N$ battles and won every one.", ("N", Plain(w.Count(before.Count))))
				: w.Runs("WIKI_STORY_UNDEFEATED_SOME", " fought $N$ battles without its side losing one, and won $W$ of them.", ("N", Plain(w.Count(before.Count))), ("W", Plain(w.Count(won))))));
		story.Telling.Add(w.Runs(inIt ? "WIKI_STORY_UNDEFEATED_2_IN" : "WIKI_STORY_UNDEFEATED_2",
			inIt ? "Its next, the $BATTLE$ ($DATES$), was a defeat, and on $DATE$ the division was $WHY$."
				: "Its next, the $BATTLE$ ($DATES$), was a defeat, and on $DATE$, before it fought again, the division was $WHY$.",
			("BATTLE", Battle(r, last)), ("DATES", Plain(r.BattleDates(last))), ("DATE", Plain(w.Date(goneAt))), ("WHY", Plain(why))));
		story.Subjects.Add(new CWikiAddress(EWikiKind.Unit, unit.ToString()));
		story.Subjects.Add(new CWikiAddress(EWikiKind.Battle, last.ToString()));
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_UNIT", "Unit"), Value = Unit(r, unit) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_UNBEATEN", "Unbeaten in"), Value = Plain(w.Counted(before.Count, "WIKI_N_BATTLES", "battle", "battles")) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_LAST", "Last battle"), Value = Battle(r, last) });
		return story;
	}

	private CWikiStory Run(CWikiRecord r, CWikiStoryFacts facts, int unit, List<(int Battle, int Camp)> battles)
	{
		CWikiWords w = r.Words;
		int won = battles.Count(b => facts.Victor(b.Battle) == b.Camp);
		var story = new CWikiStory(this, unit.ToString(), w.Text("WIKI_STORY_RUN_TITLE", "Unbeaten run of the $UNIT$", ("UNIT", r.UnitName(unit))))
		{
			Hour = r.Eng(battles[0].Battle).Start,
			Open = true,
			Weight = battles.Count,
			Developing = w.Runs("WIKI_STORY_RUN_DEVELOPING", "$UNIT$: $N$ without a defeat", ("UNIT", Unit(r, unit)),
				("N", Plain(w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles")))),
		};
		story.Hook.AddRange(w.Runs("WIKI_STORY_RUN_HOOK", "$UNIT$ $TOLD$", ("UNIT", CWikiStoryFacts.The(r, unit)),
			("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_RUN_TOLD", "has fought $N$ battles and has never been on the losing side", ("N", w.Count(battles.Count)))))));
		story.Telling.Add(Join(w.Runs("WIKI_STORY_RUN_1", "Since the $FIRST$, which began on $DATE$, ", ("FIRST", Battle(r, battles[0].Battle)),
				("DATE", Plain(w.Date(r.Eng(battles[0].Battle).Start)))),
			Plain(r.Words.Text("WIKI_STORY_THE", "the ")), Unit(r, unit),
			won == battles.Count
				? w.Runs("WIKI_STORY_RUN_ALL", " has fought $N$ battles and won every one.", ("N", Plain(w.Count(battles.Count))))
				: w.Runs("WIKI_STORY_RUN_SOME", " has fought $N$ battles without its side losing one, and has won $W$ of them.", ("N", Plain(w.Count(battles.Count))),
					("W", Plain(w.Count(won))))));
		story.Telling.Add(w.Runs("WIKI_STORY_RUN_LATEST", "Its latest is the $BATTLE$ ($DATES$).", ("BATTLE", Battle(r, battles[^1].Battle)), ("DATES", Plain(r.BattleDates(battles[^1].Battle)))));
		story.Subjects.Add(new CWikiAddress(EWikiKind.Unit, unit.ToString()));
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_UNIT", "Unit"), Value = Unit(r, unit) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_UNBEATEN", "Unbeaten in"), Value = Plain(w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles")) });
		return story;
	}

	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Unit, EWikiKind.Battle };

	/// <summary>A run unbeaten is a streak: trivia (<see cref="CWikiStoryPattern.Trivia"/>).</summary>
	public override bool Trivia => true;
}
