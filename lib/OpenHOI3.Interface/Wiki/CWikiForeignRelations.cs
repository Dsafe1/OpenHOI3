using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's foreign relations, a section of its page (<c>docs/mechanics/wiki.md</c>, section 4, *Country*): its pacts
/// from the record (<see cref="CWikiPacts"/>) - alliances, non-aggression pacts, guarantees, military access, embargoes,
/// alignment, lend-lease, technology shared and leave to run a debt - a row each, with whom, when it began and ended; the
/// countries it traded with; its government's exiles. A pact standing as the record began is dated by its own start
/// where the game kept one, else "by" the record's first day. A save recorded before pacts were kept says so.
/// </summary>
public static class CWikiForeignRelations
{
	/// <summary>How many pacts the table shows before "Show all".</summary>
	public const int Shown = 20;

	public static void Add(CWikiRecord r, CWikiPage page, string tag)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SECTION_FOREIGN_RELATIONS", "Foreign relations"));
		long since = CWikiPacts.RecordedSince(r);
		if (since < 0)
		{
			section.Text(new List<CWikiRun> { new(w.Text("WIKI_PACTS_NOT_RECORDED", "Not recorded: this game was saved before the record kept pacts."), Muted: true) });
			page.Sections.Add(section);
			return;
		}
		List<CWikiPacts.CSpan> spans = CWikiPacts.Spans(r, tag);
		var shown = spans.Where(s => s.Kind is not (EPact.Trade or EPact.Influence)).ToList();
		var exiles = CWikiPacts.Exiles(r, tag);
		var partners = spans.Where(s => s.Kind == EPact.Trade).Select(s => s.Country == tag ? s.Other : s.Country).Distinct().Count();
		if (shown.Count == 0 && partners == 0 && exiles.Count == 0)
		{
			return;
		}

		var told = new List<CWikiRun>();
		if (partners > 0)
		{
			told.AddRange(Plain(w.Text("WIKI_PACTS_TRADED", "It traded with $N$ on trade routes, one way or the other.",
				("N", w.Counted(partners, "WIKI_N_COUNTRIES", "country", "countries")))));
		}
		foreach (var (hour, entered) in exiles)
		{
			if (told.Count > 0)
			{
				told.Add(CWikiRun.Plain(" "));
			}
			told.AddRange(Plain(entered
				? w.Text("WIKI_PACTS_EXILED", "Its government went into exile on $DATE$.", ("DATE", w.Date(hour)))
				: w.Text("WIKI_PACTS_HOME", "Its government came home from exile on $DATE$.", ("DATE", w.Date(hour)))));
		}
		if (told.Count > 0)
		{
			section.Text(told);
		}

		if (shown.Count > 0)
		{
			var table = new CWikiTable { Cap = Shown };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_PACT", "Pact"), false), (w.Text("WIKI_COL_WITH", "With"), false),
				(w.Text("WIKI_COL_BEGAN", "Began"), false), (w.Text("WIKI_COL_ENDED", "Ended"), false) });
			// Those in force first, the latest begun first - a standing one by its own start where it has one - then the rest, the latest ended first.
			foreach (CWikiPacts.CSpan s in shown.OrderBy(s => s.To < 0 ? 0 : 1).ThenByDescending(s => s.To >= 0 ? s.To : s.Standing && s.Since > 0 ? s.Since : s.From))
			{
				bool holds = s.Country == tag;
				string began = !s.Standing ? w.ShortDate(s.From)
					: s.Since > 0 ? w.ShortDate(s.Since)
					: w.Text("WIKI_PACT_BY", "by $DATE$", ("DATE", w.ShortDate(s.From)));
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Plain(Role(w, s.Kind, holds)), Country(r, holds ? s.Other : s.Country), Plain(began),
					Plain(s.To < 0 ? w.Text("WIKI_PACT_IN_FORCE", "In force") : w.ShortDate(s.To)),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock
			{
				Table = table,
				Note = since > r.Began + CGameState.HoursPerDay
					? w.Text("WIKI_NOTE_PACTS_SINCE", "Pacts are recorded from $DATE$, the record having been begun before it kept them: those then in force are dated \"by\" that day where the game kept no date of their own.", ("DATE", w.Date(since)))
					: null,
			});
		}
		page.Sections.Add(section);
	}

	/// <summary>A pact's kind as the country holds it, or as the other holds it of the country: "Guarantee given", "Guaranteed by".</summary>
	public static string Role(CWikiWords w, EPact kind, bool holds) => kind switch
	{
		EPact.Alliance or EPact.NonAggression => CWikiPacts.Name(w, kind),
		EPact.Guarantee => holds ? w.Text("WIKI_ROLE_GUARANTEES", "Guarantee given") : w.Text("WIKI_ROLE_GUARANTEED", "Guaranteed by"),
		EPact.MilitaryAccess => holds ? w.Text("WIKI_ROLE_ACCESS_IN", "Military access in") : w.Text("WIKI_ROLE_ACCESS_TO", "Military access granted to"),
		EPact.Embargo => holds ? w.Text("WIKI_ROLE_EMBARGO_ON", "Embargo on") : w.Text("WIKI_ROLE_EMBARGOED", "Embargoed by"),
		EPact.Align => holds ? w.Text("WIKI_ROLE_ALIGNED", "Aligned towards the faction of") : w.Text("WIKI_ROLE_ALIGNING", "Aligning towards it"),
		EPact.LendLease => holds ? w.Text("WIKI_ROLE_LEND_LEASE_TO", "Lend-lease to") : w.Text("WIKI_ROLE_LEND_LEASE_FROM", "Lend-lease from"),
		EPact.TechnologySharing => holds ? w.Text("WIKI_ROLE_TECHNOLOGY_TO", "Technology shared with") : w.Text("WIKI_ROLE_TECHNOLOGY_FROM", "Technology shared by"),
		EPact.Debt => holds ? w.Text("WIKI_ROLE_DEBT_WITH", "Leave to run a debt with") : w.Text("WIKI_ROLE_DEBT_TO", "Leave to run a debt given to"),
		_ => CWikiPacts.Name(w, kind),
	};
}
