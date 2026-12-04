using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A capital that changed hands again and again: a province the game holds as a country's capital, today's or the one it
/// began with, whose control passed four times or more (<c>province_controller</c>).
/// </summary>
public sealed class CWikiCapitalPattern : CWikiStoryPattern
{
	/// <summary>The fewest changes of hands.</summary>
	public const int LeastChanges = 4;

	public override string Key => "capitals";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_CAPITALS", "Capitals that changed hands");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_CAPITALS_DEF",
		"A province the game holds as a country's capital - today's, or the one it had as the game began - whose control changed hands four times or more in the record, by battle, by treaty or by any other way.");

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		CWikiWords w = r.Words;
		var capitals = new Dictionary<int, string>();
		foreach (var c in r.State.Countries.Where(c => c.Capital > 0))
		{
			capitals.TryAdd(c.Capital, c.Tag.Value);
		}
		foreach (var c in r.State.Countries.Where(c => c.OriginalCapital > 0))
		{
			capitals.TryAdd(c.OriginalCapital, c.Tag.Value);
		}
		var counts = capitals.Keys.ToDictionary(p => p, p => r.ControlOf(p).Count);
		var found = new List<CWikiStory>();
		foreach ((int province, string country) in capitals.Where(p => counts[p.Key] >= LeastChanges).OrderBy(p => p.Key))
		{
			var changes = r.ControlOf(province);
			// As of a past day, the last change's by then: the game's controller now may have taken it after.
			string holder = r.Past ? changes[^1].To : r.State.Province(province).Controller?.Value ?? changes[^1].To;
			var story = new CWikiStory(this, province.ToString(), w.Text("WIKI_STORY_CAPITAL_TITLE", "Changes of hands at $PLACE$", ("PLACE", r.Province(province))))
			{
				Hour = changes[^1].Hour,
				Province = province,
			};
			string times = w.Times(changes.Count);
			story.Hook.AddRange(w.Runs("WIKI_STORY_CAPITAL_HOOK", "$PLACE$, the capital of $COUNTRY$, $TOLD$", ("PLACE", Province(r, province)),
				("COUNTRY", Prose(r, country)), ("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_CAPITAL_TOLD", "has changed hands $N$", ("N", times))))));
			story.Telling.Add(w.Runs("WIKI_STORY_CAPITAL_1", "$PLACE$, the capital of $COUNTRY$, has changed hands $N$ in the record, first on $FIRST$ and most recently on $LAST$. $HOLDER$ holds it today.",
				("PLACE", Province(r, province)), ("COUNTRY", Prose(r, country)), ("N", Plain(times)), ("FIRST", Plain(w.Date(changes[0].Hour))),
				("LAST", Plain(w.Date(changes[^1].Hour))), ("HOLDER", Capitalised(Prose(r, holder)))));
			if (counts.Values.Count(n => n >= changes.Count) == 1)
			{
				story.Telling.Add(w.Runs("WIKI_STORY_CAPITAL_MOST", "No other capital has changed hands as often."));
			}
			var timeline = new CWikiTimeline { Cap = 15 };
			foreach (var change in changes)
			{
				timeline.Entries.Add(new CWikiEntry(w.ShortDate(change.Hour), change.From.Length > 0
					? w.Runs("WIKI_STORY_CAPITAL_TAKEN", "Passed from $FROM$ to $TO$.", ("FROM", Prose(r, change.From)), ("TO", Prose(r, change.To)))
					: w.Runs("WIKI_STORY_CAPITAL_TAKEN_BY", "Passed to $TO$.", ("TO", Prose(r, change.To)))));
			}
			var section = new CWikiSection(w.Text("WIKI_STORY_CAPITAL_CHANGES", "Changes of hands"));
			section.Blocks.Add(new CWikiBlock { Timeline = timeline });
			story.Sections.Add(section);
			story.Subjects.Add(new CWikiAddress(EWikiKind.Province, province.ToString()));
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PLACE", "Place"), Value = Province(r, province) });
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_CAPITAL_OF", "Capital of"), Value = Country(r, country) });
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_CHANGES", "Changes of hands"), Value = Plain(CWikiWords.Figure(changes.Count)) });
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_HELD_BY", "Held by"), Value = Country(r, holder) });
			found.Add(story);
		}
		return found.OrderBy(s => s.Hour).ToList();
	}

	private static List<CWikiRun> Capitalised(List<CWikiRun> runs)
	{
		var copy = runs.ToList();
		int first = copy.FindIndex(run => run.Text.Length > 0);
		if (first >= 0)
		{
			copy[first] = copy[first] with { Text = CWikiWords.Capital(copy[first].Text) };
		}
		return copy;
	}

	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Province };
}
