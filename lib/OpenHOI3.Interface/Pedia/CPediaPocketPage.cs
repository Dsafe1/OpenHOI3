using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// An encirclement's page (<c>docs/mechanics/pedia.md</c>, section 4; the record's pockets, <c>playthrough.md</c>): who
/// was trapped and by whom, when, how large, whether a port still supplied it, how it ended, and every division lost in
/// it with why; and the list of pockets a war's or a campaign's page holds.
/// </summary>
public static class CPediaPocketPage
{
	private static int Row(CPediaRecord r, int pocket)
	{
		CPlaythroughTable started = r.T("pocket_started");
		return started.Where(CPediaRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
	}

	public static string Name(CPediaRecord r, int row)
	{
		CPlaythroughTable started = r.T("pocket_started");
		return r.Words.Text("OHP_POCKET", "$PLACE$ pocket", ("PLACE", r.Province(started[row, CPediaRecord.C(started, "province")])));
	}

	/// <summary>A pocket's end - its hour, or -1 still holding - and how: <see cref="EPocketEnd"/>, or <see cref="WithTheWar"/>.</summary>
	private static long Ended(CPediaRecord r, int pocket, out int outcome)
	{
		CPlaythroughTable ended = r.T("pocket_ended"), started = r.T("pocket_started"), wars = r.T("war_ended");
		int e = ended.Where(CPediaRecord.C(ended, "pocket"), pocket).FirstOrDefault(-1);
		outcome = e < 0 ? -1 : ended[e, CPediaRecord.C(ended, "outcome")];
		if (e >= 0 && Row(r, pocket) is int row and >= 0)
		{
			int war = started[row, CPediaRecord.C(started, "war")];
			int over = war == 0 ? -1 : wars.Where(CPediaRecord.C(wars, "war"), war).FirstOrDefault(-1);
			if (over >= 0 && Math.Abs(wars.Hours[over] - ended.Hours[e]) <= OpenHOI3.Sim.CGameState.HoursPerDay)
			{
				outcome = WithTheWar;
			}
		}
		return e < 0 ? -1 : ended.Hours[e];
	}

	/// <summary>A pocket that ended as its war did: neither relieved nor broken, the fighting over.</summary>
	public const int WithTheWar = 100;

	public static string Fate(CPediaWords w, int outcome) => outcome switch
	{
		-1 => w.Text("OHP_POCKET_HOLDING", "Holding"),
		WithTheWar => w.Text("OHP_POCKET_WITH_WAR", "Ended with the war"),
		(int)EPocketEnd.Relieved => w.Text("OHP_POCKET_RELIEVED", "Relieved"),
		(int)EPocketEnd.BrokeOut => w.Text("OHP_POCKET_BROKE_OUT", "Broke out"),
		(int)EPocketEnd.Destroyed => w.Text("OHP_POCKET_DESTROYED", "Destroyed"),
		(int)EPocketEnd.Overrun => w.Text("OHP_POCKET_OVERRUN", "Overrun"),
		_ => w.Text("OHP_POCKET_DISSOLVED", "Dissolved"),
	};

	public static CPediaPage? Build(CPediaRecord r, int pocket)
	{
		int row = Row(r, pocket);
		if (row < 0)
		{
			return null;
		}
		CPediaWords w = r.Words;
		CPlaythroughTable started = r.T("pocket_started"), lost = r.T("pocket_unit");
		string name = Name(r, row);
		long formed = started[row, CPediaRecord.C(started, "formed")];
		long end = Ended(r, pocket, out int outcome);
		string trapped = r.Text(started[row, CPediaRecord.C(started, "country")]), encircler = r.Text(started[row, CPediaRecord.C(started, "encircler")]);
		int war = started[row, CPediaRecord.C(started, "war")];
		int divisions = started[row, CPediaRecord.C(started, "divisions")];
		long men = started[row, CPediaRecord.C(started, "men")];
		bool bySea = started[row, CPediaRecord.C(started, "by_sea")] == 1;
		long days = ((end < 0 ? r.State.TotalHours : end) - formed) / 24;
		var losses = lost.Where(CPediaRecord.C(lost, "pocket"), pocket);

		var page = new CPediaPage(new CPediaAddress(EPediaKind.Pocket, pocket.ToString()), name)
		{
			Kind = w.Text("OHP_KIND_POCKET", "Encirclement"),
			From = war != 0 ? Join(Plain(w.Text("OHP_PART_OF", "Part of the ")), War(r, war)) : new(),
			InfoboxTitle = name,
			MapProvince = started[row, CPediaRecord.C(started, "province")],
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_DATE", "Date"), Value = Plain(end < 0 ? w.Date(formed) + " – " + w.Text("OHP_ONGOING", "ongoing") : w.Span(formed, end)) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_LOCATION", "Location"), Value = Province(r, started[row, CPediaRecord.C(started, "province")]) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_TRAPPED", "Trapped"), Value = Country(r, trapped) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_ENCIRCLED_BY", "Encircled by"), Value = Country(r, encircler) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_STRENGTH", "Strength"),
			Value = Plain(w.Text("OHP_DIVISIONS_MEN", "$D$ divisions, $M$ men", ("D", divisions.ToString()), ("M", CPediaWords.Figure(men)))) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_PROVINCES", "Provinces"), Value = Plain(started[row, CPediaRecord.C(started, "provinces")].ToString()) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_SUPPLIED_BY_SEA", "Supplied by sea"), Value = Plain(bySea ? w.Text("OHP_YES", "Yes") : w.Text("OHP_NO", "No")) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_FATE", "Fate"), Value = Plain(Fate(w, outcome)) });

