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
/// at its most and losses; told - between whom, how many battles, who opened it and how it closed; its course - where
/// it opened, its bloodiest battle, each side's battles won; its bloodiest battles, its encirclements and each country's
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
		CPlaythroughTable units = r.T("battle_unit");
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
		// most. Its battles' camps name every country in it, those that have lost nothing yet too. The losses are strength in
		// thousandths, summed exact and made men once.
		var fought = new Dictionary<string, long>();
		var led = new Dictionary<int, int>();
		foreach (var e in c.Engagements)
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), e.Number))
			{
				string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
				fought[owner] = fought.GetValueOrDefault(owner) + units[row, CWikiRecord.C(units, "strength_lost")];
			}
			foreach (var open in r.OpenLosses(e.Number))
			{
				fought[open.Owner] = fought.GetValueOrDefault(open.Owner) + open.Lost;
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

		// The men in the field, a side a line: at each month's turn about the campaign, the land units in its battles'
		// provinces and beside them, as its maps count them - never every unit of the theatres it touched.
		var fieldedAt = Maps.CWikiCampaignMap.Fielded(r, c);
		SortedDictionary<long, long[]> fielded = fieldedAt?.Men ?? new();
		// Its strength at its most: at the month's turn of the most men of both sides together from its opening to its end,
		// dated. A campaign fought between two turns has none: its strength at the start then, at the last month's turn at or
		// before its opening, else the first after it while it was still fought, as its first map counts it - dated, as that turn
		// may fall some days from its first battle - and no row where neither is.
		long peakTurn = fieldedAt?.Peak ?? -1, startTurn = fieldedAt?.Start ?? -1;
		long[]? atStart = peakTurn < 0 && startTurn >= 0 && fielded[startTurn].Sum() > 0 ? fielded[startTurn] : null;

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Campaign, id.ToString()), c.Display)
		{
			Kind = w.Text("WIKI_KIND_CAMPAIGN", "Campaign"),
			From = Join(Plain(w.Text("WIKI_PART_OF", "Part of the ")), War(r, c.War)),
			InfoboxTitle = c.Display,
			MapProvince = c.Engagements[0].Province,
		};
		// Its maps: under its course, and in its infobox one drawn on the day its strength row counts - else as it opened - in
		// the mixed mode, plainly captioned by its date.
		CWikiMapScene? scene = CWikiCampaignMap.Scene(r, c, out CWikiMapMoment? boxed);
		if (scene is not null && boxed is not null)
		{
			page.InfoboxMap = CWikiCampaignMap.Infobox(w, scene, boxed);
		}
		var list = new CWikiAddress(EWikiKind.Battles, $"campaign-{id}");
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(r.CampaignDates(c)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = new() { new CWikiRun(CWikiWords.Figure(c.Battles.Count), list) } });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Lines(r, side1), Right = Lines(r, side2) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CWikiRun> LeaderLines(List<int> l) => l.Count == 0 ? Plain("–") : l.Select((x, i) => i == 0 ? Leader(r, x) : Join(Plain("\n"), Leader(r, x))).SelectMany(x => x).ToList();
		page.Infobox.Add(new CWikiInfoRow { Left = LeaderLines(Leaders(side1)), Right = LeaderLines(Leaders(side2)) });
		if (peakTurn >= 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_STRENGTH_AT_MOST_ON", "Strength (at most, $DATE$)",
				("DATE", w.ShortDate(peakTurn))), Band = true });
			page.Infobox.Add(new CWikiInfoRow { Left = Plain(CWikiWarPage.MenText(w, fielded[peakTurn][0])), Right = Plain(CWikiWarPage.MenText(w, fielded[peakTurn][1])) });
		}
		else if (atStart is { } start)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_STRENGTH_AT_START_ON", "Strength (at start, $DATE$)",
				("DATE", w.ShortDate(startTurn))), Band = true });
			page.Infobox.Add(new CWikiInfoRow { Left = Plain(CWikiWarPage.MenText(w, start[0])), Right = Plain(CWikiWarPage.MenText(w, start[1])) });
		}
		long lost1 = CWikiRecord.Men(side1.Sum(t => fought[t])), lost2 = CWikiRecord.Men(side2.Sum(t => fought[t]));
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CASUALTIES", "Casualties and losses"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Plain(CWikiWarPage.MenText(w, lost1)), Right = Plain(CWikiWarPage.MenText(w, lost2)) });

		// The lead: between whom, of which war, how many battles, who opened it and how it closed.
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
		// How it ended, a sentence after who opened it: the day its last battle to end ended, that battle and its victor and grade
		// as its own page words them - or, in the sentence before, that it is still being fought. A campaign of one battle
		// has said it already.
		int last = c.Battles.OrderBy(r.BattleEnd).Last();
		List<CWikiRun> ended = new();
		if (!going && c.Battles.Count > 1)
		{
			int victor = r.Victor(last);
			string result = "";
			if (victor != 0)
			{
				(CWikiCamp one, CWikiCamp other) = CWikiCampName.OfBattle(r, last);
				result = CWikiBattleGrade.Phrase(r, last, victor == 1 ? one : other);
			}
			(string, IReadOnlyList<CWikiRun>)[] values =
			{
				("LAST", Battle(r, last)), ("DATE", Plain(w.Date(r.BattleEnd(last)))), ("A", Plain(w.A(result))), ("RESULT", Plain(result)),
			};
			// The battle that opened it may be the last to end, too.
			ended = (last == opening, result.Length > 0) switch
			{
				(true, true) => w.Runs("WIKI_CAMPAIGN_LEAD_ENDED_SAME", "It ended on $DATE$, when that battle ended in $A$ $RESULT$.", values),
				(true, false) => w.Runs("WIKI_CAMPAIGN_LEAD_ENDED_SAME_DRAWN", "It ended on $DATE$, when that battle ended.", values),
				(false, true) => w.Runs("WIKI_CAMPAIGN_LEAD_ENDED", "It ended on $DATE$ with the $LAST$, $A$ $RESULT$.", values),
				(false, false) => w.Runs("WIKI_CAMPAIGN_LEAD_ENDED_DRAWN", "It ended on $DATE$ with the $LAST$.", values),
			};
		}
		page.Lead.AddRange(going
			? w.Runs("WIKI_CAMPAIGN_LEAD_GOING", "The $NAME$ has been fought since $DATE$, $BETWEEN$, part of the $WAR$. So far it has seen $N$; $OPENER$ opened it with the $FIRST$$CLOSED$.",
				("NAME", Bold(c.Display)), ("DATE", Plain(w.Date(from))), ("BETWEEN", between), ("WAR", War(r, c.War)),
				("N", Plain(w.Counted(c.Battles.Count, "WIKI_N_BATTLES", "battle", "battles"))), ("OPENER", CWikiWarPage.Named(r, opener)), ("FIRST", Battle(r, opening)),
				("CLOSED", Plain(w.Text("WIKI_CAMPAIGN_LEAD_STILL", ", and it is still being fought"))))
			: w.Runs("WIKI_CAMPAIGN_LEAD_OVER", "The $NAME$ was fought $DATES$, $BETWEEN$, part of the $WAR$. It comprised $N$; $OPENER$ opened it with the $FIRST$.",
				("NAME", Bold(c.Display)), ("DATES", Plain(w.Span(from, to))), ("BETWEEN", between), ("WAR", War(r, c.War)),
				("N", Plain(w.Counted(c.Battles.Count, "WIKI_N_BATTLES", "battle", "battles"))), ("OPENER", CWikiWarPage.Named(r, opener)), ("FIRST", Battle(r, opening))));
		if (ended.Count > 0)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			page.Lead.AddRange(ended);
		}

		// Its course: where it opened, its bloodiest battle, each side's battles won - how it closed is the lead's.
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
		var told = new CWikiSection(w.Text("WIKI_SECTION_COURSE_CAMPAIGN", "Course"));
		told.Text(course.Where(x => x.Count > 0).Select((x, i) => i == 0 ? x : Join(Plain(" "), x)).SelectMany(x => x).ToList());
		if (scene is not null)
		{
			told.Blocks.Add(new CWikiBlock { MapStrip = CWikiMapStrip.Of(scene, EWikiMapLayout.Slider) });
		}
		page.Sections.Add(told);

		// Its bloodiest battles and its pockets, as the war's page has them; each country's losses.
		if (CWikiBattlesPage.MajorBattles(r, c.Battles, list, c.Battles.Count) is { } major)
		{
			page.Sections.Add(major);
		}
		// Its pockets are those of its area: one with a province in its battles' provinces or beside them, as it formed or
		// at any stage the record wrote - its own province alone where it wrote none. Without a map, its battles' provinces alone.
		HashSet<int> area = Maps.CWikiCampaignMap.Area(r, c) ?? c.Engagements.Select(e => e.Province).ToHashSet();
		CPlaythroughTable pocketProvinces = r.T("pocket_province");
		bool InArea(int pocket, int province) => area.Contains(province)
			|| pocketProvinces.Where(CWikiRecord.C(pocketProvinces, "pocket"), pocket).Any(row => area.Contains(pocketProvinces[row, CWikiRecord.C(pocketProvinces, "province")]));
		CWikiPocketPage.AddPockets(r, page, c.War, from, to + CWikiPocketPage.AfterHours, new HashSet<string>(side1.Concat(side2)), campaignEnd: to, where: InArea,
			hint: w.Text("WIKI_NOTE_CAMPAIGN_POCKETS", "The pockets of the campaign's countries formed while it was fought or in the month after it, with a province in the provinces of its battles or beside them."));
		if (lost1 + lost2 > 0)
		{
			var losses = new CWikiSection(w.Text("WIKI_SECTION_CASUALTIES", "Casualties"));
			losses.Blocks.Add(new CWikiBlock
			{
				Table = CWikiWarPage.SideTable(r, new[] { (side1, lead1), (side2, lead2) }, new[] { w.Text("WIKI_COL_MEN_LOST", "Men lost") }, t => new[] { fought[t] },
					shown: (_, exact) => CWikiRecord.Men(exact)),
				Hint = w.Text("WIKI_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule."),
			});
			page.Sections.Add(losses);
		}

		// Statistics: the men in the field.
		if (fielded.Count > 1 && fielded.Values.Any(v => v.Sum() > 0))
		{
			var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN", "Men") };
			chart.Lines.Add((CWikiWarPage.SideLabel(r, side1, lead1), 0));
			chart.Lines.Add((CWikiWarPage.SideLabel(r, side2, lead2), 1));
			foreach ((long hour, long[] values) in fielded)
			{
				chart.Points.Add(((int)(hour / OpenHOI3.Sim.CGameState.HoursPerDay), values));
			}
			var stat = new CWikiSection(w.Text("WIKI_STAT_FIELDED_ONLY", "Men in the field"));
			stat.Blocks.Add(new CWikiBlock { Chart = chart, Hint = w.Text("WIKI_NOTE_FIELDED_AREA", "On the first of each month, the men of each side's land units in the provinces of the campaign's battles and beside them, each country counted on its side while it was in the war.") });
			CWikiWarShape.ShadeCampaignBattles(r, stat, chart, c.Battles);
			page.Statistics.Add(stat);
		}
		CWikiNavbox.AddCampaign(r, page, c);
		CWikiNavbox.AddWar(r, page, c.War);
		return page;
	}
}
