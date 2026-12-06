using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A province's biography (<c>docs/mechanics/wiki.md</c>, section 4, <i>Province</i>): how often it changed hands, in the
/// infobox; its owners as a table - each holder from when to when, how many days, whom it was taken from and the battle
/// it was taken in, where one there ended in the hour it changed hands - and the units the record saw there, with its
/// worst day, each a subsection of its history; the sieges of it, as a hatnote; and, in its trivia, the edit war.
/// </summary>
public static class CWikiProvinceHistory
{
	/// <summary>The most units the table of those seen there lists; the lead counts them all.</summary>
	public const int MostUnits = 500;

	/// <summary>Changes of hands within <see cref="EditWarDays"/> days that make the trivia's edit war.</summary>
	public const int EditWarChanges = 4;

	public const int EditWarDays = 30;

	/// <summary>
	/// The heading of a province's history, the record's years: "History (1936 – 1952)", or "History (1936)" for a record of
	/// one year.
	/// </summary>
	public static string Heading(CWikiRecord r)
	{
		CWikiWords w = r.Words;
		(int first, int last) = CWikiYearPage.Years(r);
		return first == last
			? w.Text("WIKI_SECTION_HISTORY_YEAR", "History ($YEAR$)", ("YEAR", first.ToString(CultureInfo.InvariantCulture)))
			: w.Text("WIKI_SECTION_HISTORY_YEARS", "History ($FROM$ – $TO$)", ("FROM", first.ToString(CultureInfo.InvariantCulture)), ("TO", last.ToString(CultureInfo.InvariantCulture)));
	}

	/// <summary>The heading of a province's owners, a subsection of its history.</summary>
	public static string OwnersHeading(CWikiWords w) => w.Text("WIKI_SECTION_OWNERS", "Owners");

	/// <summary>A section made a subsection of another, after what it holds: its heading a subheading, its rule beside it.</summary>
	public static void Under(CWikiSection history, CWikiSection sub)
	{
		history.Blocks.Add(new CWikiBlock { Subheading = sub.Heading, Hint = sub.Hint });
		history.Blocks.AddRange(sub.Blocks);
	}

	/// <summary>
	/// What a province's history holds besides its timeline (<paramref name="history"/>): its owners and the units seen
	/// there, a subsection each; how often it changed hands, in the infobox; the sieges of it, as hatnotes; the edit war.
	/// </summary>
	public static void Add(CWikiRecord r, CWikiPage page, int id, CWikiSection history)
	{
		if (id <= 0 || id >= r.State.Provinces.Count)
		{
			return;
		}
		CWikiWords w = r.Words;
		var province = r.State.Province(id);
		var control = r.ControlOf(id);
		if (!province.IsSea && control.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CHANGED_HANDS", "Changed hands"), Value = Plain(CWikiWords.Capital(w.Times(control.Count))) });
			Under(history, Rulers(r, id, control));
		}
		if (Units(r, id) is { } units)
		{
			Under(history, units);
		}
		var sieges = CWikiSiegePage.Sieges(r);
		foreach (var siege in sieges.Where(s => s.Province == id))
		{
			page.Hatnotes.Add(w.Runs("WIKI_HATNOTE_SIEGE", "For the siege of $DATES$, see $SIEGE$.", ("DATES", Plain(CWikiSiegePage.Years(siege))),
				("SIEGE", new List<CWikiRun> { new(CWikiSiegePage.Title(r, siege, sieges), CWikiSiegePage.Address(siege)) })));
		}
		EditWar(r, page, id, control);
	}

