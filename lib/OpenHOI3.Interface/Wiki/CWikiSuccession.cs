using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Succession boxes (<c>docs/mechanics/wiki.md</c>, section 4, <i>Succession boxes</i>): at the foot of a politician's
/// and a commander's page, a row for each post or command held - who held it before, the post or command with its term, who
/// held it after - as an encyclopedia's officeholder ends; and a cabinet's own.
/// </summary>
public static class CWikiSuccession
{
	/// <summary>How many rows a commander's box shows before "Show all": BlackICE's AI moves its commanders often.</summary>
	public const int Cap = 10;

	/// <summary>A box of rows: before, what, after - a table with no headings, each cell its lines.</summary>
	public static CWikiTable Box(IEnumerable<(List<CWikiRun> Before, List<CWikiRun> What, List<CWikiRun> After)> rows, int cap = 0)
	{
		var table = new CWikiTable { Cap = cap };
		table.Columns.AddRange(new[] { ("", false), ("", false), ("", false) });
		foreach (var (before, what, after) in rows)
		{
			table.Rows.Add((new List<List<CWikiRun>> { before, what, after }, false));
		}
		return table;
	}

	/// <summary>"Preceded by" over a name; "Start" for one in office as the record began.</summary>
	public static List<CWikiRun> Before(CWikiWords w, List<CWikiRun>? who) => who is null
		? new List<CWikiRun> { new(w.Text("WIKI_SUCCESSION_START", "Start"), Muted: true) }
		: Join(new List<CWikiRun> { new(w.Text("WIKI_PRECEDED_BY_LINE", "Preceded by") + "\n", Muted: true) }, who);

	/// <summary>"Succeeded by" over a name; "Incumbent" for one who holds it still.</summary>
	public static List<CWikiRun> After(CWikiWords w, List<CWikiRun>? who, bool still) => still
		? new List<CWikiRun> { new(w.Text("WIKI_INCUMBENT", "Incumbent"), Muted: true) }
		: who is null ? new List<CWikiRun> { new("–", Muted: true) }
		: Join(new List<CWikiRun> { new(w.Text("WIKI_SUCCEEDED_BY_LINE", "Succeeded by") + "\n", Muted: true) }, who);

	/// <summary>The middle of a row: what was held, in bold, and its term under it.</summary>
	public static List<CWikiRun> What(List<CWikiRun> what, string term) =>
		Join(what.Select(run => run with { Bold = true }).ToList(), new List<CWikiRun> { new("\n" + term, Muted: true) });

	/// <summary>A term as a box gives it: "Start – 9 May 1940", "3 May 1940 – present".</summary>
	public static string Term(CWikiRecord r, long from, long to)
	{
		CWikiWords w = r.Words;
		string start = CWikiOffices.FromStart(r, from) ? w.Text("WIKI_START_CAP", "Start") : w.ShortDate(from);
		return to < 0 ? w.Text("WIKI_OPEN_TERM", "$FROM$ – present", ("FROM", start)) : $"{start} – {w.ShortDate(to)}";
	}

	/// <summary>A politician's box: a row for each post he held, in order. Added to the page's foot; nothing where he held none.</summary>
	public static void AddMinister(CWikiRecord r, CWikiPage page, CCountry country, CMinister minister)
	{
		CWikiWords w = r.Words;
		string tag = country.Tag.Value;
		var rows = new List<(List<CWikiRun>, List<CWikiRun>, List<CWikiRun>)>();
		foreach (string post in CWikiOffices.Posts(r, country))
		{
			var terms = CWikiOffices.Holders(r, country, post);
			for (int i = 0; i < terms.Count; i++)
			{
				if (terms[i].Minister != minister.Id)
				{
					continue;
				}
				List<CWikiRun>? before = i > 0 ? Minister(r, tag, terms[i - 1].Minister) : null;
				// A first term not held from the start, nor from its country's forming, follows a holder the record does not know.
				if (i == 0 && !CWikiOffices.FirstKnown(r, country, terms[i]))
				{
					before = new List<CWikiRun> { new(w.Text("WIKI_NOT_RECORDED", "Not recorded"), Muted: true) };
				}
				List<CWikiRun>? after = i + 1 < terms.Count ? Minister(r, tag, terms[i + 1].Minister) : null;
				rows.Add((Before(w, before), What(CWikiOffices.Link(r, tag, post), Term(r, terms[i].From, terms[i].To)), After(w, after, terms[i].To < 0)));
			}
		}
		if (rows.Count > 0)
		{
			page.Footer.Add(new CWikiBlock { Table = Box(rows) });
		}
		// Then the box of the country's offices and cabinets.
		CWikiOfficePage.AddNavbox(r, page, country, null, CWikiAccess.Open(r.State, r));
	}

