using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A post's page, a list of its holders (<c>docs/mechanics/wiki.md</c>, section 4, <i>Offices and cabinets</i>):
/// <c>wiki://office/GER-armament_minister</c>, "Armament Minister of Germany" - who held it, in order, with each term and
/// its days; the head of government's with each term's cabinet; and at its foot the country's other posts.
/// </summary>
public static class CWikiOfficePage
{
	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access = null)
	{
		if (CWikiOffices.Find(r, id) is not { } found)
		{
			return null;
		}
		(CCountry country, string post) = found;
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		bool full = access is null || access.FullAccess || access.HasFullCountryAccess(tag);
		long horizon = full ? long.MaxValue : access!.KnownUpToHour(tag);
		var allTerms = CWikiOffices.Holders(r, country, post);
		var indexedTerms = Enumerable.Range(0, allTerms.Count)
			.Where(i => full || allTerms[i].To < 0 || allTerms[i].From < 0 || allTerms[i].From <= horizon)
			.ToList();
		var terms = indexedTerms.Select(i => allTerms[i]).ToList();
		string title = CWikiOffices.Title(r, tag, post);
		var page = new CWikiPage(CWikiOffices.Address(tag, post), title)
		{
			Kind = w.Text("WIKI_KIND_OFFICE", "Office · list of holders"),
			From = Join(Plain(w.Text("WIKI_OFFICE_OF", "A post in the government of ")), Country(r, tag)),
			Flag = tag,
		};
		bool cabinets = string.Equals(post, CWikiCountryPage.HeadOfGovernmentPost, System.StringComparison.OrdinalIgnoreCase);
		bool startKnown = terms.Count > 0 && CWikiOffices.FirstKnown(r, country, terms[0]);
		int people = terms.Select(t => t.Minister).Distinct().Count();

		// "The post of Armament Minister of Germany has had four holders since 1 January 1936.
		// Franz Seldte has held it since 3 May 1940."
		var lead = new List<CWikiRun>();
		if (terms.Count == 0)
		{
			lead.AddRange(w.Runs("WIKI_OFFICE_EMPTY_SINCE", "The post of $TITLE$ has had no holder since $START$.", ("TITLE", Bold(title)), ("START", Plain(w.Date(r.Began)))));
		}
		else
		{
			lead.AddRange(people == 1
				? w.Runs("WIKI_OFFICE_ONE_SINCE", "The post of $TITLE$ has had one holder since $START$. ", ("TITLE", Bold(title)), ("START", Plain(w.Date(r.Began))))
				: w.Runs("WIKI_OFFICE_MANY_SINCE", "The post of $TITLE$ has had $N$ since $START$$TERMS$. ", ("TITLE", Bold(title)), ("START", Plain(w.Date(r.Began))),
					("N", Plain(w.Counted(people, "WIKI_N_HOLDERS", "holder", "holders"))),
					("TERMS", Plain(terms.Count > people ? w.Text("WIKI_OFFICE_TERMS", ", over $N$", ("N", w.Counted(terms.Count, "WIKI_N_TERMS", "term", "terms"))) : ""))));
			CWikiTerm last = terms[^1];
			string name = Name(country, last.Minister);
			lead.AddRange(last.To >= 0
				? Plain(w.Text("WIKI_OFFICE_LAST", "$NAME$ was the last to hold it, $TERM$.", ("NAME", name), ("TERM", CWikiOffices.Term(r, last.From, last.To))))
				: Plain(terms.Count == 1 && last.From < 0
					? r.BeganLate
						? w.Text("WIKI_OFFICE_UNCHANGED_LATE", "$NAME$ has held it since the chronicle began; it has not changed hands since.", ("NAME", name))
						: w.Text("WIKI_OFFICE_UNCHANGED", "$NAME$ has held it since the start of the game; it has not changed hands.", ("NAME", name))
					: w.Text("WIKI_OFFICE_NOW", "$NAME$ has held it $TERM$.", ("NAME", name), ("TERM", CWikiOffices.Term(r, last.From, last.To)))));
		}
		page.Lead.AddRange(lead);

		if (terms.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 25 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_NUMBER", "No."), true), (w.Text("WIKI_COL_HOLDER", "Holder"), false), (w.Text("WIKI_COL_IDEOLOGY", "Ideology"), false),
				(w.Text("WIKI_COL_TOOK_OFFICE", "Took office"), false), (w.Text("WIKI_COL_LEFT_OFFICE", "Left office"), false), (w.Text("WIKI_COL_DAYS", "Days"), true) });
			if (cabinets)
			{
				table.Columns.Add((w.Text("WIKI_COL_CABINET", "Cabinet"), false));
			}
			// An Armament Minister's: the industry in the first and last month counted in each term, and what was delivered in it.
			bool armaments = full && string.Equals(post, CWikiArmaments.Post, System.StringComparison.OrdinalIgnoreCase);
			bool delivered = armaments && r.T("produced").Count > 0;
			if (armaments)
			{
				table.Columns.AddRange(new[] { (w.Text("WIKI_COL_IC_FIRST", "IC, first month"), true), (w.Text("WIKI_COL_IC_LAST", "IC, last month"), true) });
				if (delivered)
				{
					table.Columns.Add((w.Text("WIKI_COL_DELIVERED", "Delivered"), true));
				}
			}
			var months = r.T("country_month");
			for (int i = 0; i < terms.Count; i++)
			{
				CWikiTerm term = terms[i];
				country.Ministers.TryGetValue(term.Minister, out CMinister? minister);
				string ideology = minister is { Ideology.Length: > 0 } ? w.Game(minister.Ideology) : "–";
				long? days = CWikiOffices.Days(r, term);
				var cells = new List<List<CWikiRun>> { Plain(CWikiWords.Figure(i + 1)), Minister(r, tag, term.Minister), Plain(ideology),
					Plain(CWikiOffices.FromCell(r, term.From)), Plain(CWikiOffices.ToCell(r, term.To)), Plain(days is { } d ? CWikiWords.Figure(d) : "–") };
				var keys = new List<System.IComparable> { i + 1, Name(country, term.Minister), ideology, term.From, term.To < 0 ? long.MaxValue : term.To, days ?? -1 };
				if (cabinets)
				{
					int cabinetNum = indexedTerms[i] + 1;
					cells.Add(CWikiCabinetPage.Link(r, country, cabinetNum));
					keys.Add(cabinetNum);
				}
				if (armaments)
				{
					(int first, int last, long? made) = CWikiArmaments.Figures(r, country, term);
					long ic0 = first >= 0 ? months[first, CWikiRecord.C(months, "ic")] : -1, ic1 = last >= 0 ? months[last, CWikiRecord.C(months, "ic")] : -1;
					cells.Add(Plain(first >= 0 ? CWikiWords.Figure(ic0) : "–"));
					cells.Add(Plain(last >= 0 ? CWikiWords.Figure(ic1) : "–"));
					keys.Add(ic0);
					keys.Add(ic1);
					if (delivered)
					{
						cells.Add(Plain(CWikiWords.Figure(made ?? 0)));
						keys.Add(made ?? 0);
					}
				}
				table.Rows.Add((cells, false));
				table.Keys.Add(keys.ToArray());
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_HOLDERS", "Holders"));
			section.Blocks.Add(new CWikiBlock
			{
				Table = table,
				Hint = startKnown
					? w.Text("WIKI_NOTE_OFFICE_DAYS", "Days in office are counted from the day the post was taken to the day it was left, or to today; a holder in office as the record began has none, the day the post was taken not being in it.")
					: w.Text("WIKI_NOTE_OFFICE_DAYS_COUNTED", "Days in office are counted from the day the post was taken to the day it was left, or to today."),
				Note = startKnown ? null
					: w.Text("WIKI_NOTE_OFFICE_START_UNKNOWN", "Who held it as the record began is not in this record, which was begun before the record kept whom a post was taken from."),
			});
			if (armaments)
			{
				section.Explain(delivered
					? w.Text("WIKI_NOTE_OFFICE_ARMAMENTS", "IC: the country's industry on the first of the first and the last month counted in the term. Delivered: brigades, ships and air groups its production delivered in the term. Told beside each term, not as its holder's doing.")
					: w.Text("WIKI_NOTE_OFFICE_ARMAMENTS_IC", "IC: the country's industry on the first of the first and the last month counted in the term, told beside it and not as its holder's doing."));
			}
			page.Sections.Add(section);
		}
		AddNavbox(r, page, country, post, access);
		return page;
	}

	/// <summary>A minister's name, or his number where the country declares none of it.</summary>
	private static string Name(CCountry country, int minister) => country.Ministers.TryGetValue(minister, out CMinister? m) ? m.Name : $"#{minister}";

	/// <summary>The country's posts, a box at the foot of each: the government's offices, this one in bold.</summary>
	public static void AddNavbox(CWikiRecord r, CWikiPage page, CCountry country, string? current, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		var items = new List<List<CWikiRun>>();
		foreach (string post in CWikiOffices.Posts(r, country))
		{
			items.Add(string.Equals(post, current, System.StringComparison.OrdinalIgnoreCase) ? Bold(w.Game(post)) : CWikiOffices.Link(r, tag, post));
		}
		if (items.Count == 0)
		{
			return;
		}
		var table = new CWikiTable();
		table.Columns.AddRange(new[] { ("", false), ("", false) });
		table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_NAV_OFFICES", "Offices")), CWikiNavbox.Dotted(items) }, false));
		int count = CWikiCabinetPage.Count(r, country);
		var visibleCabinets = Enumerable.Range(1, count)
			.Where(n => access is null || access.FullAccess || access.IsCabinetVisible(tag, n))
			.ToList();
		if (visibleCabinets.Count > 0)
		{
			table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Text("WIKI_NAV_CABINETS", "Cabinets")),
				CWikiNavbox.Dotted(visibleCabinets.Select(n => CWikiCabinetPage.Link(r, country, n))) }, false));
		}
		var fold = new CWikiFold { Label = w.Text("WIKI_NAV_GOVERNMENT", "Government of $COUNTRY$", ("COUNTRY", (r.TakesThe(tag) ? w.Text("WIKI_THE", "the") + " " : "") + r.Country(tag))),
			Link = new CWikiAddress(EWikiKind.Country, tag) };
		fold.Blocks.Add(new CWikiBlock { Table = table });
		page.Footer.Add(new CWikiBlock { Fold = fold });
	}
}
