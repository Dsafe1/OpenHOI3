using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A campaign's page (<c>docs/mechanics/pedia.md</c>, section 4): its dates, sides, foremost commanders, strength as it
/// began and losses; told - who opened it, where, how long; its bloodiest battles and a link to all of them; its
/// encirclements; in its statistics, the men each side had in the field month by month and each country's losses.
/// </summary>
public static class CPediaCampaignPage
{
	public static CPediaPage? Build(CPediaRecord r, int id)
	{
		if (r.Campaign(id) is not { } c)
		{
			return null;
		}
		CPediaWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit"), months = r.T("unit_month"), created = r.T("unit_created");
		Dictionary<string, int> sides = r.WarSides(c.War);
		string lead1 = c.First, lead2 = c.Second;
		// The campaign's first named the war's attackers' side.
		if (sides.GetValueOrDefault(lead1) == 2 || sides.GetValueOrDefault(lead2) == 1)
		{
			(lead1, lead2) = (lead2, lead1);
		}
		long from = c.Engagements[0].Start, to = c.Engagements.Max(e => e.End);

		// Who fought in it, their losses on land, and who led most.
		var fought = new Dictionary<string, long>();
		var led = new Dictionary<int, int>();
		foreach (var e in c.Engagements)
		{
			foreach (int row in units.Where(CPediaRecord.C(units, "battle"), e.Number))
			{
				string owner = r.Text(units[row, CPediaRecord.C(units, "owner")]);
				fought[owner] = fought.GetValueOrDefault(owner) + CPediaRecord.Men(units[row, CPediaRecord.C(units, "strength_lost")]);
			}
			foreach (int leader in new[] { e.AttackerLeader, e.DefenderLeader }.Where(l => l != 0))
			{
				led[leader] = led.GetValueOrDefault(leader) + 1;
			}
		}
		List<string> Side(int side) => fought.Keys.Where(t => sides.GetValueOrDefault(t) == side).OrderByDescending(t => fought[t]).ToList();
		List<string> side1 = Side(1), side2 = Side(2);
		List<int> Leaders(List<string> side) => led.Where(p => r.State.Leaders.TryGetValue(p.Key, out var l) && l.Country is { } t && side.Contains(t.Value))
			.OrderByDescending(p => p.Value).Select(p => p.Key).Take(3).ToList();

		// The men in the field, a side a line: the land units in the theatres of its battles, on the first of each month.
		var landUnit = new HashSet<int>();
		for (int row = 0; row < created.Count; row++)
		{
			if ((EUnitKind)created[row, CPediaRecord.C(created, "kind")] is EUnitKind.Division or EUnitKind.Corps or EUnitKind.Army or EUnitKind.ArmyGroup or EUnitKind.Theatre)
			{
				landUnit.Add(created[row, CPediaRecord.C(created, "unit")]);
			}
		}
		var theatres = new HashSet<int>(c.Engagements.SelectMany(e => new[] { e.AttackerTheatre, e.DefenderTheatre }).Where(t => t != 0));
		var fielded = new SortedDictionary<long, long[]>();
		for (int row = months.FirstAtOrAfter(from - 31 * 24); row < months.Count && months.Hours[row] <= to + 31 * 24; row++)
		{
			int unit = months[row, CPediaRecord.C(months, "unit")];
			int side = sides.GetValueOrDefault(r.Text(months[row, CPediaRecord.C(months, "owner")]));
			if (side == 0 || !theatres.Contains(months[row, CPediaRecord.C(months, "theatre")]) || !landUnit.Contains(unit))
			{
				continue;
			}
			long[] at = fielded.TryGetValue(months.Hours[row], out var s) ? s : fielded[months.Hours[row]] = new long[2];
			at[side - 1] += months[row, CPediaRecord.C(months, "strength")] / 10;
		}

		var page = new CPediaPage(new CPediaAddress(EPediaKind.Campaign, id.ToString()), c.Display)
		{
			Kind = w.Text("OHP_KIND_CAMPAIGN", "Campaign"),
			From = Join(Plain(w.Text("OHP_PART_OF", "Part of the ")), War(r, c.War)),
			InfoboxTitle = c.Display,
			MapProvince = c.Engagements[0].Province,
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_DATE", "Date"), Value = Plain(w.Span(from, to)) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BATTLES", "Battles"), Value = Plain(c.Battles.Count.ToString()) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CPediaInfoRow { Left = Lines(r, side1), Right = Lines(r, side2) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CPediaRun> LeaderLines(List<int> l) => l.Count == 0 ? Plain("–") : l.Select((x, i) => i == 0 ? Leader(r, x) : Join(Plain("\n"), Leader(r, x))).SelectMany(x => x).ToList();
		page.Infobox.Add(new CPediaInfoRow { Left = LeaderLines(Leaders(side1)), Right = LeaderLines(Leaders(side2)) });
		if (fielded.Count > 0)
		{
			long[] start = fielded.First().Value;
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_STRENGTH", "Strength"), Band = true });
			page.Infobox.Add(new CPediaInfoRow { Left = Plain(w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Figure(start[0])))),
				Right = Plain(w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Figure(start[1])))) });
		}
		long lost1 = side1.Sum(t => fought[t]), lost2 = side2.Sum(t => fought[t]);
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_CASUALTIES", "Casualties and losses"), Band = true });
		page.Infobox.Add(new CPediaInfoRow { Left = Plain(w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Figure(lost1)))),
			Right = Plain(w.Text("OHP_N_MEN", "$N$ men", ("N", CPediaWords.Figure(lost2)))) });

		int opening = c.Battles[0];
		string opener = r.CampCountries(opening, 1).FirstOrDefault() ?? "";
		page.Lead.AddRange(w.Runs("OHP_CAMPAIGN_LEAD", "The $NAME$ was fought $DATES$, between $A$ and $B$, part of the $WAR$: $N$. $OPENER$ opened it at the $FIRST$.",
			("NAME", Bold(c.Display)), ("DATES", Plain(w.Span(from, to))), ("A", List(w, side1.Take(3).Select(t => Country(r, t)))),
			("B", List(w, side2.Take(3).Select(t => Country(r, t)))), ("WAR", War(r, c.War)), ("N", Plain(w.Counted(c.Battles.Count, "OHP_N_BATTLES", "battle", "battles"))),
			("OPENER", Plain(r.Country(opener))), ("FIRST", Battle(r, opening))));

		// Its bloodiest battles, and all of them.
		long Men(int battle) => r.EngagementsOf(battle).Sum(n => units.Where(CPediaRecord.C(units, "battle"), n).Sum(row => CPediaRecord.Men(units[row, CPediaRecord.C(units, "strength_lost")])));
		var battles = new CPediaSection(w.Text("OHP_SECTION_BATTLES", "Battles"));
		battles.Text(Join(Plain(w.Text("OHP_CAMPAIGN_BLOODIEST", "Its bloodiest battles; ")),
			new List<CPediaRun> { new(w.Text("OHP_ALL_BATTLES", "all $N$ battles", ("N", c.Battles.Count.ToString())), new CPediaAddress(EPediaKind.Battles, $"campaign-{id}")) },
			Plain(w.Text("OHP_IN_A_LIST", " are in a list of their own."))));
		var table = new CPediaTable();
		table.Columns.AddRange(new[] { (w.Text("OHP_COL_BATTLE", "Battle"), false), (w.Text("OHP_COL_DATES", "Dates"), false), (w.Text("OHP_COL_VICTOR", "Victor"), false),
			(w.Text("OHP_COL_MEN_LOST", "Men lost"), true) });
		foreach (int battle in c.Battles.OrderByDescending(Men).Take(10))
		{
			var list = r.EngagementsOf(battle);
			int victor = r.Victor(battle);
			table.Rows.Add((new List<List<CPediaRun>> { Battle(r, battle), Plain(w.Span(r.Eng(list[0]).Start, r.BattleEnd(battle))),
				Plain(victor == 0 ? "–" : r.Adjective(r.CampCountries(battle, victor).FirstOrDefault() ?? "")), Plain(CPediaWords.Figure(Men(battle))) }, false));
		}
		battles.Blocks.Add(new CPediaBlock { Table = table });
		page.Sections.Add(battles);
		CPediaPocketPage.AddPockets(r, page, c.War, from, to + 31 * 24, new HashSet<string>(side1.Concat(side2)));

		// Statistics: the men in the field, and each country's losses.
		if (fielded.Count > 1)
		{
			var chart = new CPediaChart { Unit = w.Text("OHP_CHART_MEN", "Men") };
			chart.Lines.Add((w.Text("OHP_SIDE_AND_ALLIES", "$C$ and allies", ("C", r.Country(lead1))), 0));
			chart.Lines.Add((w.Text("OHP_SIDE_AND_ALLIES", "$C$ and allies", ("C", r.Country(lead2))), 1));
			foreach ((long hour, long[] values) in fielded)
			{
				chart.Points.Add(((int)(hour / OpenHOI3.Sim.CGameState.HoursPerDay), values));
			}
			var stat = new CPediaSection(w.Text("OHP_STAT_FIELDED_ONLY", "Men in the field"));
			stat.Blocks.Add(new CPediaBlock { Chart = chart, Note = w.Text("OHP_NOTE_FIELDED", "On the first of each month, the land units in the campaign's theatres.") });
			page.Statistics.Add(stat);
		}
		var byCountry = new CPediaTable();
		byCountry.Columns.AddRange(new[] { (w.Text("OHP_COL_COUNTRY", "Country"), false), (w.Text("OHP_COL_MEN", "Men"), true) });
		foreach ((List<string> side, string lead, long total) in new[] { (side1, lead1, lost1), (side2, lead2, lost2) })
		{
			byCountry.Rows.Add((new List<List<CPediaRun>> { Join(Country(r, lead), Plain(" " + w.Text("OHP_AND_ALLIES", "and allies"))), new() }, true));
			foreach (string t in side)
			{
				byCountry.Rows.Add((new List<List<CPediaRun>> { Country(r, t), Plain(CPediaWords.Figure(fought[t])) }, false));
			}
			byCountry.Rows.Add((new List<List<CPediaRun>> { Plain(w.Text("OHP_TOTAL", "Total")), Plain(CPediaWords.Figure(total)) }, true));
		}
		var losses = new CPediaSection(w.Text("OHP_STAT_CASUALTIES", "Casualties by country"));
		losses.Blocks.Add(new CPediaBlock { Table = byCountry, Note = w.Text("OHP_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule.") });
		page.Statistics.Add(losses);
		return page;
	}
}
