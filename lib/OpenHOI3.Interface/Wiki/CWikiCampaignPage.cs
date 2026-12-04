using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A campaign's page (<c>docs/mechanics/wiki.md</c>, section 4): its dates, battles, sides, foremost commanders, strength
/// as it began and losses; told - between whom, how many battles, who opened it; its course - where it opened, its
/// bloodiest battle, each side's battles won, its last; its bloodiest battles, its encirclements and each country's
/// losses; in its statistics, the men each side had in the field month by month.
/// </summary>
public static class CWikiCampaignPage
{
	public static CWikiPage? Build(CWikiRecord r, int id)
	{
		if (r.Campaign(id) is not { } c)
		{
			return null;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit"), months = r.T("unit_month"), created = r.T("unit_created");
		// Each country's side as the campaign opened; a figure of an hour is credited to the side its country was on then.
		Dictionary<string, int> sides = r.SideSpans(c.War).Keys.ToDictionary(t => t, t => r.SideAt(c.War, t, c.Engagements[0].Start));
		string lead1 = c.First, lead2 = c.Second;
		// The campaign's first named the war's attackers' side.
		if (sides.GetValueOrDefault(lead1) == 2 || sides.GetValueOrDefault(lead2) == 1)
		{
			(lead1, lead2) = (lead2, lead1);
		}
		long from = c.Engagements[0].Start, to = c.Engagements.Max(e => e.End);
		bool going = !c.Battles.All(r.BattleOver);

		// Who fought in it, their losses on land - an engagement still being fought, what it has cost so far - and who led
		// most. Its battles' camps name every country in it, those that have lost nothing yet too.
		var fought = new Dictionary<string, long>();
		var led = new Dictionary<int, int>();
		foreach (var e in c.Engagements)
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), e.Number))
			{
				string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
				fought[owner] = fought.GetValueOrDefault(owner) + CWikiRecord.Men(units[row, CWikiRecord.C(units, "strength_lost")]);
			}
			foreach (var open in r.OpenLosses(e.Number))
			{
				fought[open.Owner] = fought.GetValueOrDefault(open.Owner) + CWikiRecord.Men(open.Lost);
			}
			foreach (int leader in new[] { e.AttackerLeader, e.DefenderLeader }.Where(l => l != 0))
			{
				led[leader] = led.GetValueOrDefault(leader) + 1;
			}
		}
		foreach (string tag in c.Battles.SelectMany(b => r.CampCountries(b, 1).Concat(r.CampCountries(b, 2))).Concat(new[] { lead1, lead2 }).Where(t => t.Length > 0))
		{
			fought.TryAdd(tag, 0);
		}
		List<string> Side(int side, string lead) => fought.Keys.Where(t => sides.GetValueOrDefault(t) == side)
			.OrderBy(t => t != lead).ThenByDescending(t => fought[t]).ThenBy(t => t).ToList();
		List<string> side1 = Side(1, lead1), side2 = Side(2, lead2);
		List<int> Leaders(List<string> side) => led.Where(p => side.Contains(CWikiAsOf.LeaderCountry(r, p.Key)))
			.OrderByDescending(p => p.Value).Select(p => p.Key).Take(3).ToList();

		// The men in the field, a side a line: the land units in the theatres of its battles, on the first of each month, of
		// each country while it was in the war, as the war's men under arms count them.
		var members = r.WarSpans(c.War);
		var landUnit = new HashSet<int>();
		for (int row = 0; row < created.Count; row++)
		{
			if ((EUnitKind)created[row, CWikiRecord.C(created, "kind")] is EUnitKind.Division or EUnitKind.Corps or EUnitKind.Army or EUnitKind.ArmyGroup or EUnitKind.Theatre)
			{
				landUnit.Add(created[row, CWikiRecord.C(created, "unit")]);
			}
		}
		var theatres = new HashSet<int>(c.Engagements.SelectMany(e => new[] { e.AttackerTheatre, e.DefenderTheatre }).Where(t => t != 0));
		var fielded = new SortedDictionary<long, long[]>();
		for (int row = months.FirstAtOrAfter(from - 31 * 24); row < months.Count && months.Hours[row] <= to + 31 * 24; row++)
		{
			int unit = months[row, CWikiRecord.C(months, "unit")];
			string owner = r.Text(months[row, CWikiRecord.C(months, "owner")]);
			int side = sides.ContainsKey(owner) ? r.SideAt(c.War, owner, months.Hours[row]) : 0;
			if (side == 0 || (members.TryGetValue(owner, out var m) && !CWikiRecord.InWarAt(m.Spans, months.Hours[row])) || !theatres.Contains(months[row, CWikiRecord.C(months, "theatre")]) || !landUnit.Contains(unit))
			{
				continue;
			}
			long[] at = fielded.TryGetValue(months.Hours[row], out var s) ? s : fielded[months.Hours[row]] = new long[2];
			at[side - 1] += months[row, CWikiRecord.C(months, "strength")] / 10;
		}

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Campaign, id.ToString()), c.Display)
		{
			Kind = w.Text("WIKI_KIND_CAMPAIGN", "Campaign"),
			From = Join(Plain(w.Text("WIKI_PART_OF", "Part of the ")), War(r, c.War)),
			InfoboxTitle = c.Display,
			MapProvince = c.Engagements[0].Province,
		};
		var list = new CWikiAddress(EWikiKind.Battles, $"campaign-{id}");
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(r.CampaignDates(c)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = new() { new CWikiRun(CWikiWords.Figure(c.Battles.Count), list) } });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Lines(r, side1), Right = Lines(r, side2) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CWikiRun> LeaderLines(List<int> l) => l.Count == 0 ? Plain("–") : l.Select((x, i) => i == 0 ? Leader(r, x) : Join(Plain("\n"), Leader(r, x))).SelectMany(x => x).ToList();
		page.Infobox.Add(new CWikiInfoRow { Left = LeaderLines(Leaders(side1)), Right = LeaderLines(Leaders(side2)) });
		if (fielded.Count > 0)
		{
			long[] start = fielded.First().Value;
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_STRENGTH_AT_START", "Strength (at start)"), Band = true });
			page.Infobox.Add(new CWikiInfoRow { Left = Plain(CWikiWarPage.MenText(w, start[0])), Right = Plain(CWikiWarPage.MenText(w, start[1])) });
		}
		long lost1 = side1.Sum(t => fought[t]), lost2 = side2.Sum(t => fought[t]);
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CASUALTIES", "Casualties and losses"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Plain(CWikiWarPage.MenText(w, lost1)), Right = Plain(CWikiWarPage.MenText(w, lost2)) });

		// The lead: between whom, of which war, how many battles, who opened it.
		int opening = c.Battles[0];
		string opener = r.CampCountries(opening, 1).FirstOrDefault() ?? "";
		List<CWikiRun> Names(List<string> side)
		{
			// One more than three is named too: never "and one others".
			var named = side.Take(side.Count == 4 ? 4 : 3).Select(t => Prose(r, t)).ToList();
			if (side.Count > 4)
			{
				named.Add(Plain(w.Text("WIKI_N_OTHERS", "$N$ others", ("N", w.Count(side.Count - 3)))));
			}
			return List(w, named);
		}
		bool coalition = side1.Count > 1 || side2.Count > 1;
		List<CWikiRun> between = w.Runs(coalition ? "WIKI_BETWEEN_SIDES" : "WIKI_BETWEEN", coalition ? "between $A$ on one side and $B$ on the other" : "between $A$ and $B$",
			("A", Names(side1)), ("B", Names(side2)));
		page.Lead.AddRange(w.Runs(going ? "WIKI_CAMPAIGN_LEAD_GOING" : "WIKI_CAMPAIGN_LEAD",
			going ? "The $NAME$ has been fought since $DATE$, $BETWEEN$, part of the $WAR$. So far it has seen $N$; $OPENER$ opened it with the $FIRST$."
				: "The $NAME$ was fought $DATES$, $BETWEEN$, part of the $WAR$. It comprised $N$; $OPENER$ opened it with the $FIRST$.",
			("NAME", Bold(c.Display)), ("DATES", Plain(w.Span(from, to))), ("DATE", Plain(w.Date(from))), ("BETWEEN", between), ("WAR", War(r, c.War)),
			("N", Plain(w.Counted(c.Battles.Count, "WIKI_N_BATTLES", "battle", "battles"))), ("OPENER", CWikiWarPage.Named(r, opener)), ("FIRST", Battle(r, opening))));

		// Its course: where it opened, its bloodiest battle, each side's battles won, how it ended.
		int SideWon(int battle) => r.Victor(battle) is int v and not 0 ? r.SideAt(c.War, r.CampCountries(battle, v).FirstOrDefault() ?? "", r.Eng(battle).Start) : 0;
		var course = new List<List<CWikiRun>>
		{
			w.Runs("WIKI_CAMPAIGN_OPENED", "It opened at $PLACE$ on $DATE$.", ("PLACE", Province(r, r.Eng(opening).Province)), ("DATE", Plain(w.Date(from)))),
		};
		int bloodiest = c.Battles.OrderByDescending(r.LandMenLost).First();
		if (r.LandMenLost(bloodiest) > 0 && c.Battles.Count > 1)
		{
			course.Add(w.Runs("WIKI_CAMPAIGN_BLOODIEST", "Its bloodiest battle was the $B$, which cost $N$.", ("B", Battle(r, bloodiest)),
				("N", Plain(CWikiWarPage.MenText(w, r.LandMenLost(bloodiest))))));
		}
		int won1 = c.Battles.Count(b => SideWon(b) == 1), won2 = c.Battles.Count(b => SideWon(b) == 2);
		if (won1 + won2 > 0)
		{
			course.Add(w.Runs("WIKI_CAMPAIGN_WON", "$A$ won $N$ and $B$ $M$.", ("A", CWikiWarPage.SideName(r, side1, lead1, capital: true)),
				("N", Plain(w.Text("WIKI_N_OF_ITS_BATTLES", "$N$ of its battles", ("N", w.CountNone(won1))))), ("B", CWikiWarPage.SideName(r, side2, lead2)),
				("M", Plain(w.CountNone(won2)))));
		}
		int last = c.Battles.OrderBy(r.BattleEnd).Last();
		course.Add(going ? Plain(w.Text("WIKI_CAMPAIGN_STILL", "It is still being fought."))
			: c.Battles.Count > 1 ? w.Runs("WIKI_CAMPAIGN_LAST", "Its last battle, the $B$, ended on $DATE$.", ("B", Battle(r, last)), ("DATE", Plain(w.Date(r.BattleEnd(last)))))
			: new());
		var told = new CWikiSection(w.Text("WIKI_SECTION_COURSE_CAMPAIGN", "Course"));
		told.Text(course.Where(x => x.Count > 0).Select((x, i) => i == 0 ? x : Join(Plain(" "), x)).SelectMany(x => x).ToList());
		AddMaps(r, told, c);
		page.Sections.Add(told);

		// Its bloodiest battles and its pockets, as the war's page has them; each country's losses.
		if (CWikiBattlesPage.MajorBattles(r, c.Battles, list, c.Battles.Count) is { } major)
		{
			page.Sections.Add(major);
		}
		CWikiPocketPage.AddPockets(r, page, c.War, from, to + CWikiPocketPage.AfterHours, new HashSet<string>(side1.Concat(side2)), campaignEnd: to);
		if (lost1 + lost2 > 0)
		{
			var losses = new CWikiSection(w.Text("WIKI_SECTION_CASUALTIES", "Casualties"));
			losses.Blocks.Add(new CWikiBlock
			{
				Table = CWikiWarPage.SideTable(r, new[] { (side1, lead1), (side2, lead2) }, new[] { w.Text("WIKI_COL_MEN_LOST", "Men lost") }, t => new[] { fought[t] }),
				Hint = w.Text("WIKI_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule."),
			});
			page.Sections.Add(losses);
		}

		// Statistics: the men in the field.
		if (fielded.Count > 1)
		{
			var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN", "Men") };
			chart.Lines.Add((CWikiWarPage.SideLabel(r, side1, lead1), 0));
			chart.Lines.Add((CWikiWarPage.SideLabel(r, side2, lead2), 1));
			foreach ((long hour, long[] values) in fielded)
			{
				chart.Points.Add(((int)(hour / OpenHOI3.Sim.CGameState.HoursPerDay), values));
			}
			var stat = new CWikiSection(w.Text("WIKI_STAT_FIELDED_ONLY", "Men in the field"));
			stat.Blocks.Add(new CWikiBlock { Chart = chart, Hint = w.Text("WIKI_NOTE_FIELDED", "On the first of each month, the land units of each side's countries while at war, in the campaign's theatres.") });
			CWikiWarShape.ShadeCampaignBattles(r, stat, chart, c.Battles);
			page.Statistics.Add(stat);
		}
		CWikiNavbox.AddCampaign(r, page, c);
		CWikiNavbox.AddWar(r, page, c.War);
		return page;
	}

	/// <summary>
	/// The campaign's maps under its course (<c>wiki.md</c>, section 5a): its land at its start, at its most men and at its
	/// end, each side's men written over its land (<see cref="CWikiCampaignMap"/>), one picture stepped through by a slider
	/// that plays; nothing where it has none.
	/// </summary>
	private static void AddMaps(CWikiRecord r, CWikiSection course, CWikiCampaign c)
	{
		if (CWikiCampaignMap.Scene(r, c) is { } scene)
		{
			course.Blocks.Add(new CWikiBlock { MapStrip = CWikiMapStrip.Of(scene, EWikiMapLayout.Slider) });
		}
	}
}
