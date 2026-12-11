using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A campaign's page (<c>docs/mechanics/wiki.md</c>, section 4): its dates, result (<see cref="CWikiCampaignResult"/>), battles, sides, foremost commanders, strength
/// at its start and each side's at its most, and losses; told - between whom, how many battles, who opened it and how it closed; its course - where
/// it opened, its bloodiest battle, each side's battles won; its bloodiest battles, its encirclements and each country's
/// losses; in its statistics, the men each side had in the field month by month.
/// </summary>
public static class CWikiCampaignPage
{
	public static CWikiPage? Build(CWikiRecord r, int id) => Build(r, id, null);

	public static CWikiPage? Build(CWikiRecord r, int id, CWikiAccess? access)
	{
		if (access is { } a && !a.IsCampaignVisible(id))
		{
			return null;
		}
		// A campaign's id from before campaigns were grouped by place is the number of a battle now in another: its page is
		// that one's, as an engagement's number is its battle's page.
		if (r.CampaignAt(id) is not { } c)
		{
			return null;
		}
		if (c.AtSea)
		{
			return CWikiSeaCampaignPage.Build(r, c);
		}
		id = c.Id;
		bool restricted = access is { FullAccess: false } && !access.IsWarEnded(c.War);
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit");
		List<int> visBattles = restricted ? c.Battles.Where(access!.IsBattleVisible).ToList() : c.Battles;
		List<int> visSeaBattles = restricted ? c.SeaBattles.Where(access!.IsBattleVisible).ToList() : c.SeaBattles;
		var visEngagements = restricted
			? c.Engagements.Where(e => access!.IsBattleVisible(r.BattleOf(e.Number))).ToList()
			: c.Engagements;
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

		// Who fought in it and their losses on land - an engagement still being fought, what it has cost so far. Its battles'
		// camps name every country in it, those that have lost nothing yet too. The losses are strength in thousandths, summed
		// exact and made men once.
		var fought = new Dictionary<string, long>();
		foreach (var e in visEngagements)
		{
			bool fullBattle = !restricted || access!.BattleAccess(r.BattleOf(e.Number)) == EWikiBattleAccess.Full;
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), e.Number))
			{
				string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
				if (!restricted || fullBattle || access!.HasFullCountryAccess(owner) || (!e.Ongoing && e.End <= access.KnownUpToHour(owner)))
				{
					fought[owner] = fought.GetValueOrDefault(owner) + units[row, CWikiRecord.C(units, "strength_lost")];
				}
			}
			foreach (var open in r.OpenLosses(e.Number))
			{
				if (!restricted || access!.HasFullCountryAccess(open.Owner))
				{
					fought[open.Owner] = fought.GetValueOrDefault(open.Owner) + open.Lost;
				}
			}
		}
		// And the divisions it lost at sea, gone down with the fleets carrying them in its battles - at sea, or a landing's
		// assault from the sea on its land - in their engagements of its war.
		var drowned = CWikiCampaignResult.LostAtSea(r, c.War, restricted ? visBattles.Concat(visSeaBattles) : c.AllBattles)
			.Where(l => !restricted || access!.HasFullCountryAccess(l.Owner) || l.Hour <= access.KnownUpToHour(l.Owner))
			.GroupBy(l => l.Owner).ToDictionary(g => g.Key, g => (long)g.Count());
		foreach (string tag in visBattles.SelectMany(b => r.CampCountries(b, 1).Concat(r.CampCountries(b, 2))).Concat(new[] { lead1, lead2 }).Concat(drowned.Keys)
			.Where(t => t.Length > 0))
		{
			fought.TryAdd(tag, 0);
		}
		List<string> Side(int side, string lead) => fought.Keys.Where(t => sides.GetValueOrDefault(t) == side)
			.OrderBy(t => t != lead).ThenByDescending(t => fought[t]).ThenBy(t => t).ToList();
		List<string> side1 = Side(1, lead1), side2 = Side(2, lead2);
		// Its result, and its sides named as the result names its winner.
		CWikiCampaignResult.COutcome judged = CWikiCampaignResult.Judge(r, c);
		var named = new CWikiCampaignSides(r, side1, lead1, side2, lead2, judged.Hour);
		// Its commanders as a battle's infobox ranks them, over all its engagements (CWikiBattleCommanders), each side's three
		// of its countries.
		var commanderEngs = restricted
			? visEngagements.Where(e => access!.BattleAccess(r.BattleOf(e.Number)) == EWikiBattleAccess.Full).Select(e => e.Number)
			: c.Engagements.Select(e => e.Number);
		List<int> ranked = CWikiBattleCommanders.Ranked(r, commanderEngs, 0);
		List<int> Leaders(List<string> side) => ranked.Where(l => side.Contains(CWikiAsOf.LeaderCountry(r, l)) && (!restricted || access!.IsLeaderVisible(l))).Take(3).ToList();

		// The men in the field, a side a line: at each month's turn about the campaign, the land units in its battles'
		// provinces and beside them, as its maps count them - never every unit of the theatres it touched.
		var fieldedAt = Maps.CWikiCampaignMap.Fielded(r, c);
		SortedDictionary<long, long[]> fielded = fieldedAt?.Men ?? new();
		long startTurn = fieldedAt?.Start ?? -1;
		long?[] most = fieldedAt?.Most ?? new long?[2];
		if (restricted && fielded.Count > 0)
		{
			long HorizonOf(List<string> side) => side.Count == 0 ? r.Now
				: side.Min(t => access!.HasFullCountryAccess(t) ? r.Now : access.KnownUpToHour(t));
			long cut = System.Math.Min(HorizonOf(side1), HorizonOf(side2));
			var trimmed = new SortedDictionary<long, long[]>();
			foreach ((long hour, long[] vals) in fielded)
			{
				if (hour <= cut)
				{
					trimmed[hour] = vals;
				}
			}
			fielded = trimmed;
			if (startTurn >= 0 && !fielded.ContainsKey(startTurn))
			{
				startTurn = -1;
			}
			for (int s = 0; s < 2; s++)
			{
				if (most[s] is long m && !fielded.ContainsKey(m))
				{
					most[s] = null;
				}
			}
		}
		bool strength = startTurn >= 0 && (fielded[startTurn].Sum() > 0 || most.Any(m => m is not null));

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Campaign, id.ToString()), c.Display)
		{
			Kind = w.Text("WIKI_KIND_CAMPAIGN", "Campaign"),
			From = Join(Plain(w.Text("WIKI_PART_OF", "Part of the ")), War(r, c.War)),
			InfoboxTitle = c.Display,
			MapProvince = c.Engagements[0].Province,
		};
		if (restricted)
		{
			page.Hatnotes.Add(Plain(w.Text("WIKI_CAMPAIGN_INTEL_HATNOTE",
				"Foreign battle details, fielded strength and casualties in this ongoing war are limited to confirmed intelligence.")));
		}
		// Its maps: under its course, and in its infobox one drawn at the month's turn of its most men of both sides together -
		// else at its start's, else as it opened - in the mixed mode, plainly captioned by its date.
		bool hideMap = restricted && side1.Concat(side2).Any(t => !access!.HasFullCountryAccess(t));
		CWikiMapMoment? boxed = null;
		CWikiMapScene? scene = hideMap ? null : CWikiCampaignMap.Scene(r, c, named, out boxed);
		if (scene is not null && boxed is not null)
		{
			page.InfoboxMap = CWikiCampaignMap.Infobox(w, scene, boxed);
		}
		var list = new CWikiAddress(EWikiKind.Battles, $"campaign-{id}");
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(r.CampaignDates(c)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LOCATION", "Location"), Value = Location(r, c) });
		// Its result, as a battle's after where it was fought: none where the record cannot tell.
		if (CWikiCampaignResult.Text(r, c, judged, named) is { } outcome)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RESULT", "Result"), Value = outcome });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = new() { new CWikiRun(CWikiWords.Figure(visBattles.Count), list) } });
		// Its battles at sea, fought beside its land as it was amphibious: counted apart, its battles above being on land.
		if (visSeaBattles.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES_AT_SEA", "Battles at sea"), Value = new() { new CWikiRun(CWikiWords.Figure(visSeaBattles.Count), list) } });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Lines(r, side1), Right = Lines(r, side2) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CWikiRun> LeaderLines(List<int> l) => l.Count == 0 ? Plain("–") : l.Select((x, i) => i == 0 ? Leader(r, x) : Join(Plain("\n"), Leader(r, x))).SelectMany(x => x).ToList();
		page.Infobox.Add(new CWikiInfoRow { Left = LeaderLines(Leaders(side1)), Right = LeaderLines(Leaders(side2)) });
		if (strength)
		{
			List<CWikiRun> Strength(int side) => most[side] is long turn
				? CWikiBattlePage.Strength(w, fielded[startTurn][side], fielded[turn][side], turn)
				: CWikiBattlePage.Strength(w, fielded[startTurn][side], 0);
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_STRENGTH", "Strength"), Band = true });
			page.Infobox.Add(new CWikiInfoRow { Left = Strength(0), Right = Strength(1) });
		}
		long lost1 = CWikiRecord.Men(side1.Sum(t => fought[t])), lost2 = CWikiRecord.Men(side2.Sum(t => fought[t]));
		// And the divisions each side lost at sea and the warships it lost in its battles at sea, where any were, as an
		// encyclopedia's Guadalcanal counts its ships beside its men; headed by what it tells - men alone, "Casualties".
		(int ships1, int ships2) = CWikiCampaignResult.ShipsLost(r, c, c.SeaBattles);
		long drowned1 = side1.Sum(t => drowned.GetValueOrDefault(t)), drowned2 = side2.Sum(t => drowned.GetValueOrDefault(t));
		List<CWikiRun> LossLines(long men, long divisions, int ships)
		{
			var runs = Plain(CWikiWarPage.MenText(w, men));
			if (drowned1 + drowned2 > 0)
			{
				runs.Add(CWikiRun.Plain("\n"));
				runs.Add(CWikiSeaCampaignPage.DivisionsLine(r, divisions));
			}
			if (ships1 + ships2 > 0)
			{
				runs.Add(CWikiRun.Plain("\n" + w.CountedFigure(ships, "WIKI_N_WARSHIPS_SUNK", "warship sunk", "warships sunk", none: true)));
			}
			return runs;
		}
		page.Infobox.Add(new CWikiInfoRow { Label = CWikiLossesHeading.Text(w, men: true, materiel: ships1 + ships2 > 0), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = LossLines(lost1, drowned1, ships1), Right = LossLines(lost2, drowned2, ships2) });

		// The lead: between whom, of which war, how many battles, who opened it and how it closed.
		int opening = visBattles.Count > 0 ? visBattles[0] : c.Battles[0];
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
		int last = visBattles.Count > 0 ? visBattles.OrderBy(r.BattleEnd).Last() : c.Battles.OrderBy(r.BattleEnd).Last();
		List<CWikiRun> ended = new();
		if (!going && visBattles.Count > 1)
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
				("N", Plain(w.Counted(visBattles.Count, "WIKI_N_BATTLES", "battle", "battles"))), ("OPENER", CWikiWarPage.Named(r, opener)), ("FIRST", Battle(r, opening)),
				("CLOSED", Plain(w.Text("WIKI_CAMPAIGN_LEAD_STILL", ", and it is still being fought"))))
			: w.Runs("WIKI_CAMPAIGN_LEAD_OVER", "The $NAME$ was fought $DATES$, $BETWEEN$, part of the $WAR$. It comprised $N$; $OPENER$ opened it with the $FIRST$.",
				("NAME", Bold(c.Display)), ("DATES", Plain(w.Span(from, to))), ("BETWEEN", between), ("WAR", War(r, c.War)),
				("N", Plain(w.Counted(visBattles.Count, "WIKI_N_BATTLES", "battle", "battles"))), ("OPENER", CWikiWarPage.Named(r, opener)), ("FIRST", Battle(r, opening))));
		if (ended.Count > 0)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			page.Lead.AddRange(ended);
		}
		// An invasion: the day its country surrendered.
		if (c.Invaded.Length > 0 && c.Surrendered >= 0)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			page.Lead.AddRange(w.Runs("WIKI_CAMPAIGN_LEAD_SURRENDERED", "$COUNTRY$ surrendered on $DATE$.",
				("COUNTRY", CWikiWarPage.Named(r, c.Invaded, capital: true)), ("DATE", Plain(w.Date(c.Surrendered)))));
		}

		// Its course: where it opened, its bloodiest battle, each side's battles won - how it closed is the lead's.
		int SideWon(int battle) => r.Victor(battle) is int v and not 0 ? r.SideAt(c.War, r.CampCountries(battle, v).FirstOrDefault() ?? "", r.Eng(battle).Start) : 0;
		var course = new List<List<CWikiRun>>
		{
			w.Runs("WIKI_CAMPAIGN_OPENED", "It opened at $PLACE$ on $DATE$.", ("PLACE", Province(r, r.Eng(opening).Province)), ("DATE", Plain(w.Date(from)))),
		};
		int bloodiest = visBattles.Where(b => !restricted || access!.BattleAccess(b) == EWikiBattleAccess.Full)
			.OrderByDescending(r.LandMenLost).FirstOrDefault();
		if (bloodiest != 0 && r.LandMenLost(bloodiest) > 0 && visBattles.Count > 1)
		{
			course.Add(w.Runs("WIKI_CAMPAIGN_BLOODIEST", "Its bloodiest battle was the $B$, which cost $N$.", ("B", Battle(r, bloodiest)),
				("N", Plain(CWikiWarPage.MenText(w, r.LandMenLost(bloodiest))))));
		}
		int won1 = visBattles.Count(b => SideWon(b) == 1), won2 = visBattles.Count(b => SideWon(b) == 2);
		if (won1 + won2 > 0)
		{
			course.Add(w.Runs("WIKI_CAMPAIGN_WON", "$A$ won $N$ and $B$ $M$.", ("A", named.Name(1, capital: true)),
				("N", Plain(w.Text("WIKI_N_OF_ITS_BATTLES", "$N$ of its battles", ("N", w.CountNone(won1))))), ("B", named.Name(2)),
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
		if (CWikiBattlesPage.MajorBattles(r, visBattles, list, visBattles.Count + visSeaBattles.Count, access) is { } major)
		{
			page.Sections.Add(major);
		}
		// Its battles at sea, every one, with the warships sunk in each.
		if (visSeaBattles.Count > 0)
		{
			var naval = new CWikiSection(w.Text("WIKI_SECTION_NAVAL_BATTLES", "Naval battles"));
			naval.Text(Plain(w.Text("WIKI_CAMPAIGN_NAVAL_LEAD", "The battles at sea fought beside its land while it was fought: naval battles, and air attacks on shipping.")));
			naval.Blocks.Add(new CWikiBlock
			{
				Table = CWikiSeaCampaignPage.BattleTable(r, visSeaBattles, c.War, 10),
				Hint = w.Text("WIKI_NOTE_CAMPAIGN_NAVAL", "A battle at sea is the campaign's where, as it began, its sea zone touched a province of the campaign's battles fought in the two months before, the campaign had ten battles on land, and it was amphibious - fought on an island, or with a landing on its land near its battles.")
					+ (CWikiSeaCampaignPage.TwoWarsHint(r, visSeaBattles) is { } twoWars ? " " + twoWars : ""),
			});
			page.Sections.Add(naval);
		}
		// Its pockets are those of its area: one with a province in its battles' provinces or beside them, as it formed or
		// at any stage the record wrote - its own province alone where it wrote none. Without a map, its battles' provinces alone.
		HashSet<int> area = CWikiPocketPage.Area(r, c);
		CWikiPocketPage.AddPockets(r, page, c.War, from, to + CWikiPocketPage.AfterHours, new HashSet<string>(side1.Concat(side2)), campaignEnd: to,
			where: (pocket, province) => CWikiPocketPage.InArea(r, area, pocket, province),
			hint: w.Text("WIKI_NOTE_CAMPAIGN_POCKETS", "The pockets of the campaign's countries formed while it was fought or in the month after it, with a province in the provinces of its battles or beside them."),
			access: access);
		if (lost1 + lost2 + drowned1 + drowned2 > 0)
		{
			var losses = new CWikiSection(w.Text("WIKI_SECTION_CASUALTIES", "Casualties"));
			losses.Blocks.Add(new CWikiBlock
			{
				Table = CWikiWarPage.SideTable(r, new[] { (side1, lead1), (side2, lead2) },
					new[] { w.Text("WIKI_COL_MEN_LOST", "Men lost"), w.Text("WIKI_COL_DIVISIONS_LOST_AT_SEA", "Divisions lost at sea") },
					(t, _) => new[] { fought[t], drowned.GetValueOrDefault(t) }, new[] { named.Label(1), named.Label(2) },
					shown: (column, exact) => column == 0 ? CWikiRecord.Men(exact) : exact),
				Hint = drowned1 + drowned2 > 0
					? w.Text("WIKI_NOTE_MEN_AT_SEA", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule. Divisions lost at sea: those gone down with the ships carrying them in its battles; the game keeps no men aboard a ship, so their men are not counted.")
					: w.Text("WIKI_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule."),
			});
			page.Sections.Add(losses);
		}

		// Statistics: the men in the field.
		if (fielded.Count > 1 && fielded.Values.Any(v => v.Sum() > 0))
		{
			var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN", "Men") };
			chart.Lines.Add((named.Label(1), 0));
			chart.Lines.Add((named.Label(2), 1));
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

	/// <summary>
	/// Where a campaign was fought, for its infobox's Location: the regions of its battles' provinces that hold a fifth of
	/// its battles or more, most first and three at most - else the one of most - as a province's infobox names its region
	/// (<see cref="CWikiProvinceRegions"/>), then the country whose land it was as the war began: "Northern France,
	/// France". A region named as that country is left out; with neither, its continent.
	/// </summary>
	public static List<CWikiRun> Location(CWikiRecord r, CWikiCampaign c)
	{
		CWikiWords w = r.Words;
		var counts = new Dictionary<string, (int Count, int First)>();
		var known = new Dictionary<int, string>();
		for (int i = 0; i < c.Battles.Count; i++)
		{
			int province = r.Eng(c.Battles[i]).Province;
			if (!known.TryGetValue(province, out string? region))
			{
				(string stateName, string regionName, _) = CWikiProvinceRegions.Of(r, province);
				known[province] = region = regionName.Length > 0 ? regionName : stateName;
			}
			if (region.Length > 0)
			{
				counts[region] = counts.TryGetValue(region, out var was) ? (was.Count + 1, was.First) : (1, i);
			}
		}
		var countries = c.Land.Split('+').Where(t => t.Length > 0).ToList();
		var ranked = counts.OrderByDescending(p => p.Value.Count).ThenBy(p => p.Value.First).ToList();
		var regions = ranked.Where(p => p.Value.Count * 5 >= c.Battles.Count).Take(3).Select(p => p.Key).ToList();
		if (regions.Count == 0 && ranked.Count > 0)
		{
			regions.Add(ranked[0].Key);
		}
		regions.RemoveAll(g => countries.Any(t => string.Equals(g, r.Country(t), System.StringComparison.OrdinalIgnoreCase)));
		var runs = new List<CWikiRun>();
		if (regions.Count > 0)
		{
			runs.AddRange(List(w, regions.Select(Plain)));
		}
		if (countries.Count > 0)
		{
			if (runs.Count > 0)
			{
				runs.Add(CWikiRun.Plain(", "));
			}
			runs.AddRange(List(w, countries.Select(t => Country(r, t))));
		}
		return runs.Count > 0 ? runs : Plain(CWikiProvinceRegions.ContinentName(r, c.Continent));
	}
}
