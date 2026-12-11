using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// An encirclement's page (<c>docs/mechanics/wiki.md</c>, section 4; the record's pockets, <c>playthrough.md</c>): who
/// was trapped and by whom, when, how large, whether a port still supplied it, how it ended, and every division lost in
/// it with why; and the list of pockets a war's or a campaign's page holds.
/// </summary>
public static class CWikiPocketPage
{
	private static int Row(CWikiRecord r, int pocket)
	{
		CPlaythroughTable started = r.T("pocket_started");
		return started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
	}

	public static string Name(CWikiRecord r, int row)
	{
		CPlaythroughTable started = r.T("pocket_started");
		return r.Words.Text("WIKI_POCKET", "$PLACE$ pocket", ("PLACE", r.Province(started[row, CWikiRecord.C(started, "province")])));
	}

	/// <summary>A pocket's end - its hour, or -1 still holding - and how: <see cref="EPocketEnd"/>, or <see cref="WithTheWar"/>.</summary>
	private static long Ended(CWikiRecord r, int pocket, out int outcome)
	{
		CPlaythroughTable ended = r.T("pocket_ended"), started = r.T("pocket_started"), wars = r.T("war_ended");
		int e = ended.Where(CWikiRecord.C(ended, "pocket"), pocket).FirstOrDefault(-1);
		outcome = e < 0 ? -1 : ended[e, CWikiRecord.C(ended, "outcome")];
		if (e >= 0 && Row(r, pocket) is int row and >= 0)
		{
			int war = started[row, CWikiRecord.C(started, "war")];
			int over = war == 0 ? -1 : wars.Where(CWikiRecord.C(wars, "war"), war).FirstOrDefault(-1);
			if (over >= 0 && CWikiRecord.EndSeen(wars, over) && Math.Abs(wars.Hours[over] - ended.Hours[e]) <= OpenHOI3.Sim.CGameState.HoursPerDay)
			{
				outcome = WithTheWar;
			}
		}
		return e < 0 ? -1 : ended.Hours[e];
	}

	/// <summary>A pocket that ended as its war did: neither relieved nor broken, the fighting over.</summary>
	public const int WithTheWar = 100;

	public static string Fate(CWikiWords w, int outcome) => outcome switch
	{
		-1 => w.Text("WIKI_POCKET_HOLDING", "Holding"),
		WithTheWar => w.Text("WIKI_POCKET_WITH_WAR", "Ended with the war"),
		(int)EPocketEnd.Relieved => w.Text("WIKI_POCKET_RELIEVED", "Relieved"),
		(int)EPocketEnd.BrokeOut => w.Text("WIKI_POCKET_BROKE_OUT", "Broke out"),
		(int)EPocketEnd.Destroyed => w.Text("WIKI_POCKET_DESTROYED", "Destroyed"),
		(int)EPocketEnd.Overrun => w.Text("WIKI_POCKET_OVERRUN", "Overrun"),
		(int)EPocketEnd.Joined => w.Text("WIKI_POCKET_JOINED", "Joined another"),
		_ => w.Text("WIKI_POCKET_DISSOLVED", "Dissolved"),
	};

	public static CWikiPage? Build(CWikiRecord r, int pocket) => Build(r, pocket, null);

