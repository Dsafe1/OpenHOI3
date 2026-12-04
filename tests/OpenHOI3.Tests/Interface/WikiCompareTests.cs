using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A page compared between two days (<c>docs/mechanics/wiki.md</c>, section 9): a subheading's lines are known by their
/// section as well, so two sections each with a "German" subheading - a battle's analysis and its order of battle - stay
/// apart, and no heading stands twice in the comparison.
/// </summary>
public class WikiCompareTests
{
	[Fact]
	public void Two_sections_with_a_subheading_of_one_name_are_compared_apart_and_headed_once_each()
	{
		var w = new CWikiWords(k => k);
		var self = new CWikiAddress(EWikiKind.Battle, "1");
		CWikiPage before = Page(self, "1,000", "500", "10", "5");
		CWikiPage after = Page(self, "1,200", "600", "12", "6");

		var lines = CWikiPageText.Lines(after, w);
		Assert.Contains(("Analysis: German", "Fired | 1,200"), lines);
		Assert.Contains(("Order of battle: German", "Lost | 12"), lines);

		var today = new CDate(1940, 1, 1);
		CWikiPage compare = CWikiComparePage.Build(w, self, before, after, new CDate(1939, 9, 1).DayNumber, new CDate(1939, 10, 1).DayNumber, today);
		var headings = compare.Sections.Select(s => s.Heading).ToList();
		Assert.Equal(headings.Distinct().ToList(), headings);
		Assert.Equal(new[] { "Analysis: German", "Analysis: Polish", "Order of battle: German", "Order of battle: Polish" }, headings);
	}

	/// <summary>A battle's page in small: two sections, each with a subheading for either side.</summary>
	private static CWikiPage Page(CWikiAddress self, string firedGer, string firedPol, string lostGer, string lostPol)
	{
		var page = new CWikiPage(self, "Battle of Kutno");
		page.Sections.Add(Section("Analysis", "Fired", firedGer, firedPol));
		page.Sections.Add(Section("Order of battle", "Lost", lostGer, lostPol));
		return page;
	}

	private static CWikiSection Section(string heading, string label, string german, string polish)
	{
		var section = new CWikiSection(heading);
		foreach ((string side, string figure) in new[] { ("German", german), ("Polish", polish) })
		{
			section.Blocks.Add(new CWikiBlock { Subheading = side });
			var table = new CWikiTable();
			table.Columns.Add(("Line", false));
			table.Columns.Add(("Figure", true));
			table.Rows.Add((new List<List<CWikiRun>> { new() { CWikiRun.Plain(label) }, new() { CWikiRun.Plain(figure) } }, false));
			section.Blocks.Add(new CWikiBlock { Table = table });
		}
		return section;
	}
}
