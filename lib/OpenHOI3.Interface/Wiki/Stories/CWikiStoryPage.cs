using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A story's page, <c>wiki://story/&lt;pattern&gt;/&lt;key&gt;</c> (<c>docs/mechanics/wiki.md</c>, section 4b): a short article -
/// its infobox, the story told as its lead, what else it shows under headings, and a note printing its pattern's rule.
/// </summary>
public static class CWikiStoryPage
{
	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access = null)
	{
		if (r.Stories.Story(id) is not { } story || (access is { FullAccess: false } && !access.IsStoryVisible(story)))
		{
			return null;
		}
		CWikiWords w = r.Words;
		CWikiStoryPattern pattern = story.Pattern;
		var page = new CWikiPage(story.Address, story.Title)
		{
			Kind = w.Text("WIKI_KIND_STORY", "Story"),
			From = Join(Plain(w.Text("WIKI_STORY_FROM", "One of the stories of this playthrough: ")), PatternLink(w, pattern)),
			InfoboxTitle = story.Title,
			MapProvince = story.Province,
		};
		page.Infobox.AddRange(story.Infobox);
		page.Lead.AddRange(Paragraph(story));
		page.Sections.AddRange(story.Sections);
		page.Sections.Add(Note(w, pattern));
		page.Categories.AddRange(PatternLink(w, pattern));
		return page;
	}

	/// <summary>A story's telling as one paragraph, its sentences one after another.</summary>
	public static List<CWikiRun> Paragraph(CWikiStory story)
	{
		var runs = new List<CWikiRun>();
		foreach (var sentence in story.Telling)
		{
			if (runs.Count > 0)
			{
				runs.Add(CWikiRun.Plain(" "));
			}
			runs.AddRange(sentence);
		}
		return runs;
	}

	/// <summary>The "Notes" section a story's page ends with: its pattern's rule.</summary>
	public static CWikiSection Note(CWikiWords w, CWikiStoryPattern pattern)
	{
		var section = new CWikiSection(w.Text("WIKI_STORY_NOTES", "Notes"));
		section.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_STORY_DEFINED", "$NAME$: $RULE$", ("NAME", pattern.Name(w)), ("RULE", pattern.Definition(w))) });
		return section;
	}

	/// <summary>A pattern's name, a link to its list.</summary>
	public static List<CWikiRun> PatternLink(CWikiWords w, CWikiStoryPattern pattern) =>
		new() { new CWikiRun(pattern.Name(w), new CWikiAddress(EWikiKind.Stories, pattern.Key)) };
}