	/// <summary>
	/// Its owners: the holder as the record began, then each it passed to - from, to, whole days, whom from, and the battle
	/// it was taken in, written only where an engagement there ended in the hour it changed hands.
	/// </summary>
	private static CWikiSection Rulers(CWikiRecord r, int id, List<(long Hour, string From, string To)> control)
	{
		CWikiWords w = r.Words;
		// The engagements fought there, by the hour each ended.
		var endedAt = new Dictionary<long, int>();
		foreach (int battle in r.AllBattles().Where(b => r.Eng(b).Province == id))
		{
			foreach (int n in r.EngagementsOf(battle))
			{
				var e = r.Eng(n);
				if (!e.Ongoing)
				{
					endedAt.TryAdd(e.End, battle);
				}
			}
		}
		var spans = new List<(string Holder, long From, long To, string TakenFrom, int Battle)>
		{
			(control[0].From, -1, control[0].Hour, "", 0),
		};
		for (int i = 0; i < control.Count; i++)
		{
			(long hour, string from, string to) = control[i];
			spans.Add((to, hour, i + 1 < control.Count ? control[i + 1].Hour : -1, from, endedAt.GetValueOrDefault(hour)));
		}
		long now = r.Now;
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_HELD_BY", "Held by"), false), (w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_TO", "To"), false),
			(w.Text("WIKI_COL_DAYS", "Days"), true), (w.Text("WIKI_COL_TAKEN_FROM", "Taken from"), false), (w.Text("WIKI_COL_TAKEN_IN", "Taken in"), false) });
		foreach ((string holder, long from, long to, string takenFrom, int battle) in spans)
		{
			if (holder.Length == 0 && from < 0)
			{
				continue;
			}
			long start = from < 0 ? r.Began : from;
			long days = ((to >= 0 ? to : now) - start) / CGameState.HoursPerDay;
			table.Rows.Add((new List<List<CWikiRun>>
			{
				holder.Length > 0 ? Country(r, holder) : Plain("–"), Plain(from < 0 ? w.Text("WIKI_AT_THE_START_CELL", "At the start") : w.ShortDate(from)),
				Plain(to >= 0 ? w.ShortDate(to) : w.Text("WIKI_PRESENT", "present")), Plain(CWikiWords.Figure(days)),
				takenFrom.Length > 0 ? Country(r, takenFrom) : Plain("–"), battle != 0 ? Battle(r, battle) : Plain("–"),
			}, false));
			table.Keys.Add(new IComparable[] { r.Country(holder), from, to < 0 ? long.MaxValue : to, days, r.Country(takenFrom), battle != 0 ? r.BattleName(battle) : "" });
		}
		// A column that says nothing is left out: most changes of hands come a day or more after the fight, as the taker
		// marches in, and name no battle by the rule.
		bool takenIn = spans.Any(s => s.Battle != 0);
		if (!takenIn)
		{
			table.Columns.RemoveAt(5);
			foreach (var row in table.Rows)
			{
				row.Cells.RemoveAt(5);
			}
			for (int i = 0; i < table.Keys.Count; i++)
			{
				table.Keys[i] = table.Keys[i][..5];
			}
		}
		var section = new CWikiSection(OwnersHeading(w));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = takenIn
			? w.Text("WIKI_NOTE_RULERS", "Who held it - its occupier, where another owned it - from each change of hands. Days: whole days, to today for the holder now. Taken in: the battle of an engagement there that ended in the hour it changed hands; none is named otherwise.")
			: w.Text("WIKI_NOTE_RULERS_PLAIN", "Who held it - its occupier, where another owned it - from each change of hands. Days: whole days, to today for the holder now.") });
		return section;
	}

	/// <summary>
	/// The units the record saw there, made there or moved in - an air unit's flights left out, and the AI's units of nothing -
	/// each with its first coming and its last going; and its worst day, the day most units were lost there.
	/// </summary>
	private static CWikiSection? Units(CWikiRecord r, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable moved = r.T("unit_moved"), created = r.T("unit_created"), removed = r.T("unit_removed"), owners = r.T("unit_owner");
		var seen = new Dictionary<int, (long First, long LastIn)>();
		void Saw(int unit, long hour)
		{
			if (r.UnitKind(unit) == EUnitKind.Air)
			{
				return;
			}
			seen[unit] = seen.TryGetValue(unit, out var was) ? (was.First, hour) : (hour, hour);
		}
		foreach (int row in created.Where(CWikiRecord.C(created, "province"), id))
		{
			Saw(created[row, CWikiRecord.C(created, "unit")], created.Hours[row]);
		}
		int movedUnit = CWikiRecord.C(moved, "unit");
		foreach (int row in r.MovedTo(id))
		{
			Saw(moved[row, movedUnit], moved.Hours[row]);
		}
		// The worst day: of the days units were lost there - destroyed, sunk, cut off; not merged or disbanded, removed by an
		// event or a rising's dispersing, as the memorial counts them - the most.
		var lostOn = new Dictionary<long, List<int>>();
		int removedProvince = CWikiRecord.C(removed, "province"), removedReason = CWikiRecord.C(removed, "reason"), removedUnit = CWikiRecord.C(removed, "unit");
		for (int row = 0; row < removed.Count; row++)
		{
			if (removed[row, removedProvince] == id && CWikiFallen.Lost((EUnitRemoval)removed[row, removedReason]) && r.HeldAny(removed[row, removedUnit]))
			{
				long day = removed.Hours[row] / CGameState.HoursPerDay;
				(lostOn.TryGetValue(day, out var list) ? list : lostOn[day] = new()).Add(removed[row, removedUnit]);
			}
		}
		var units = seen.Where(p => r.HeldAny(p.Key)).OrderBy(p => p.Value.First).ThenBy(p => p.Key).ToList();
		var worst = lostOn.OrderByDescending(p => p.Value.Count).ThenBy(p => p.Key).FirstOrDefault();
		if (units.Count == 0 && (worst.Value?.Count ?? 0) < 2)
		{
			return null;
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_UNITS_THERE", "Units"));
		var lead = new List<CWikiRun>();
		string name = r.Province(id);
		if (units.Count > 0)
		{
			lead.AddRange(Plain(w.Text("WIKI_UNITS_THERE_LEAD", "The record saw $N$ at $PLACE$. ", ("N", w.Counted(units.Count, "WIKI_N_UNITS", "unit", "units")), ("PLACE", name))));
		}
		if ((worst.Value?.Count ?? 0) >= 2)
		{
			long hour = worst.Key * CGameState.HoursPerDay;
			var kinds = worst.Value!.GroupBy(u => r.UnitKind(u) switch { EUnitKind.Navy => 1, EUnitKind.Air => 2, EUnitKind.Division => 0, _ => 3 }).ToList();
			string what = kinds.Count == 1 && kinds[0].Key == 0 ? w.Counted(worst.Value.Count, "WIKI_N_DIVISIONS", "division", "divisions")
				: kinds.Count == 1 && kinds[0].Key == 1 ? w.Counted(worst.Value.Count, "WIKI_N_FLEETS", "fleet", "fleets")
				: w.Counted(worst.Value.Count, "WIKI_N_UNITS", "unit", "units");
			lead.AddRange(Plain(w.Text("WIKI_WORST_DAY", "Its worst day was $DATE$, when $N$ were lost there. ", ("DATE", w.Date(hour)), ("N", what))));
		}
		section.Text(lead);
		if (units.Count == 0)
		{
			return section;
		}
		// Each one's last going: its next move after its last coming, else its end, else still there.
		long Left(int unit, long lastIn)
		{
			int next = moved.Where(CWikiRecord.C(moved, "unit"), unit, lastIn + 1).FirstOrDefault(-1);
			if (next >= 0)
			{
				return moved.Hours[next];
			}
			int gone = removed.Where(CWikiRecord.C(removed, "unit"), unit).FirstOrDefault(-1);
			return gone >= 0 ? removed.Hours[gone] : -1;
		}
		string OwnerAt(int unit, long hour)
		{
			int handed = owners.Where(CWikiRecord.C(owners, "unit"), unit, 0, hour + 1).LastOrDefault(-1);
			if (handed >= 0)
			{
				return r.Text(owners[handed, CWikiRecord.C(owners, "to")]);
			}
			int made = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
			return made >= 0 ? r.Text(created[made, CWikiRecord.C(created, "owner")]) : "";
		}
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_UNIT", "Unit"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_FIRST_THERE", "First there"), false),
			(w.Text("WIKI_COL_LAST_LEFT", "Last left"), false) });
		foreach (var (unit, (first, lastIn)) in units.Take(MostUnits))
		{
			long left = Left(unit, lastIn);
			string owner = OwnerAt(unit, first);
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Unit(r, unit), owner.Length > 0 ? new List<CWikiRun> { new(r.Country(owner), new CWikiAddress(EWikiKind.Country, owner), Flag: owner, FlagOnly: true) } : Plain("–"),
				Plain(CWikiUnitPage.Begun(r, first)), Plain(left >= 0 ? w.ShortDate(left) : w.Text("WIKI_STILL_THERE", "still there")),
			}, false));
			table.Keys.Add(new IComparable[] { r.UnitName(unit), r.Country(owner), first, left < 0 ? long.MaxValue : left });
		}
		section.Blocks.Add(new CWikiBlock { Table = table,
			Note = units.Count > MostUnits ? w.Text("WIKI_NOTE_UNITS_THERE_CUT", "The first $N$ by when they came.", ("N", CWikiWords.Figure(MostUnits))) : null,
			Hint = w.Text("WIKI_NOTE_UNITS_THERE", "Land units and fleets, as the record sees them once an hour - one that crossed it within an hour is not seen; an air unit's flights are not counted.") });
		return section;
	}

	/// <summary>
	/// The edit war, a line of trivia: where it changed hands <see cref="EditWarChanges"/> times or more within
	/// <see cref="EditWarDays"/> days, the most such changes in any such stretch.
	/// </summary>
	private static void EditWar(CWikiRecord r, CWikiPage page, int id, List<(long Hour, string From, string To)> control)
	{
		CWikiWords w = r.Words;
		const long Window = EditWarDays * CGameState.HoursPerDay;
		(int Count, int First, int Last) best = (0, 0, 0);
		for (int i = 0, j = 0; i < control.Count; i++)
		{
			while (control[i].Hour - control[j].Hour >= Window)
			{
				j++;
			}
			if (i - j + 1 > best.Count)
			{
				best = (i - j + 1, j, i);
			}
		}
		if (best.Count < EditWarChanges)
		{
			return;
		}
		Trivia(w, page, Plain(w.Text("WIKI_TRIVIA_EDIT_WAR", "Between $FROM$ and $TO$ $PLACE$ changed hands $N$ - by Wikipedia's lights, an edit war.",
			("FROM", w.Date(control[best.First].Hour)), ("TO", w.Date(control[best.Last].Hour)), ("PLACE", r.Province(id)), ("N", w.Times(best.Count)))));
	}

	/// <summary>
	/// A line of a page's trivia: a bullet of the section "Notes" in its Trivia chapter (<see cref="CWikiTrivia"/>) - where
	/// the lighter facts go, never in the lead or the infobox, so that the page reads as an encyclopedia's.
	/// </summary>
	public static void Trivia(CWikiWords w, CWikiPage page, List<CWikiRun> line)
	{
		CWikiSection section = CWikiTrivia.Section(page, w.Text("WIKI_TRIVIA_NOTES", "Notes"));
		if (section.Blocks.FirstOrDefault(b => b.List is not null) is not { } list)
		{
			list = new CWikiBlock { List = new CWikiList() };
			section.Blocks.Add(list);
		}
		list.List!.Items.Add(line);
	}
}
