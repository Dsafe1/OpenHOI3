using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The country page's two galleries (<c>docs/mechanics/wiki.md</c>, section 4, <i>Government</i> and <i>Laws</i>): a box
/// an office - the post, the minister's portrait, his name, party and personality, since when - and a box a law group -
/// the group, a pip a law of it with the one in force filled, the law, since when and what it replaced. Each box is its
/// table row's, the row's cells drawn in it as they are.
/// </summary>
public static class CWikiGalleries
{
	/// <summary>The politics screen's own picture of a post with nobody's portrait in it.</summary>
	public const string EmptyPortrait = CUnitPanelText.PortraitFolder + "empty_position.tga";

	/// <summary>
	/// The government's gallery, for a table of Post, Holder, Personality and Since: the post in the band, the portrait
	/// leading to the holder's page, the politics screen's empty post where he has none or it is not there.
	/// </summary>
	public static CWikiGallery Government() => new() { Band = 0, PictureLink = 1, Placeholder = EmptyPortrait };

	/// <summary>The laws' gallery, for a table of Group, In force, Since and Before it: the group in the band, no picture.</summary>
	public static CWikiGallery Laws() => new() { Band = 0 };

	/// <summary>What a box is ordered by: when its term began, -1 for one from the start - all of those equal, in the files' order.</summary>
	public static long Key(CWikiRecord r, long from) => CWikiOffices.FromStart(r, from) ? -1 : from;

	/// <summary>
	/// A minister's box in a post: his portrait (<c>gfx/pictures/portraits</c>), his name - the row's link - his party's
	/// colour and name, his personality in that post, and since when he has held it - the day, not how many days.
	/// </summary>
	public static CWikiGalleryBox Minister(CWikiRecord r, CMinister minister, long since)
	{
		CWikiWords w = r.Words;
		var box = new CWikiGalleryBox { Picture = minister.Picture.Length > 0 ? CUnitPanelText.PortraitFolder + minister.Picture + ".tga" : null };
		box.Lines.Add(CWikiGalleryLine.Cell(1));
		// An ideology is a noun in some mods' words and an adjective in others': named, as the minister's page names it.
		if (minister.Ideology.Length > 0)
		{
			CColor? colour = r.State.Ideology(minister.Ideology) is { } ideology && ideology.Colour.A > 0 ? ideology.Colour : null;
			box.Lines.Add(new CWikiGalleryLine { Runs = Plain(w.Game(minister.Ideology)), Swatch = colour });
		}
		box.Lines.Add(CWikiGalleryLine.Cell(2, muted: true));
		box.Lines.Add(Since(r, since, -1, days: false));
		return box;
	}

	/// <summary>A post whose holder on a past day the record does not hold: the empty post, "Not recorded", since the start.</summary>
	public static CWikiGalleryBox NotRecorded(CWikiRecord r)
	{
		var box = new CWikiGalleryBox();
		box.Lines.Add(CWikiGalleryLine.Cell(1));
		box.Lines.Add(Since(r, -1, -1));
		return box;
	}

	/// <summary>
	/// A law group's box: a pip a law of the group in the files' order, the one in force filled - none where it is not
	/// known - the law, since when, and the law it replaced with the day it gave way, how often the group changed and,
	/// on hover, all those before it. <paramref name="ended"/> is the hour the country was annexed, -1 while it stands:
	/// its days end there.
	/// </summary>
	public static CWikiGalleryBox Law(CWikiRecord r, CLawGroup group, List<CWikiLaws.CSpan> spans, long ended)
	{
		CWikiWords w = r.Words;
		CWikiLaws.CSpan now = spans[^1];
		int step = now.Law.Length > 0 ? CWikiLaws.Step(group, now.Law) : -1;
		string inForce = w.Text("WIKI_GALLERY_IN_FORCE", " (in force)");
		var box = new CWikiGalleryBox
		{
			Pips = group.Laws.Count,
			Filled = step,
			PipsTip = string.Join("\n", group.Laws.Select((l, i) => w.Game(l.Name) + (i == step ? inForce : ""))),
		};
		box.Lines.Add(CWikiGalleryLine.Cell(1));
		box.Lines.Add(Since(r, now.From, ended));
		int changes = spans.Count - 1;
		if (changes > 0)
		{
			CWikiLaws.CSpan before = spans[^2];
			string Named(CWikiLaws.CSpan span) => span.Law.Length > 0 ? w.Game(span.Law) : w.Text("WIKI_LAW_NOT_RECORDED", "not recorded");
			string Until(CWikiLaws.CSpan span) => w.Text("WIKI_LAW_UNTIL", "(to $DATE$)", ("DATE", w.ShortDate(span.To)));
			var runs = new List<CWikiRun> { CWikiRun.Plain(w.Text("WIKI_GALLERY_BEFORE", "Before: ")),
				before.Law.Length > 0 ? CWikiRun.Plain(Named(before)) : new CWikiRun(Named(before), Muted: true),
				new(" " + Until(before), Muted: true) };
			// The whole chain, newest first, on hover, where there is more of it than the line says.
			string? chain = changes > 1
				? w.Text("WIKI_GALLERY_CHAIN", "Before it, the latest first:") + "\n"
					+ string.Join("\n", Enumerable.Range(0, changes).Reverse().Select(i => Named(spans[i]) + " " + Until(spans[i])))
				: null;
			box.Lines.Add(new CWikiGalleryLine { Runs = runs, Hover = chain });
			if (changes > 1)
			{
				box.Lines.Add(new CWikiGalleryLine { Runs = Plain(w.Text("WIKI_GALLERY_CHANGED", "changed $N$", ("N", w.Times(changes)))), Muted = true });
			}
		}
		return box;
	}

	/// <summary>
	/// "Since 12 May 1941 · 964 days", the days to the page's day or to <paramref name="to"/>, an annexation; "Since the
	/// start" with no figure for a term held as the record began, whose beginning it does not know. With
	/// <paramref name="days"/> false the day alone, "Since 12 May 1941": a minister's box.
	/// </summary>
	public static CWikiGalleryLine Since(CWikiRecord r, long from, long to, bool days = true)
	{
		CWikiWords w = r.Words;
		if (CWikiOffices.FromStart(r, from))
		{
			return new CWikiGalleryLine { Runs = Plain(w.Text("WIKI_SINCE_THE_START", "Since the start")) };
		}
		if (!days)
		{
			return new CWikiGalleryLine { Runs = Plain(w.Text("WIKI_GALLERY_SINCE", "Since $DATE$", ("DATE", w.ShortDate(from)))) };
		}
		// "964 days" kept on one line, never "964" at a line's end and "days" under it.
		string counted = w.Counted(CWikiRecord.DaysBetween(from, to >= 0 ? to : r.Now), "WIKI_N_DAYS", "day", "days").Replace(' ', ' ');
		return new CWikiGalleryLine
		{
			Runs = new List<CWikiRun>
			{
				CWikiRun.Plain(w.Text("WIKI_GALLERY_SINCE", "Since $DATE$", ("DATE", w.ShortDate(from)))),
				// And the dot kept with the days: a line that breaks breaks before it.
				new((to >= 0 ? w.Text("WIKI_GALLERY_DAYS_ENDED", " · $N$, to its annexation", ("N", counted)) : w.Text("WIKI_GALLERY_DAYS", " · $N$", ("N", counted)))
					.Replace("· ", "· "), Muted: true),
			},
		};
	}
}