	/// <summary>
	/// A commander's box: a row for each command he held - as his career's table gives them, a stay that began at the start
	/// and ended in the record's first week left out - who led the unit before him and who after.
	/// </summary>
	public static void AddLeader(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable given = r.T("unit_leader"), removed = r.T("unit_removed"), leftTable = r.T("leader_left");
		int left = leftTable.Where(CWikiRecord.C(leftTable, "leader"), id).LastOrDefault(-1);
		long leftAt = left >= 0 ? leftTable.Hours[left] : -1;
		var mine = given.Where(CWikiRecord.C(given, "to"), id);
		var rows = new List<(List<CWikiRun>, List<CWikiRun>, List<CWikiRun>)>();
		foreach (int row in mine)
		{
			int unit = given[row, CWikiRecord.C(given, "unit")];
			var ends = new List<long>();
			int next = given.Where(CWikiRecord.C(given, "unit"), unit).FirstOrDefault(x => x > row, -1);
			if (next >= 0)
			{
				ends.Add(given.Hours[next]);
			}
			int another = mine.FirstOrDefault(x => x > row, -1);
			if (another >= 0)
			{
				ends.Add(given.Hours[another]);
			}
			int gone = removed.Where(CWikiRecord.C(removed, "unit"), unit).FirstOrDefault(x => removed.Hours[x] >= given.Hours[row], -1);
			if (gone >= 0)
			{
				ends.Add(removed.Hours[gone]);
			}
			if (leftAt >= 0)
			{
				ends.Add(leftAt);
			}
			long from = given.Hours[row], to = ends.Count > 0 ? ends.Min() : -1;
			if (CWikiUnitPage.Passing(r, from, to))
			{
				continue;
			}
			// Before him: whom the unit was taken from; none for a unit made with him, or one he led as the record began.
			int was = given[row, CWikiRecord.C(given, "from")];
			List<CWikiRun>? before = was != 0 ? Leader(r, was) : r.AtStart(from) ? null : new List<CWikiRun> { new(w.Text("WIKI_SUCCESSION_NONE", "None"), Muted: true) };
			// After him: the next to lead the unit, while it was in service; or its end, where it went with him at its head.
			List<CWikiRun>? after = null;
			int successor = given.Where(CWikiRecord.C(given, "unit"), unit).Where(x => x > row && given[x, CWikiRecord.C(given, "to")] != 0)
				.Where(x => gone < 0 || given.Hours[x] <= removed.Hours[gone]).Select(x => given[x, CWikiRecord.C(given, "to")]).FirstOrDefault();
			if (to >= 0 && successor != 0 && successor != id)
			{
				after = Leader(r, successor);
			}
			else if (gone >= 0 && removed.Hours[gone] == to)
			{
				after = new List<CWikiRun> { new(w.Text("WIKI_SUCCESSION_UNIT_GONE", "Unit out of service"), Muted: true) };
			}
			var what = Join(Plain(w.Text("WIKI_COMMANDER_OF", "Commander of the ")), Unit(r, unit));
			rows.Add((Before(w, before), What(what, Term(r, from, to)), After(w, after, to < 0)));
		}
		if (rows.Count > 0)
		{
			page.Footer.Add(new CWikiBlock { Table = Box(rows, rows.Count > Cap + 2 ? Cap : 0) });
		}
	}
}
