using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A capital that changed hands again and again: a province that was a country's capital in the record
/// (<see cref="CWikiCapitals.Ever"/>) - or, in a record that did not keep capitals, today's or the first declared in play -
/// whose control passed four times or more (<c>province_controller</c>). One that is its country's capital no longer, as of
/// the record read, is told as "once" its capital.
/// </summary>
public sealed class CWikiCapitalPattern : CWikiStoryPattern
{
	/// <summary>The fewest changes of hands.</summary>
	public const int LeastChanges = 4;

	public override string Key => "capitals";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_CAPITALS", "Capitals that changed hands");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_CAPITALS_DEF",
		"A province that has been a country's capital in the record - or, in a record from before capitals were kept, today's capital or the first declared in play - whose control changed hands four times or more in the record, by battle, by treaty or by any other way.");

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		CWikiWords w = r.Words;
		var capitals = new Dictionary<int, string>();
		bool kept = CWikiCapitals.KeptSince(r) >= 0;
		foreach ((int province, string tag) in CWikiCapitals.Ever(r))
		{
			capitals.TryAdd(province, tag);
		}
		// The game's own as it stands: today's, which the record writes as the day turns, and in a record that kept no
		// capitals the first declared in play.
		foreach (var c in r.State.Countries.Where(c => !r.Past && c.Capital > 0))
		{
			capitals.TryAdd(c.Capital, c.Tag.Value);
		}
		foreach (var c in r.State.Countries.Where(c => !kept && c.OriginalCapital > 0))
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
			// Its country's capital no longer, as of the record read, where the record kept capitals: "once the capital of".
			bool once = kept && r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(country)) is { } of && CWikiCapitals.Of(r, of) != province;
			string capitalOf = once ? w.Text("WIKI_STORY_CAPITAL_ONCE", "once the capital of") : w.Text("WIKI_STORY_CAPITAL_OF", "the capital of");
			story.Hook.AddRange(w.Runs("WIKI_STORY_CAPITAL_HOOK", "$PLACE$, $OF$ $COUNTRY$, $TOLD$", ("PLACE", Province(r, province)), ("OF", Plain(capitalOf)),
				("COUNTRY", Prose(r, country)), ("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_CAPITAL_TOLD", "has changed hands $N$", ("N", times))))));
			story.Telling.Add(w.Runs("WIKI_STORY_CAPITAL_1", "$PLACE$, $OF$ $COUNTRY$, has changed hands $N$ in the record, first on $FIRST$ and most recently on $LAST$. $HOLDER$ holds it today.",
				("OF", Plain(capitalOf)),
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

	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Province };
}