		page.Lead.AddRange(w.Runs("OHP_POCKET_LEAD", "The $NAME$ formed on $DATE$, when $D$ of $C$, $M$ men, were cut off from their homeland by $E$$SEA$. ",
			("NAME", Bold(name)), ("DATE", Plain(w.Date(formed))), ("D", Plain(w.Counted(divisions, "OHP_N_DIVISIONS", "division", "divisions"))), ("C", Prose(r, trapped)),
			("M", Plain(CPediaWords.Figure(men))), ("E", Prose(r, encircler)), ("SEA", Plain(bySea ? w.Text("OHP_POCKET_SEA", ", though a port still supplied them by sea") : ""))));
		string after = w.Counted(days, "OHP_N_DAYS", "day", "days");
		page.Lead.AddRange(Plain(end < 0 ? w.Text("OHP_POCKET_LEAD_HOLDING", "After $N$ it was still holding out.", ("N", after)) : Told(w, outcome, after)));
		page.Lead.AddRange(Plain(end < 0 ? "" : " " + (losses.Count == 0 ? w.Text("OHP_POCKET_NONE_LOST", "No division was lost in it.")
			: w.Text("OHP_POCKET_LOST", "$N$ lost in it.", ("N", CPediaWords.Capital(losses.Count == 1 ? w.Text("OHP_ONE_DIVISION_WAS", "one division was")
				: w.Text("OHP_N_DIVISIONS_WERE", "$N$ divisions were", ("N", w.Count(losses.Count)))))))));

