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

	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access = null)
	{
		if (id.Length == 0)
		{
			return BuildIndex(r, access);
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
		var sunk = Ships(r, access).Where(l => CWikiRecord.DateOf(l.Hour) is var d && d.Year == year && d.Month == month).ToList();
		var page = new CWikiPage(Month(year, month), MonthTitle(w, year, month))
		{
			Kind = w.Text("WIKI_KIND_LIST", "List"),		};
		// The months either side that lost any ship, as a year's page names its neighbours.
		var months = Months(r, access);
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
			: w.Text("WIKI_SHIPWRECKS_LEAD_SUNK", "The list of shipwrecks in $MONTH$ includes the $N$ sunk in the playthrough during $MONTH$, a section for each day.",
				("MONTH", monthName), ("N", sunk.Count == 1 ? w.Text("WIKI_ONE_WARSHIP", "one warship") : w.Counted(sunk.Count, "WIKI_N_WARSHIPS", "warship", "warships")))));
		// The capital ships among them named, as a list of shipwrecks opens with its greatest losses - a few, else counted.
		var capital = sunk.Where(l => r.CapitalShip(l.Type) == true).ToList();
		if (capital.Count > 0 && sunk.Count > 1)
		{
			page.Lead.AddRange(Plain(" "));
			page.Lead.AddRange(capital.Count == 1
				? w.Runs("WIKI_SHIPWRECKS_CAPITAL_ONE", "Among them was one capital ship, $SHIP$.", ("SHIP", Ship(r, capital[0].Id)))
				: capital.Count <= NamedAtMost
				? w.Runs("WIKI_SHIPWRECKS_CAPITAL", "Among them were $N$: $SHIPS$.", ("N", Plain(w.Counted(capital.Count, "WIKI_N_CAPITAL_SHIPS", "capital ship", "capital ships"))),
					("SHIPS", List(w, capital.Select(l => Ship(r, l.Id)))))
				: Plain(w.Text("WIKI_SHIPWRECKS_CAPITAL_N", "Among them were $N$.", ("N", w.Counted(capital.Count, "WIKI_N_CAPITAL_SHIPS", "capital ship", "capital ships")))));
		}
		// The convoys' ships, counted as the game counts them: what each raid of the month sank of escorts and transports.
		CPlaythroughTable raids = r.T("convoy_raid");
		long escorts = 0, transports = 0;
		int struck = 0;
		long from = CWikiRecord.HourOf(new OpenHOI3.Sim.CDate(year, month, 1));
		long to = CWikiRecord.HourOf(month == 12 ? new OpenHOI3.Sim.CDate(year + 1, 1, 1) : new OpenHOI3.Sim.CDate(year, month + 1, 1));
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

		// The month at a glance: its warships sunk, the convoys', the first and the last warship named, each country's count.
		if (sunk.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_WARSHIPS_SUNK", "Warships sunk"), Value = Plain(CWikiWords.Figure(sunk.Count)) });
		}
		if (escorts + transports > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CONVOY_SHIPS_SUNK", "Convoy ships sunk"), Value = Plain(CWikiWords.Figure(escorts + transports)) });
		}
		if (sunk.Count > 0)
		{
			page.Infobox.Add(Named(r, w.Text("WIKI_INFO_FIRST_SUNK", "First sunk"), sunk[0]));
			if (sunk.Count > 1)
			{
				page.Infobox.Add(Named(r, w.Text("WIKI_INFO_LAST_SUNK", "Last sunk"), sunk[^1]));
			}
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BY_COUNTRY", "By country"), Band = true });
			foreach (var country in sunk.GroupBy(l => l.Owner).OrderByDescending(g => g.Count()).ThenBy(g => r.Country(g.Key)))
			{
				page.Infobox.Add(new CWikiInfoRow { Label = r.Country(country.Key), Value = Plain(CWikiWords.Figure(country.Count())) });
			}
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

	/// <summary>The most ships a sentence names before it counts them instead.</summary>
	public const int NamedAtMost = 5;

	/// <summary>An infobox's row naming a sunk ship and its day: "First sunk: Courageous, 17 September 1939".</summary>
	private static CWikiInfoRow Named(CWikiRecord r, string label, CWikiLoss loss) =>
		new() { Label = label, Value = Join(Ship(r, loss.Id), Plain("\n" + r.Words.Date(loss.Hour))) };

	/// <summary>
	/// Every warship sunk, in the order they went - not one gone with its fleet as its country was annexed, its government
	/// went into exile or it had no port left, which the memorial counts lost and no list of shipwrecks does.
	/// </summary>
	public static List<CWikiLoss> Ships(CWikiRecord r, CWikiAccess? access = null) => access is null || access.FullAccess
		? r.Fallen.All.Where(l => l.IsSunk).ToList()
		: r.Fallen.All.Where(l => l.IsSunk && CWikiMemorialPage.IsLossVisible(access, l)).ToList();

	/// <summary>The months a ship was sunk in, in order.</summary>
	public static List<(int Year, int Month)> Months(CWikiRecord r, CWikiAccess? access = null) =>
		Ships(r, access).Select(l => CWikiRecord.DateOf(l.Hour)).Select(d => (d.Year, d.Month)).Distinct().ToList();

	private static CWikiPage BuildIndex(CWikiRecord r, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		var ships = Ships(r, access);
		var page = new CWikiPage(Index, IndexTitle(w))
		{
			Kind = w.Text("WIKI_KIND_LISTS", "Index"),		};
		page.Lead.AddRange(ships.Count == 0
			? Plain(w.Text("WIKI_SHIPWRECKS_INDEX_NONE_SINCE", "No warship has been sunk since $START$.", ("START", w.Date(r.Began))))
			: ships.Count == 1
			? w.Runs("WIKI_SHIPWRECKS_INDEX_LEAD_ONE", "Since $START$, one warship has been sunk, $FIRST$ on $DAY$. Its month has a list of its own.",
				("START", Plain(w.Date(r.Began))), ("FIRST", Ship(r, ships[0].Id)), ("DAY", Plain(w.Date(ships[0].Hour))))
			: w.Runs("WIKI_SHIPWRECKS_INDEX_LEAD_NAMED", "Since $START$, $N$ have been sunk, the first, $FIRST$, on $FIRST_DAY$ and the latest, $LAST$, on $LAST_DAY$. Each month that lost any has a list of its own, the ships of each day together.",
				("START", Plain(w.Date(r.Began))), ("N", Plain(w.Counted(ships.Count, "WIKI_N_WARSHIPS", "warship", "warships"))),
				("FIRST", Ship(r, ships[0].Id)), ("FIRST_DAY", Plain(w.Date(ships[0].Hour))), ("LAST", Ship(r, ships[^1].Id)), ("LAST_DAY", Plain(w.Date(ships[^1].Hour)))));
		// The whole at a glance: the warships sunk, the convoys' ships, the first and the latest named, the worst month.
		if (ships.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_WARSHIPS_SUNK", "Warships sunk"), Value = Plain(CWikiWords.Figure(ships.Count)) });
			CPlaythroughTable raids = r.T("convoy_raid");
			long convoy = 0;
			for (int row = 0; row < raids.Count; row++)
			{
				convoy += raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
					+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
			}
			if (convoy > 0)
			{
				page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CONVOY_SHIPS_SUNK", "Convoy ships sunk"), Value = Plain(CWikiWords.Figure(convoy)) });
			}
			page.Infobox.Add(Named(r, w.Text("WIKI_INFO_FIRST_SUNK", "First sunk"), ships[0]));
			if (ships.Count > 1)
			{
				page.Infobox.Add(Named(r, w.Text("WIKI_INFO_LATEST_SUNK", "Latest sunk"), ships[^1]));
			}
			// The month that lost the most, where one month alone did.
			var byMonth = ships.GroupBy(l => (CWikiRecord.DateOf(l.Hour).Year, CWikiRecord.DateOf(l.Hour).Month)).OrderByDescending(g => g.Count()).Take(2).ToList();
			if (byMonth.Count == 1 || byMonth[0].Count() > byMonth[1].Count())
			{
				(int y, int m) = byMonth[0].Key;
				page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_WORST_MONTH", "Worst month"),
					Value = Join(new List<CWikiRun> { new(w.Month(m) + " " + y.ToString(CultureInfo.InvariantCulture), Month(y, m)) },
						Plain(" (" + CWikiWords.Figure(byMonth[0].Count()) + ")")) });
			}
		}
		foreach (var year in Months(r, access).GroupBy(m => m.Year))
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
		if (access is null || access.FullAccess)
		{
			CWikiNavalTrivia.Add(r, page);
		}
		return page;
	}
}
