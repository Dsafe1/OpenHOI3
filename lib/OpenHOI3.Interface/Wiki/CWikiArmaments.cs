using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// An Armament Minister's record in office (<c>docs/mechanics/wiki.md</c>, section 4, <i>Offices and cabinets</i>): for each
/// of his terms, the country's industry in the first and the last month counted in it, and what its production delivered
/// while he held the post. Told beside his term, never as his doing.
/// </summary>
public static class CWikiArmaments
{
	/// <summary>The post, by its key in the files.</summary>
	public const string Post = "armament_minister";

	/// <summary>A term's figures: the first and last month's rows of <c>country_month</c> within it (-1 none), and the units delivered in it (null where the record tells none).</summary>
	public static (int First, int Last, long? Delivered) Figures(CWikiRecord r, CCountry country, CWikiTerm term)
	{
		CPlaythroughTable months = r.T("country_month"), produced = r.T("produced");
		int code = r.Record.Texts.Find(country.Tag.Value);
		if (code == 0)
		{
			return (-1, -1, null);
		}
		long from = term.From < 0 ? r.Began : term.From, to = term.To < 0 ? long.MaxValue : term.To;
		var rows = months.Where(CWikiRecord.C(months, "country"), code).Where(row => months.Hours[row] >= from && months.Hours[row] < to).ToList();
		long? delivered = produced.Count == 0 ? null : produced.Where(CWikiRecord.C(produced, "country"), code).Count(row => produced.Hours[row] >= from && produced.Hours[row] < to);
		return rows.Count == 0 ? (-1, -1, delivered) : (rows[0], rows[^1], delivered);
	}

	/// <summary>His record in office, a paragraph a term, on an Armament Minister's page; nothing for one who never held the post.</summary>
	public static void AddToMinister(CWikiRecord r, CWikiPage page, CCountry country, CMinister minister)
	{
		CWikiWords w = r.Words;
		if (!r.State.GovernmentPositions.Any(p => p.Name == Post) && !country.Government.ContainsKey(Post))
		{
			return;
		}
		var terms = CWikiOffices.Holders(r, country, Post).Where(t => t.Minister == minister.Id).ToList();
		if (terms.Count == 0)
		{
			return;
		}
		CPlaythroughTable months = r.T("country_month");
		var section = new CWikiSection(w.Text("WIKI_SECTION_RECORD_IN_OFFICE", "Record in office"));
		string tag = country.Tag.Value;
		foreach (CWikiTerm term in terms)
		{
			(int first, int last, long? delivered) = Figures(r, country, term);
			// A term no month was counted in - the game's first days - has nothing to tell.
			if (first < 0)
			{
				continue;
			}
			var runs = new List<CWikiRun>();
			long ic0 = months[first, CWikiRecord.C(months, "ic")], ic1 = months[last, CWikiRecord.C(months, "ic")];
			runs.AddRange(first == last
				? w.Runs("WIKI_ARMAMENTS_ONE_MONTH", "In the one month counted in $NAME$'s term as Armament Minister, $DATE$, $C$'s industry stood at $IC$ IC. ",
					("NAME", Plain(minister.Name)), ("DATE", Plain(w.Date(months.Hours[first]))), ("C", Prose(r, tag)), ("IC", Plain(CWikiWords.Figure(ic0))))
				: w.Runs("WIKI_ARMAMENTS_MONTHS", "Over $NAME$'s term as Armament Minister ($TERM$), $C$'s industry stood at $IC0$ IC on $DATE0$, the first month counted, and at $IC1$ on $DATE1$, the last. ",
					("NAME", Plain(minister.Name)), ("TERM", Plain(CWikiSuccession.Term(r, term.From, term.To))), ("C", Prose(r, tag)), ("IC0", Plain(CWikiWords.Figure(ic0))),
					("DATE0", Plain(w.Date(months.Hours[first]))), ("IC1", Plain(CWikiWords.Figure(ic1))), ("DATE1", Plain(w.Date(months.Hours[last])))));
			if (delivered is { } n)
			{
				runs.AddRange(Plain(n == 0
					? w.Text("WIKI_ARMAMENTS_DELIVERED_NONE", "Its production delivered nothing while $NAME$ held the post.", ("NAME", minister.Name))
					: w.Text("WIKI_ARMAMENTS_DELIVERED", "Its production delivered $N$ while $NAME$ held the post.",
						("NAME", minister.Name), ("N", w.Counted(n, "WIKI_N_BRIGADES_SHIPS_GROUPS", "brigade, ship or air group", "brigades, ships and air groups")))));
			}
			if (runs.Count > 0)
			{
				section.Text(runs);
			}
		}
		if (section.Blocks.Count > 0)
		{
			section.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_NOTE_ARMAMENTS", "Industry on the first of the month, as the record counted it; what was delivered, from the day the post was taken to the day it was left, or to today. Told beside the term, not as the minister's doing.") });
			page.Sections.Add(section);
		}
	}
}
