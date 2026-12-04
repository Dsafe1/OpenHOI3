using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The lists of shipwrecks (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*), as an encyclopedia keeps them: a
/// month's, <c>wiki://shipwrecks/1941-05</c> - every warship sunk in it, a section a day, each with its country and a line
/// of what it was and how it went - and their index, <c>wiki://shipwrecks</c>, a line of months a year and the naval
/// trivia. A convoy's escorts and transports, which the game counts and does not name, are counted, not listed.
/// </summary>
public static class CWikiShipwrecksPage
{
	public static readonly CWikiAddress Index = new(EWikiKind.Shipwrecks, "");

	public static CWikiAddress Month(int year, int month) => new(EWikiKind.Shipwrecks, $"{year:D4}-{month:D2}");

	public static string IndexTitle(CWikiWords w) => w.Text("WIKI_SHIPWRECKS_INDEX_TITLE", "Lists of shipwrecks");

	public static string MonthTitle(CWikiWords w, int year, int month) =>
		w.Text("WIKI_SHIPWRECKS_TITLE", "List of shipwrecks in $MONTH$ $YEAR$", ("MONTH", w.Month(month)), ("YEAR", year.ToString(CultureInfo.InvariantCulture)));

	public static CWikiPage? Build(CWikiRecord r, string id)
	{
		if (id.Length == 0)
		{
			return BuildIndex(r);
		}
		string[] parts = id.Split('-');
		if (parts.Length != 2 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int year)
			|| !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int month) || month < 1 || month > 12)
		{
			return null;
		}
		// A month of the playthrough's only, from the record's first to today's: none for 2000-01.
		(int Year, int Month) Of(OpenHOI3.Sim.CDate d) => (d.Year, d.Month);
		if ((year, month).CompareTo(Of(CWikiRecord.DateOf(r.Began))) < 0 || (year, month).CompareTo(Of(r.Today)) > 0)
		{
			return null;
		}
		CWikiWords w = r.Words;
		CWikiFallen fallen = r.Fallen;
		var sunk = Ships(r).Where(l => CWikiRecord.DateOf(l.Hour) is var d && d.Year == year && d.Month == month).ToList();
		var page = new CWikiPage(Month(year, month), MonthTitle(w, year, month))
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),
			From = Join(Plain(w.Text("WIKI_LIST_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$ · ", ("DATE", w.Date(r.Today)))),
				new List<CWikiRun> { new(IndexTitle(w), Index) }),
		};
		// The months either side that lost any ship, as a year's page names its neighbours.
		var months = Months(r);
		int at = months.FindIndex(m => (m.Year, m.Month).CompareTo((year, month)) >= 0);
		var hatnote = new List<CWikiRun>();
		int before = at < 0 ? months.Count - 1 : at - 1;
		int after = at < 0 ? -1 : months[at] == (year, month) ? at + 1 : at;
		if (before >= 0)
		{
			hatnote.Add(new CWikiRun("← " + w.Month(months[before].Month) + " " + months[before].Year, Month(months[before].Year, months[before].Month)));
		}
		if (after >= 0 && after < months.Count)
		{
			if (hatnote.Count > 0)
			{
				hatnote.Add(CWikiRun.Plain(" · "));
			}
			hatnote.Add(new CWikiRun(w.Month(months[after].Month) + " " + months[after].Year + " →", Month(months[after].Year, months[after].Month)));
		}
		if (hatnote.Count > 0)
		{
			page.Hatnotes.Add(hatnote);
		}

		string monthName = w.Month(month) + " " + year.ToString(CultureInfo.InvariantCulture);
		page.Lead.AddRange(Plain(sunk.Count == 0
			? w.Text("WIKI_SHIPWRECKS_NONE", "No warship was sunk in the playthrough in $MONTH$.", ("MONTH", monthName))
			: w.Text("WIKI_SHIPWRECKS_LEAD", "The list of shipwrecks in $MONTH$ includes the $N$ sunk or otherwise lost in the playthrough during $MONTH$, a section for each day.",
				("MONTH", monthName), ("N", sunk.Count == 1 ? w.Text("WIKI_ONE_WARSHIP", "one warship") : w.Counted(sunk.Count, "WIKI_N_WARSHIPS", "warship", "warships")))));
		// The convoys' ships, counted as the game counts them: what each raid of the month sank of escorts and transports.
		CPlaythroughTable raids = r.T("convoy_raid");
		long escorts = 0, transports = 0;
		int struck = 0;
		long from = new OpenHOI3.Sim.CDate(year, month, 1).DayNumber * (long)OpenHOI3.Sim.CGameState.HoursPerDay;
		long to = (month == 12 ? new OpenHOI3.Sim.CDate(year + 1, 1, 1) : new OpenHOI3.Sim.CDate(year, month + 1, 1)).DayNumber * (long)OpenHOI3.Sim.CGameState.HoursPerDay;
		(int first, int end) = (raids.FirstAtOrAfter(from), raids.FirstAtOrAfter(to));
		for (int row = first; row < end; row++)
		{
			int e = raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")];
			int t = raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
			escorts += e;
			transports += t;
			struck += e + t > 0 ? 1 : 0;
		}
		if (escorts + transports > 0)
		{
			// "Another" only after warships sunk; a kind none of which was sunk is left out.
			var kinds = new List<string>();
			if (escorts > 0)
			{
				kinds.Add(w.Counted(escorts, "WIKI_N_ESCORTS", "escort", "escorts"));
			}
			if (transports > 0)
			{
				kinds.Add(w.Counted(transports, "WIKI_N_TRANSPORTS", "transport", "transports"));
			}
			page.Lead.AddRange(Plain(" " + w.Text(sunk.Count > 0 ? "WIKI_SHIPWRECKS_CONVOYS_MORE" : "WIKI_SHIPWRECKS_CONVOYS_ONLY", sunk.Count > 0
					? "Raids on convoys sank another $N$ in the month - $KINDS$, in $R$; the game counts such ships and does not name them, so they are not listed."
					: "Raids on convoys sank $N$ in the month - $KINDS$, in $R$; the game counts such ships and does not name them, so they are not listed.",
				("N", w.Counted(escorts + transports, "WIKI_N_CONVOY_SHIPS", "convoy ship", "convoy ships")), ("KINDS", w.And(kinds)),
				("R", w.Counted(struck, "WIKI_N_RAIDS", "raid", "raids")))));
		}

		foreach (var day in sunk.GroupBy(l => l.Hour / OpenHOI3.Sim.CGameState.HoursPerDay))
		{
			var section = new CWikiSection(CWikiWords.DayMonth(w, day.First().Hour));
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_SHIP", "Ship"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_DESCRIPTION", "Description"), false) });
			foreach (CWikiLoss loss in day)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Ship(r, loss.Id), Country(r, loss.Owner), Description(r, loss) }, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>
	/// A sunk ship's line, as an encyclopedia's list of shipwrecks gives it: "The ship of the Home Fleet (Destroyers) was sunk
	/// in the Battle of the North Sea by Z 1." - and the divisions lost aboard its fleet, where it was the fleet's last ship.
	/// </summary>
	public static List<CWikiRun> Description(CWikiRecord r, CWikiLoss loss)
	{
		CWikiWords w = r.Words;
		// The type as the game names it, in brackets: a name of the files' may be plural ("Destroyers"), which a verb after it
		// would not agree with.
		string type = loss.Type.Length > 0 ? w.Game(loss.Type) : "";
		var what = loss.Fleet != 0
			? type.Length > 0
				? w.Runs("WIKI_WRECK_OF_FLEET_TYPED", "The ship of the $FLEET$ ($TYPE$)", ("TYPE", Plain(type)), ("FLEET", Unit(r, loss.Fleet)))
				: w.Runs("WIKI_WRECK_OF_FLEET_SHIP", "The ship of the $FLEET$", ("FLEET", Unit(r, loss.Fleet)))
			: Plain(type.Length > 0 ? w.Text("WIKI_WRECK_TYPED", "The ship ($TYPE$)", ("TYPE", type)) : w.Text("WIKI_WRECK_SHIP", "The ship"));
		// Sunk, or gone with its fleet as the fleet was lost: "was lost with its base at Copenhagen".
		string why = loss.Reason == OpenHOI3.Sim.Units.EUnitRemoval.Sunk ? w.Text("WIKI_WRECK_SUNK_WORD", "sunk")
			: CWikiUnitPage.Why(w, loss.Reason) is { Length: > 0 } said ? char.ToLowerInvariant(said[0]) + said[1..] : "";
		var how = loss.Engagement != 0 ? w.Runs("WIKI_WRECK_IN", " was $WHY$ in the $BATTLE$", ("WHY", Plain(why)), ("BATTLE", Battle(r, loss.Engagement)))
			: loss.Province > 0 ? w.Runs("WIKI_WRECK_AT", " was $WHY$ at $PLACE$", ("WHY", Plain(why)), ("PLACE", Province(r, loss.Province)))
			: Plain(w.Text("WIKI_WRECK_WAS", " was $WHY$", ("WHY", why)));
		var by = loss.By != 0 ? Join(Plain(w.Text("WIKI_BY", " by ")), CWikiShipPage.Firer(r, loss.By, loss.Hour)) : new List<CWikiRun>();
		var line = Join(what, how, by, Plain("."));
		// The divisions its fleet carried, lost with it in the same hour: told once, on the last of the fleet's ships listed then.
		var aboard = r.Fallen.All.Where(l => l.Carrier != 0 && l.Carrier == loss.Fleet && l.Hour == loss.Hour).ToList();
		if (aboard.Count > 0 && r.Fallen.All.Last(l => l.Kind == EWikiLossKind.Ship && l.Fleet == loss.Fleet && l.Hour == loss.Hour) == loss)
		{
			line.AddRange(Plain(" "));
			line.AddRange(aboard.Count == 1
				? w.Runs("WIKI_WRECK_ABOARD_ONE", "The $UNIT$, aboard, was lost with it.", ("UNIT", Unit(r, aboard[0].Id)))
				: w.Runs("WIKI_WRECK_ABOARD", "$N$ aboard were lost with it: $UNITS$.", ("N", Plain(CWikiWords.Capital(w.Counted(aboard.Count, "WIKI_N_DIVISIONS", "division", "divisions")))),
					("UNITS", List(w, aboard.Select(a => Unit(r, a.Id))))));
		}
		return line;
	}

	/// <summary>Every ship sunk, in the order they went.</summary>
	public static List<CWikiLoss> Ships(CWikiRecord r) => r.Fallen.All.Where(l => l.Kind == EWikiLossKind.Ship).ToList();

	/// <summary>The months a ship was sunk in, in order.</summary>
	public static List<(int Year, int Month)> Months(CWikiRecord r) =>
		Ships(r).Select(l => CWikiRecord.DateOf(l.Hour)).Select(d => (d.Year, d.Month)).Distinct().ToList();

	private static CWikiPage BuildIndex(CWikiRecord r)
	{
		CWikiWords w = r.Words;
		var ships = Ships(r);
		var page = new CWikiPage(Index, IndexTitle(w))
		{
			Kind = w.Text("WIKI_KIND_LISTS", "Index"),
			From = Join(Plain(w.Text("WIKI_LIST_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$ · ", ("DATE", w.Date(r.Today)))),
				new List<CWikiRun> { new(w.Text("WIKI_LISTS_ALL", "All lists"), new CWikiAddress(EWikiKind.Lists, "")) }),
		};
		page.Lead.AddRange(Plain(ships.Count == 0
			? w.Text("WIKI_SHIPWRECKS_INDEX_NONE", "No warship has been sunk in the playthrough.")
			: w.Text("WIKI_SHIPWRECKS_INDEX_LEAD", "$N$ were sunk or otherwise lost in the playthrough from $FIRST$ to $LAST$. Each month that lost any has a list of its own, the ships of each day together.",
				("N", CWikiWords.Capital(w.Counted(ships.Count, "WIKI_N_WARSHIPS", "warship", "warships"))), ("FIRST", w.Date(ships[0].Hour)), ("LAST", w.Date(ships[^1].Hour)))));
		foreach (var year in Months(r).GroupBy(m => m.Year))
		{
			var section = new CWikiSection(year.Key.ToString(CultureInfo.InvariantCulture));
			var list = new CWikiList { Inline = true };
			foreach ((int y, int m) in year)
			{
				int n = ships.Count(l => CWikiRecord.DateOf(l.Hour) is var d && d.Year == y && d.Month == m);
				list.Items.Add(new List<CWikiRun> { new(w.Month(m), Month(y, m)), new(" (" + CWikiWords.Figure(n) + ")", Muted: true) });
			}
			section.Blocks.Add(new CWikiBlock { List = list });
			page.Sections.Add(section);
		}
		CWikiNavalTrivia.Add(r, page);
		return page;
	}
}