	public static CWikiPage? Build(CWikiRecord r, int pocket, CWikiAccess? access)
	{
		if (access is { } a && !a.IsPocketVisible(pocket))
		{
			return null;
		}
		int row = Row(r, pocket);
		if (row < 0)
		{
			return null;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable started = r.T("pocket_started"), lost = r.T("pocket_unit");
		string name = Name(r, row);
		long formed = started[row, CWikiRecord.C(started, "formed")];
		long end = Ended(r, pocket, out int outcome);
		string trapped = r.Text(started[row, CWikiRecord.C(started, "country")]), encircler = r.Text(started[row, CWikiRecord.C(started, "encircler")]);
		int war = started[row, CWikiRecord.C(started, "war")];
		int divisions = started[row, CWikiRecord.C(started, "divisions")];
		long men = started[row, CWikiRecord.C(started, "men")];
		bool bySea = started[row, CWikiRecord.C(started, "by_sea")] == 1;
		long days = CWikiRecord.Days(formed, end < 0 ? r.Now : end);
		int province = started[row, CWikiRecord.C(started, "province")];
		// The divisions lost in it, the trapped side's: the record's rule, which an older save's rows are read by
		// (CWikiRecord.T) - an encircler's division lost there was not in the pocket.
		var losses = lost.Where(CWikiRecord.C(lost, "pocket"), pocket);
		CWikiCampaign? campaign = CampaignOf(r, war, pocket, province, formed, trapped, encircler);
		if (campaign is not null && access is { FullAccess: false } && !access.IsCampaignVisible(campaign.Id))
		{
			campaign = null;
		}

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Pocket, pocket.ToString()), name)
		{
			Kind = w.Text("WIKI_KIND_POCKET", "Encirclement"),
			From = war != 0 ? Join(Plain(w.Text("WIKI_PART_OF", "Part of the ")), War(r, war)) : new(),
			InfoboxTitle = name,
			MapProvince = province,
		};
		if (campaign is not null)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PART_OF", "Part of"), Value = CWikiBattlesPage.CampaignLink(r, campaign) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(end < 0 ? w.OpenSpan(formed) : w.Span(formed, end)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LOCATION", "Location"), Value = Province(r, province) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TRAPPED", "Trapped"), Value = Country(r, trapped) });
		if (encircler.Length > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ENCIRCLED_BY", "Encircled by"), Value = Country(r, encircler) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_STRENGTH", "Strength"),
			Value = Plain(w.Text("WIKI_DIVISIONS_MEN_COUNTED", "$D$, $M$", ("D", w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions")),
				("M", CWikiWarPage.MenText(w, men)))) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PROVINCES", "Provinces"), Value = Plain(started[row, CWikiRecord.C(started, "provinces")].ToString()) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SUPPLIED_BY_SEA", "Supplied by sea"), Value = Plain(bySea ? w.Text("WIKI_YES", "Yes") : w.Text("WIKI_NO", "No")) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FATE", "Fate"), Value = Plain(Fate(w, outcome)) });

		// One whose encircler the record could not name - no enemy's land beside it - is told without one.
		bool by = encircler.Length > 0;
		page.Lead.AddRange(w.Runs(divisions == 1 ? (by ? "WIKI_POCKET_LEAD_ONE" : "WIKI_POCKET_LEAD_ONE_NOBODY") : by ? "WIKI_POCKET_LEAD" : "WIKI_POCKET_LEAD_NOBODY", divisions == 1
				? by ? "The $NAME$ formed on $DATE$, when $D$ of $C$, $M$ men, was cut off from its homeland by $E$$SEA$. "
					: "The $NAME$ formed on $DATE$, when $D$ of $C$, $M$ men, was cut off from its homeland$SEA$. "
				: by ? "The $NAME$ formed on $DATE$, when $D$ of $C$, $M$ men, were cut off from their homeland by $E$$SEA$. "
					: "The $NAME$ formed on $DATE$, when $D$ of $C$, $M$ men, were cut off from their homeland$SEA$. ",
			("NAME", Bold(name)), ("DATE", Plain(w.Date(formed))), ("D", Plain(w.Counted(divisions, "WIKI_N_DIVISIONS", "division", "divisions"))), ("C", Prose(r, trapped)),
			("M", Plain(CWikiWords.Figure(men))), ("E", Prose(r, encircler)), ("SEA", Plain(bySea ? w.Text("WIKI_POCKET_SEA", ", though a port still supplied them by sea") : ""))));
		string after = w.Counted(days, "WIKI_N_DAYS", "day", "days");
		page.Lead.AddRange(Plain(end < 0 ? w.Text("WIKI_POCKET_LEAD_HOLDING", "It has held out for $N$ so far.", ("N", after)) : Told(w, outcome, after)));
		// Every division trapped lost: "All 72 were lost in it.", not a sentence begun with a figure.
		page.Lead.AddRange(Plain(end < 0 ? "" : " " + (losses.Count == 0 ? w.Text("WIKI_POCKET_NONE_LOST", "No division was lost in it.")
			: losses.Count > 1 && losses.Count == divisions ? w.Text("WIKI_POCKET_ALL_LOST", "All $N$ were lost in it.", ("N", w.Count(losses.Count)))
			: w.Text("WIKI_POCKET_LOST", "$N$ lost in it.", ("N", CWikiWords.Capital(losses.Count == 1 ? w.Text("WIKI_ONE_DIVISION_WAS", "one division was")
				: w.Text("WIKI_N_DIVISIONS_WERE", "$N$ divisions were", ("N", w.Count(losses.Count)))))))));
		// The siege of the place it is named after, where it was one: how long, and how it fell.
		if (CWikiSieges.Told(r, pocket) is { Count: > 0 } siege)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			page.Lead.AddRange(siege);
		}

		// Its land as it formed, at its largest and last, on small maps of the place.
		if (CWikiPocketMap.Strip(r, pocket, trapped, encircler, war, holding: end < 0) is { } strip)
		{
			// What the counters are, and why a caption's divisions may be fewer than the infobox's.
			var section = new CWikiSection(w.Text("WIKI_SECTION_POCKET_MAP", "Map"))
			{
				Hint = w.Text("WIKI_POCKET_MAP_HINT", "Each map draws the trapped divisions found in the pocket's land at its hour, and the divisions of the encircler's side in the land beside it; the figure under a stack is its men at the month's turn before. A caption counts the divisions drawn and their men, which may be fewer than the record counted: it counts a division at the next step of a move out of the enemy's land, which the map cannot place."),
			};
			section.Blocks.Add(new CWikiBlock { MapStrip = strip });
			page.Sections.Add(section);
		}

		// The battles fought at its place while it held: those that made it, broke it or ended it.
		long until = end < 0 ? r.Now : end;
		var fought = r.AllBattles().Where(b => r.Eng(b).Kind == OpenHOI3.Sim.Combat.ECombatKind.Land && r.Eng(b).Province == province
			&& r.Eng(b).Start >= formed && r.Eng(b).Start <= until && (access?.IsBattleVisible(b) ?? true)).OrderBy(b => r.Eng(b).Start).ToList();
		if (fought.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES_IN_IT", "Battles in it"));
			section.Blocks.Add(new CWikiBlock { Table = CWikiBattlesPage.BattleTable(r, fought, access) });
			page.Sections.Add(section);
		}

		var visibleLosses = access is { FullAccess: false }
			? losses.Where(l => access.IsUnitKnown(lost[l, CWikiRecord.C(lost, "unit")])).ToList()
			: losses;
		if (visibleLosses.Count > 0)
		{
			var table = new CWikiTable { Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_UNIT", "Unit"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_WHY", "Why"), false), (w.Text("WIKI_COL_DATE", "Date"), false) });
			foreach (int l in visibleLosses)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Unit(r, lost[l, CWikiRecord.C(lost, "unit")]), CWikiWarPage.FlagCell(r, r.Text(lost[l, CWikiRecord.C(lost, "owner")])),
					Plain(CWikiUnitPage.Why(w, (EUnitRemoval)lost[l, CWikiRecord.C(lost, "reason")])), Plain(w.ShortDate(lost[l, CWikiRecord.C(lost, "lost")])) }, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_LOST_IN_IT", "Divisions lost in it"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		CWikiNavbox.AddWar(r, page, war);
		return page;
	}

	/// <summary>
	/// The campaign a pocket was part of, as a campaign's page lists its pockets: of its war, between its two countries -
	/// both fought in it - formed while it was fought or in the month after, and in its area (<see cref="InArea"/>); the one
	/// it formed during first. Two campaigns of a war fought at once are told apart by where.
	/// </summary>
	public static CWikiCampaign? CampaignOf(CWikiRecord r, int war, int pocket, int province, long formed, string trapped, string encircler)
	{
		if (war == 0)
		{
			return null;
		}
		CWikiCampaign? after = null;
		foreach (CWikiCampaign c in r.Campaigns(war, out _))
		{
			long from = c.Engagements[0].Start, to = c.Engagements.Max(e => e.End);
			if (formed < from || formed > to + AfterHours)
			{
				continue;
			}
			var countries = new HashSet<string>(c.Battles.SelectMany(b => r.CampCountries(b, 1).Concat(r.CampCountries(b, 2))));
			if (!countries.Contains(trapped) || !countries.Contains(encircler) || !InArea(r, Area(r, c), pocket, province))
			{
				continue;
			}
			if (formed <= to)
			{
				return c;
			}
			after ??= c;
		}
		return after;
	}

	/// <summary>
	/// A campaign's area, where its pockets are found: the provinces of its battles and the land beside them
	/// (<see cref="Maps.CWikiCampaignMap.Area"/>); without a map, its battles' provinces alone.
	/// </summary>
	public static HashSet<int> Area(CWikiRecord r, CWikiCampaign c) => Maps.CWikiCampaignMap.Area(r, c) ?? c.Engagements.Select(e => e.Province).ToHashSet();

	/// <summary>
	/// Whether a pocket was in an area: a province of it there as it formed or at any stage the record wrote - its own
	/// province alone where it wrote none.
	/// </summary>
	public static bool InArea(CWikiRecord r, HashSet<int> area, int pocket, int province)
	{
		if (area.Contains(province))
		{
			return true;
		}
		CPlaythroughTable provinces = r.T("pocket_province");
		return provinces.Where(CWikiRecord.C(provinces, "pocket"), pocket).Any(row => area.Contains(provinces[row, CWikiRecord.C(provinces, "province")]));
	}

	/// <summary>A pocket formed this long after a campaign's last battle ended is still its: the encirclement it fought for.</summary>
	public const long AfterHours = 31 * 24;

	/// <summary>A sentence as a clause after a semicolon: its first letter small, its full stop gone.</summary>
	private static string Clause(string sentence) =>
		sentence.Length == 0 ? sentence : char.ToLowerInvariant(sentence[0]) + sentence[1..].TrimEnd('.');

	/// <summary>How a pocket's end is told, a sentence for each way: "It lasted 102 days, and the trapped divisions broke out."</summary>
	public static string Told(CWikiWords w, int outcome, string after) => outcome switch
	{
		(int)EPocketEnd.Relieved => w.Text("WIKI_POCKET_TOLD_RELIEVED", "It lasted $N$ and was relieved.", ("N", after)),
		(int)EPocketEnd.BrokeOut => w.Text("WIKI_POCKET_TOLD_BROKE_OUT", "It lasted $N$, and the trapped divisions broke out.", ("N", after)),
		(int)EPocketEnd.Destroyed => w.Text("WIKI_POCKET_TOLD_DESTROYED", "It lasted $N$ and was destroyed.", ("N", after)),
		(int)EPocketEnd.Overrun => w.Text("WIKI_POCKET_TOLD_OVERRUN", "It lasted $N$ and was overrun.", ("N", after)),
		(int)EPocketEnd.Joined => w.Text("WIKI_POCKET_TOLD_JOINED", "It lasted $N$, then met another pocket and went on as part of it.", ("N", after)),
		WithTheWar => w.Text("WIKI_POCKET_TOLD_WAR", "It lasted $N$ and ended with the war.", ("N", after)),
		_ => w.Text("WIKI_POCKET_TOLD_DISSOLVED", "It lasted $N$ and dissolved.", ("N", after)),
	};

	/// <summary>
	/// The pockets of a war, those formed between two hours and - with <paramref name="among"/> - between two of its
	/// countries, the trapped and the encircler both: a section that tells the largest and lists every one, the largest
	/// first, ten shown before "Show all". <paramref name="campaignEnd"/>: a campaign's last battle's end, after which a
	/// pocket of it formed "soon after". <paramref name="where"/>: those of a pocket and its province alone, a campaign's
	/// of its area; <paramref name="hint"/>: the rule, behind the list's "[?]".
	/// </summary>
	public static void AddPockets(CWikiRecord r, CWikiPage page, int war, long from = 0, long to = long.MaxValue, HashSet<string>? among = null, long campaignEnd = long.MaxValue,
		Func<int, int, bool>? where = null, string? hint = null, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable started = r.T("pocket_started");
		var rows = started.Where(CWikiRecord.C(started, "war"), war).Where(row =>
		{
			int pocket = started[row, CWikiRecord.C(started, "pocket")];
			if (access is { FullAccess: false } && !access.IsPocketVisible(pocket))
			{
				return false;
			}
			long formed = started[row, CWikiRecord.C(started, "formed")];
			return formed >= from && formed <= to && (among is null || among.Contains(r.Text(started[row, CWikiRecord.C(started, "country")]))
				&& among.Contains(r.Text(started[row, CWikiRecord.C(started, "encircler")])))
				&& (where is null || where(pocket, started[row, CWikiRecord.C(started, "province")]));
		}).ToList();
		if (rows.Count == 0)
		{
			return;
		}
		int P(int row) => started[row, CWikiRecord.C(started, "pocket")];
		List<CWikiRun> Link(int row) => new() { new CWikiRun(Name(r, row), new CWikiAddress(EWikiKind.Pocket, P(row).ToString())) };
		int biggest = rows.OrderByDescending(row => started[row, CWikiRecord.C(started, "men")]).First();
		long bigEnd = Ended(r, P(biggest), out int bigOutcome);
		long bigFormed = started[biggest, CWikiRecord.C(started, "formed")];
		var section = new CWikiSection(w.Text("WIKI_SECTION_POCKETS", "Encirclements"));
		section.Text(w.Runs(rows.Count == 1 ? "WIKI_POCKETS_LEAD_ONE" : "WIKI_POCKETS_LEAD",
			rows.Count == 1 ? "One pocket formed: the $NAME$, which trapped $D$ of $C$, $MEN$ men, on $DATE$; $FATE$."
				: "$N$ pockets formed. The largest, the $NAME$, trapped $D$ of $C$, $MEN$ men, on $DATE$; $FATE$.",
			("N", Plain(CWikiWords.Capital(w.Count(rows.Count)))), ("NAME", Link(biggest)),
			("D", Plain(w.Counted(started[biggest, CWikiRecord.C(started, "divisions")], "WIKI_N_DIVISIONS", "division", "divisions"))), ("C", Prose(r, r.Text(started[biggest, CWikiRecord.C(started, "country")]))),
			("MEN", Plain(CWikiWords.Figure(started[biggest, CWikiRecord.C(started, "men")]))),
			// A campaign's pocket may form in the month after its last battle: the encirclement it fought for.
			("DATE", Plain(bigFormed > campaignEnd ? w.Text("WIKI_POCKET_SOON_AFTER", "$DATE$, soon after the campaign's last battle", ("DATE", w.Date(bigFormed))) : w.Date(bigFormed))),
			("FATE", Plain(bigEnd < 0 ? w.Text("WIKI_POCKET_STILL", "it is still holding out")
				: Clause(Told(w, bigOutcome, w.Counted(CWikiRecord.Days(bigFormed, bigEnd), "WIKI_N_DAYS", "day", "days")))))));
		var table = new CWikiTable { Cap = 10 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_POCKET", "Pocket"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_TRAPPED", "Trapped"), false),
			(w.Text("WIKI_COL_ENCIRCLED_BY", "Encircled by"), false), (w.Text("WIKI_COL_DIVISIONS", "Divisions"), true), (w.Text("WIKI_COL_MEN", "Men"), true),
			(w.Text("WIKI_COL_FATE", "Fate"), false) });
		// Every one, the largest first: the ten largest shown, the rest behind "Show all".
		foreach (int row in rows.OrderByDescending(row => started[row, CWikiRecord.C(started, "men")]).ThenBy(row => started[row, CWikiRecord.C(started, "formed")]))
		{
			long formed = started[row, CWikiRecord.C(started, "formed")];
			long end = Ended(r, P(row), out int outcome);
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Link(row), Plain(end < 0 ? w.OpenSpan(formed, cell: true) : w.ShortSpan(formed, end)), CWikiWarPage.FlagCell(r, r.Text(started[row, CWikiRecord.C(started, "country")])),
				CWikiWarPage.FlagCell(r, r.Text(started[row, CWikiRecord.C(started, "encircler")])), Plain(CWikiWords.Figure(started[row, CWikiRecord.C(started, "divisions")])),
				Plain(CWikiWords.Figure(started[row, CWikiRecord.C(started, "men")])), Plain(Fate(w, outcome)),
			}, false));
		}
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = hint });
		page.Sections.Add(section);
	}
}