		if (losses.Count > 0)
		{
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_UNIT", "Unit"), false), (w.Text("OHP_COL_COUNTRY", "Country"), false),
				(w.Text("OHP_COL_WHY", "Why"), false), (w.Text("OHP_COL_DATE", "Date"), false) });
			foreach (int l in losses)
			{
				table.Rows.Add((new List<List<CPediaRun>> { Unit(r, lost[l, CPediaRecord.C(lost, "unit")]), Country(r, r.Text(lost[l, CPediaRecord.C(lost, "owner")])),
					Plain(CPediaUnitPage.Why(w, (EUnitRemoval)lost[l, CPediaRecord.C(lost, "reason")])), Plain(w.Date(lost[l, CPediaRecord.C(lost, "lost")])) }, false));
			}
			var section = new CPediaSection(w.Text("OHP_SECTION_LOST_IN_IT", "Divisions lost in it"));
			section.Blocks.Add(new CPediaBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>How a pocket's end is told, a sentence for each way: "After 102 days the trapped divisions broke out."</summary>
	public static string Told(CPediaWords w, int outcome, string after) => outcome switch
	{
		(int)EPocketEnd.Relieved => w.Text("OHP_POCKET_TOLD_RELIEVED", "After $N$ it was relieved.", ("N", after)),
		(int)EPocketEnd.BrokeOut => w.Text("OHP_POCKET_TOLD_BROKE_OUT", "After $N$ the trapped divisions broke out.", ("N", after)),
		(int)EPocketEnd.Destroyed => w.Text("OHP_POCKET_TOLD_DESTROYED", "After $N$ it was destroyed.", ("N", after)),
		(int)EPocketEnd.Overrun => w.Text("OHP_POCKET_TOLD_OVERRUN", "After $N$ it was overrun.", ("N", after)),
		WithTheWar => w.Text("OHP_POCKET_TOLD_WAR", "After $N$ it ended with the war.", ("N", after)),
		_ => w.Text("OHP_POCKET_TOLD_DISSOLVED", "After $N$ it dissolved.", ("N", after)),
	};

	/// <summary>
	/// The pockets of a war, those formed between two hours and - with <paramref name="among"/> - between two of its
	/// countries, the trapped and the encircler both: a section that tells the largest and lists the ten largest, each a
	/// link, saying how many more.
	/// </summary>
	public static void AddPockets(CPediaRecord r, CPediaPage page, int war, long from = 0, long to = long.MaxValue, HashSet<string>? among = null)
	{
		CPediaWords w = r.Words;
		CPlaythroughTable started = r.T("pocket_started");
		var rows = started.Where(CPediaRecord.C(started, "war"), war).Where(row =>
		{
			long formed = started[row, CPediaRecord.C(started, "formed")];
			return formed >= from && formed <= to && (among is null || among.Contains(r.Text(started[row, CPediaRecord.C(started, "country")]))
				&& among.Contains(r.Text(started[row, CPediaRecord.C(started, "encircler")])));
		}).ToList();
		if (rows.Count == 0)
		{
			return;
		}
		int P(int row) => started[row, CPediaRecord.C(started, "pocket")];
		List<CPediaRun> Link(int row) => new() { new CPediaRun(Name(r, row), new CPediaAddress(EPediaKind.Pocket, P(row).ToString())) };
		int biggest = rows.OrderByDescending(row => started[row, CPediaRecord.C(started, "men")]).First();
		long bigEnd = Ended(r, P(biggest), out int bigOutcome);
		long bigFormed = started[biggest, CPediaRecord.C(started, "formed")];
		var section = new CPediaSection(w.Text("OHP_SECTION_POCKETS", "Encirclements"));
		section.Text(w.Runs(rows.Count == 1 ? "OHP_POCKETS_LEAD_ONE" : "OHP_POCKETS_LEAD",
			rows.Count == 1 ? "One pocket formed: the $NAME$, which trapped $D$ of $C$, $MEN$ men, on $DATE$; $FATE$."
				: "$N$ pockets formed. The largest, the $NAME$, trapped $D$ of $C$, $MEN$ men, on $DATE$; $FATE$.",
			("N", Plain(CPediaWords.Capital(w.Count(rows.Count)))), ("NAME", Link(biggest)),
			("D", Plain(w.Counted(started[biggest, CPediaRecord.C(started, "divisions")], "OHP_N_DIVISIONS", "division", "divisions"))), ("C", Prose(r, r.Text(started[biggest, CPediaRecord.C(started, "country")]))),
			("MEN", Plain(CPediaWords.Figure(started[biggest, CPediaRecord.C(started, "men")]))), ("DATE", Plain(w.Date(bigFormed))),
			("FATE", Plain(bigEnd < 0 ? w.Text("OHP_POCKET_STILL", "it was still holding out")
				: w.Text("OHP_POCKET_AFTER", "after $N$ it was $FATE$", ("N", w.Counted((bigEnd - bigFormed) / 24, "OHP_N_DAYS", "day", "days")), ("FATE", Fate(w, bigOutcome).ToLowerInvariant()))))));
		var table = new CPediaTable();
		table.Columns.AddRange(new[] { (w.Text("OHP_COL_POCKET", "Pocket"), false), (w.Text("OHP_COL_DATES", "Dates"), false), (w.Text("OHP_COL_TRAPPED", "Trapped"), false),
			(w.Text("OHP_COL_ENCIRCLED_BY", "Encircled by"), false), (w.Text("OHP_COL_DIVISIONS", "Divisions"), true), (w.Text("OHP_COL_MEN", "Men"), true),
			(w.Text("OHP_COL_FATE", "Fate"), false) });
		// The ten largest, in the order they formed; the rest counted.
		foreach (int row in rows.OrderByDescending(row => started[row, CPediaRecord.C(started, "men")]).Take(10).OrderBy(row => started[row, CPediaRecord.C(started, "formed")]))
		{
			long formed = started[row, CPediaRecord.C(started, "formed")];
			long end = Ended(r, P(row), out int outcome);
			table.Rows.Add((new List<List<CPediaRun>>
			{
				Link(row), Plain(end < 0 ? w.Date(formed) + " –" : w.Span(formed, end)), Country(r, r.Text(started[row, CPediaRecord.C(started, "country")])),
				Country(r, r.Text(started[row, CPediaRecord.C(started, "encircler")])), Plain(started[row, CPediaRecord.C(started, "divisions")].ToString()),
				Plain(CPediaWords.Short(started[row, CPediaRecord.C(started, "men")])), Plain(Fate(w, outcome)),
			}, false));
		}
		section.Blocks.Add(new CPediaBlock { Table = table, Note = rows.Count > 10
			? w.Text("OHP_POCKETS_MORE", "The ten largest; $N$ smaller ones are each on their province's page.", ("N", (rows.Count - 10).ToString())) : null });
		page.Sections.Add(section);
	}
}
