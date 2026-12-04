using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's foreign relations, a section of its page (<c>docs/mechanics/wiki.md</c>, section 4, *Country*): its pacts
/// from the record (<see cref="CWikiPacts"/>) - alliances, non-aggression pacts, guarantees, military access, embargoes,
/// lend-lease and technology shared - a row each, with whom, when it began and ended; the countries it traded with, aligned
/// with and ran debts with, in sentences; its government's exiles. A pact standing as the record began is dated by its own
/// start where the game kept one, else "by" the record's first day. A save recorded before pacts were kept says so, and
/// one whose record began before then says first from which day they are counted.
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
		var shown = spans.Where(s => s.Kind is not (EPact.Trade or EPact.Influence or EPact.Align or EPact.Debt)).ToList();
		var exiles = CWikiPacts.Exiles(r, tag);
		var partners = spans.Where(s => s.Kind == EPact.Trade).Select(s => s.Country == tag ? s.Other : s.Country).Distinct().Count();
		// Alignment comes and goes as the sliders move: who it aligned towards, and how many towards it, in a sentence.
		var alignedTowards = spans.Where(s => s.Kind == EPact.Align && s.Country == tag).Select(s => s.Other).Distinct().ToList();
		int aligners = spans.Where(s => s.Kind == EPact.Align && s.Other == tag).Select(s => s.Country).Distinct().Count();
		// Leave to run a debt comes and goes as trade does, a few days at a time: with how many, either way, in a sentence.
		int debtsHeld = spans.Where(s => s.Kind == EPact.Debt && s.Country == tag).Select(s => s.Other).Distinct().Count();
		int debtsGiven = spans.Where(s => s.Kind == EPact.Debt && s.Other == tag).Select(s => s.Country).Distinct().Count();
		if (shown.Count == 0 && partners == 0 && exiles.Count == 0 && alignedTowards.Count == 0 && aligners == 0 && debtsHeld == 0 && debtsGiven == 0)
		{
			return;
		}
		// A record begun before it kept pacts counts them from then: said first, so that every count and row below is read
		// as from that day.
		if (since > r.Began + CGameState.HoursPerDay)
		{
			section.Text(new List<CWikiRun> { new(w.Text("WIKI_NOTE_PACTS_SINCE",
				"Pacts are recorded from $DATE$, the record having been begun before it kept them: what follows counts from that day, and a pact then in force is dated \"by\" it where the game kept no date of its own.",
				("DATE", w.Date(since))), Muted: true) });
		}

		var told = new List<CWikiRun>();
		void Sentence(List<CWikiRun> runs)
		{
			if (told.Count > 0)
			{
				told.Add(CWikiRun.Plain(" "));
			}
			told.AddRange(runs);
		}
		if (partners > 0)
		{
			Sentence(Plain(w.Text("WIKI_PACTS_TRADED", "It had trade routes with $N$.",
				("N", w.Counted(partners, "WIKI_N_COUNTRIES", "country", "countries")))));
		}
		if (debtsHeld > 0)
		{
			Sentence(Plain(w.Text("WIKI_PACTS_DEBTS_HELD", "It had leave to run a debt with $N$.",
				("N", w.Counted(debtsHeld, "WIKI_N_COUNTRIES", "country", "countries")))));
		}
		if (debtsGiven > 0)
		{
			Sentence(Plain(w.Text("WIKI_PACTS_DEBTS_GIVEN", "$N$ had leave to run a debt with it.",
				("N", CWikiWords.Capital(w.Counted(debtsGiven, "WIKI_N_COUNTRIES", "country", "countries"))))));
		}
		if (alignedTowards.Count > 0)
		{
			Sentence(w.Runs("WIKI_PACTS_ALIGNED", "It aligned towards the faction of $LIST$.", ("LIST", List(w, alignedTowards.Select(t => Prose(r, t))))));
		}
		if (aligners > 0)
		{
			Sentence(Plain(w.Text("WIKI_PACTS_ALIGNERS", "$N$ aligned towards its faction at one time or another.",
				("N", CWikiWords.Capital(w.Counted(aligners, "WIKI_N_COUNTRIES", "country", "countries"))))));
		}
		foreach (var (hour, entered) in exiles)
		{
			Sentence(Plain(entered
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
			// Those in force first, then the rest; within each the weightier kinds first - alliances, non-aggression pacts,
			// guarantees, access, lend-lease, technology, embargoes, debts - and of a kind the latest begun first (a standing
			// one by its own start where it has one), or the latest ended.
			foreach (CWikiPacts.CSpan s in shown.OrderBy(s => s.To < 0 ? 0 : 1).ThenBy(s => Weight(s.Kind))
				.ThenByDescending(s => s.To >= 0 ? s.To : s.Standing && s.Since > 0 ? s.Since : s.From))
			{
				bool holds = s.Country == tag;
				string began = !s.Standing ? w.ShortDate(s.From)
					: s.Since > 0 ? w.ShortDate(s.Since)
					: w.Text("WIKI_PACT_BY", "by $DATE$", ("DATE", w.ShortDate(s.From)));
				// An alliance taken away as one of the two joined the other's faction ended in the faction, not apart.
				string ended = s.To < 0 ? w.Text("WIKI_PACT_IN_FORCE", "In force")
					: s.Kind == EPact.Alliance && CWikiPacts.IntoFaction(r, s.To, s.Country, s.Other)
					? w.Text("WIKI_PACT_INTO_FACTION", "$DATE$, in one faction", ("DATE", w.ShortDate(s.To)))
					: w.ShortDate(s.To);
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Plain(Role(w, s.Kind, holds)), Country(r, holds ? s.Other : s.Country), Plain(began), Plain(ended),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
		}
		page.Sections.Add(section);
	}

	/// <summary>The order of kinds in the table: alliances first, leave to run a debt last.</summary>
	private static int Weight(EPact kind) => kind switch
	{
		EPact.Alliance => 0,
		EPact.NonAggression => 1,
		EPact.Guarantee => 2,
		EPact.MilitaryAccess => 3,
		EPact.LendLease => 4,
		EPact.TechnologySharing => 5,
		EPact.Embargo => 6,
		_ => 7,
	};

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
