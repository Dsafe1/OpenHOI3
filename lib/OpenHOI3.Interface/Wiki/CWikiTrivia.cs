using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The Trivia chapter of a page (<see cref="CWikiPage.Trivia"/>, <c>docs/mechanics/wiki.md</c>, section 4): one helper
/// for every page and every group that adds to it. A section is a subject - "Rivals", "Streaks", "Box score" - with its
/// blocks and a note under them saying the rule behind each figure; one that says nothing is never added. Several
/// builders may write into one section by its heading (<see cref="Section"/>); the chapter keeps the order sections were
/// first added in.
/// </summary>
public static class CWikiTrivia
{
	/// <summary>The chapter's heading.</summary>
	public static string Heading(CWikiWords w) => w.Text("WIKI_SECTION_TRIVIA", "Trivia");

	/// <summary>Adds a section to the page's trivia where it holds something; one with no blocks is left out.</summary>
	public static void Add(CWikiPage page, CWikiSection section)
	{
		if (section.Blocks.Count > 0 && !page.Trivia.Contains(section))
		{
			page.Trivia.Add(section);
		}
	}

	/// <summary>
	/// The page's trivia section of a heading, added at the chapter's end where it has none yet, for a builder to write
	/// into after another. A builder that takes one must give it a block: an empty section is dropped by <see cref="Tidy"/>.
	/// </summary>
	public static CWikiSection Section(CWikiPage page, string heading)
	{
		CWikiSection? section = page.Trivia.FirstOrDefault(s => s.Heading == heading);
		if (section is null)
		{
			section = new CWikiSection(heading);
			page.Trivia.Add(section);
		}
		return section;
	}

	/// <summary>Adds a paragraph to the page's trivia section of a heading.</summary>
	public static void Say(CWikiPage page, string heading, List<CWikiRun> runs)
	{
		if (runs.Count > 0)
		{
			Section(page, heading).Text(runs);
		}
	}

	/// <summary>Drops the trivia sections left with nothing in them: what a page does once its builders are done.</summary>
	public static void Tidy(CWikiPage page) => page.Trivia.RemoveAll(s => s.Blocks.Count == 0);
}
