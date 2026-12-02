using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// the Wiki's find in page (<c>docs/mechanics/wiki.md</c>, section 5): where a text stands on a page, in the order the
/// window draws it, what has to open for each place to be seen, and the parts of a page numbered as the window keeps them.
/// </summary>
public class WikiFindTests
{
	private static readonly CWikiAddress Kiev = new(EWikiKind.Battle, "7");

	/// <summary>A page with a lead, a section with a capped timeline holding an event's text, and a fold over a capped table.</summary>
	private static (CWikiPage Page, CWikiTimeline Timeline, CWikiEntry Event, CWikiFold Fold, CWikiTable Table) Page()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany") { InfoboxTitle = "German Reich" };
		page.Infobox.Add(new CWikiInfoRow { Label = "Capital", Value = new List<CWikiRun> { CWikiRun.Plain("Berlin") } });
		page.Lead.Add(CWikiRun.Plain("Germany fought the "));
		page.Lead.Add(new CWikiRun("Battle of Kiev", Kiev));
		page.Lead.Add(CWikiRun.Plain(" and won it."));
		var timeline = new CWikiTimeline { Cap = 1 };
		timeline.Entries.Add(new CWikiEntry("1 September", new List<CWikiRun> { CWikiRun.Plain("War with Poland") }));
		var @event = new CWikiEntry("3 September", new List<CWikiRun> { CWikiRun.Plain("An event") }, "The Kiev question is answered.");
		timeline.Entries.Add(@event);
		var section = new CWikiSection("History");
		section.Blocks.Add(new CWikiBlock { Timeline = timeline });
		page.Sections.Add(section);
		var table = new CWikiTable { Cap = 1 };
		table.Columns.Add(("Battle", false));
		table.Rows.Add((new List<List<CWikiRun>> { new() { CWikiRun.Plain("Warsaw") } }, false));
		table.Rows.Add((new List<List<CWikiRun>> { new() { new CWikiRun("Łódź", Flag: "POL") } }, false));
		var fold = new CWikiFold { Label = "1939, the battles of Kiev and Lodz" };
		fold.Blocks.Add(new CWikiBlock { Table = table });
		var battles = new CWikiSection("Battles");
		battles.Blocks.Add(new CWikiBlock { Fold = fold });
		page.Sections.Add(battles);
		return (page, timeline, @event, fold, table);
	}

	[Fact]
	public void A_text_is_found_across_runs_case_aside_in_the_order_the_page_is_drawn()
	{
		(CWikiPage page, _, _, CWikiFold fold, _) = Page();
		List<CWikiFindMatch> found = CWikiFind.Find(page, "KIEV");
		Assert.Equal(3, found.Count);
		// The lead's runs read as one text: "Germany fought the Battle of Kiev and won it."
		Assert.Same(page.Lead, found[0].Holder);
		Assert.Equal(EWikiFindIn.Runs, found[0].In);
		Assert.Equal("Germany fought the Battle of ".Length, found[0].Start);
		Assert.Equal(4, found[0].Length);
		Assert.Empty(found[0].Opens);
		Assert.Equal(EWikiFindIn.Detail, found[1].In);
		Assert.Equal(EWikiFindIn.Label, found[2].In);
		Assert.Same(fold, found[2].Holder);

		// A phrase that runs over two runs is found whole.
		CWikiFindMatch phrase = Assert.Single(CWikiFind.Find(page, "fought the battle"));
		Assert.Equal("Germany ".Length, phrase.Start);
		Assert.Equal("fought the battle".Length, phrase.Length);
		Assert.Empty(CWikiFind.Find(page, "   "));
	}

	[Fact]
	public void What_has_to_open_for_a_place_to_be_seen_is_given_outermost_first()
	{
		(CWikiPage page, CWikiTimeline timeline, CWikiEntry @event, CWikiFold fold, CWikiTable table) = Page();
		// The event's text: past the timeline's cap, behind its entry.
		CWikiFindMatch question = CWikiFind.Find(page, "question").Single();
		Assert.Same(@event, question.Holder);
		Assert.Equal(new object[] { timeline, @event }, question.Opens);
		// "lodz" finds Łódź, accents aside, in the second row of the folded table.
		CWikiFindMatch lodz = CWikiFind.Find(page, "lodz").Last();
		Assert.Equal(EWikiFindIn.Runs, lodz.In);
		Assert.Equal(0, lodz.Start);
		Assert.Equal(4, lodz.Length);
		Assert.Equal(1, lodz.Row);
		Assert.Equal(new object[] { fold, table }, lodz.Opens);
		// An infobox row's label, and the infobox's title.
		Assert.Equal(EWikiFindIn.InfoLabel, CWikiFind.Find(page, "capital").Single().In);
		Assert.Equal(EWikiFindIn.InfoboxTitle, CWikiFind.Find(page, "reich").Single().In);
	}

	[Fact]
	public void The_parts_that_open_are_numbered_in_the_pages_order_whatever_is_open()
	{
		(CWikiPage page, CWikiTimeline timeline, CWikiEntry @event, CWikiFold fold, CWikiTable table) = Page();
		Dictionary<object, int> parts = CWikiFind.Parts(page);
		Assert.Equal(0, parts[timeline]);
		Assert.Equal(1, parts[@event]);
		Assert.Equal(2, parts[fold]);
		Assert.Equal(3, parts[table]);
		// The same page made again numbers its parts the same.
		(CWikiPage again, _, _, CWikiFold foldAgain, _) = Page();
		Assert.Equal(parts[fold], CWikiFind.Parts(again)[foldAgain]);
	}

	[Fact]
	public void A_letter_folded_into_two_keeps_its_place_in_the_text()
	{
		// "ß" folds to "ss": a match on it covers the one letter.
		Assert.Equal(new[] { (5, 1) }, CWikiFind.In("Strauß", "ss").ToArray());
		Assert.Equal(new[] { (0, 2), (4, 2) }, CWikiFind.In("AbcdAb", "ab").ToArray());
	}
}
