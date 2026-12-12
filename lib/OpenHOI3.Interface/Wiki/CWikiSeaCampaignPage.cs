using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A campaign at sea's page (<c>docs/mechanics/wiki.md</c>, section 4, <i>Campaign at sea</i>): its map - the sea zones
/// fought in and its battles (<see cref="CWikiSeaCampaignMap"/>); its dates, the sea it was fought in, its result by the
/// warships sunk (<see cref="CWikiCampaignResult"/>), its battles and the convoy attacks (raids, in the record) counted in
/// it, its sides, foremost commanders and losses in figures - warships sunk, convoy ships, air strength lost, and no strength
/// row; told - between whom, where, of which war, how many battles and convoy attacks, how it ended; its course; its battles; each country's losses.
/// Under a rule that restricts the reader (<c>wiki.md</c>, section 10), while its war goes on, only the battles it may know
/// of and the commanders it may see, and a side's losses only where every country's on it are known in full.
/// </summary>
public static class CWikiSeaCampaignPage
{
	public static CWikiPage Build(CWikiRecord r, CWikiCampaign c, CWikiAccess access)
	{
		CWikiWords w = r.Words;
		int id = c.Id;
		bool restricted = !access.FullAccess && !access.IsWarEnded(c.War);
		List<int> shown = restricted ? c.Battles.Where(access.IsBattleVisible).ToList() : c.Battles;
		long ends = c.Engagements.Max(e => e.End);
		// A country's losses known in full: its records held, or the campaign over by the day they are known to - never a part.
		bool Known(string tag) => !restricted || access.HasFullCountryAccess(tag) || (c.Battles.All(r.BattleOver) && ends <= access.KnownUpToHour(tag));
		// Each country's side as the campaign opened, as a campaign on land's page has them.
		Dictionary<string, int> sides = r.SideSpans(c.War).Keys.ToDictionary(t => t, t => r.SideAt(c.War, t, c.Engagements[0].Start));
		string lead1 = c.First, lead2 = c.Second;
		if (sides.GetValueOrDefault(lead1) == 2 || sides.GetValueOrDefault(lead2) == 1)
		{
			(lead1, lead2) = (lead2, lead1);
		}
		long from = c.Engagements[0].Start, to = c.Engagements.Max(e => e.End);
		bool going = !c.Battles.All(r.BattleOver);

		// Each country's losses: warships sunk in its battles, convoy ships lost to the raids counted in it, air strength
		// lost in its battles - strength in thousandths, summed exact - and divisions lost at sea with the fleets carrying them.
		var lost = Losses(r, c);
		// Its belligerents are the countries of its battles' camps; a country that only lost convoy ships to its raids is
		// among the losses, not among those who fought it.
		var fought = shown.SelectMany(b => r.CampCountries(b, 1).Concat(r.CampCountries(b, 2))).Concat(new[] { lead1, lead2 }).Where(t => t.Length > 0).ToHashSet();
		foreach (string tag in fought)
		{
			lost.TryAdd(tag, new long[Columns]);
		}
		List<string> Side(int side, string lead, bool all) => lost.Keys.Where(t => sides.GetValueOrDefault(t) == side && (all || fought.Contains(t)))
			.OrderBy(t => t != lead).ThenByDescending(t => lost[t][0]).ThenBy(t => t, System.StringComparer.Ordinal).ToList();
		List<string> side1 = Side(1, lead1, false), side2 = Side(2, lead2, false);
		List<string> lost1 = Side(1, lead1, true), lost2 = Side(2, lead2, true);
		// Its result, and its sides named as the result names its winner.
		CWikiCampaignResult.COutcome outcome = CWikiCampaignResult.Judge(r, c);
		var named = new CWikiCampaignSides(r, side1, lead1, side2, lead2, outcome.Hour);
		HashSet<int> shownEngagements = shown.SelectMany(r.EngagementsOf).ToHashSet();
		List<int> ranked = CWikiBattleCommanders.Ranked(r, c.Engagements.Select(e => e.Number).Where(shownEngagements.Contains), 0);
		List<int> Leaders(List<string> side) => ranked.Where(l => side.Contains(CWikiAsOf.LeaderCountry(r, l)) && (!restricted || access.IsLeaderVisible(l))).Take(3).ToList();

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Campaign, id.ToString()), c.Display)
		{
			Kind = w.Text("WIKI_KIND_CAMPAIGN", "Campaign"),
			From = Join(Plain(w.Text("WIKI_PART_OF", "Part of the ")), War(r, c.War)),
			InfoboxTitle = c.Display,
			MapProvince = c.Engagements[0].Province,
			InfoboxMap = CWikiSeaCampaignMap.Scene(r, c, named),
		};
		var list = new CWikiAddress(EWikiKind.Battles, $"campaign-{id}");
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(r.CampaignDates(c)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LOCATION", "Location"), Value = Location(r, c) });
		if (CWikiCampaignResult.Text(r, c, outcome, named) is { } result)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RESULT", "Result"), Value = result });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = new() { new CWikiRun(CWikiWords.Figure(shown.Count), list) } });
		if (c.Raids.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CONVOY_ATTACKS", "Convoy attacks"), Value = Plain(CWikiWords.Figure(c.Raids.Count)) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Lines(r, side1), Right = Lines(r, side2) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CWikiRun> LeaderLines(List<int> l) => l.Count == 0 ? Plain("–") : l.Select((x, i) => i == 0 ? Leader(r, x) : Join(Plain("\n"), Leader(r, x))).SelectMany(x => x).ToList();
		page.Infobox.Add(new CWikiInfoRow { Left = LeaderLines(Leaders(side1)), Right = LeaderLines(Leaders(side2)) });
		// No strength row: a long campaign at sea has none to give, as an encyclopedia's leaves it empty.
		long[] Total(List<string> side) => Enumerable.Range(0, Columns).Select(i => side.Sum(t => lost[t][i])).ToArray();
		// A side's losses told only where every country's on it are known in full, never a part of them.
		bool known1 = lost1.All(Known), known2 = lost2.All(Known);
		long[] total1 = known1 ? Total(lost1) : new long[Columns], total2 = known2 ? Total(lost2) : new long[Columns];
		bool convoys = total1[1] + total2[1] > 0, air = total1[2] + total2[2] > 0, drowned = total1[3] + total2[3] > 0;
		List<CWikiRun> LossLines(long[] t, bool known)
		{
			if (!known)
			{
				return new() { new CWikiRun(w.Text("WIKI_LOSSES_NOT_KNOWN", "Not known"), Muted: true) };
			}
			// In figures, as an encyclopedia's infobox gives its losses: "8 warships sunk", "no warships sunk".
			var lines = new List<string> { w.CountedFigure(t[0], "WIKI_N_WARSHIPS_SUNK", "warship sunk", "warships sunk", none: true) };
			if (convoys)
			{
				lines.Add(w.CountedFigure(t[1], "WIKI_N_CONVOY_SHIPS_LOST", "convoy ship lost", "convoy ships lost", none: true));
			}
			if (air)
			{
				lines.Add(w.Text("WIKI_N_AIR_STRENGTH_LOST", "$N$ air strength lost", ("N", CWikiWords.Figure(t[2] / 1000))));
			}
			List<CWikiRun> runs = Plain(string.Join("\n", lines));
			if (drowned)
			{
				runs.Add(CWikiRun.Plain("\n"));
				runs.Add(DivisionsLine(r, t[3]));
			}
			return runs;
		}
		// Headed by what it tells: its warships sunk always, men only as divisions lost at sea - "Losses" without them.
		page.Infobox.Add(new CWikiInfoRow { Label = CWikiLossesHeading.Text(w, men: drowned, materiel: true), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = LossLines(total1, known1), Right = LossLines(total2, known2) });

		// The lead: between whom, where, of which war, its battles and raids, and how it ended.
		List<CWikiRun> Names(List<string> side)
		{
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
		(string, IReadOnlyList<CWikiRun>)[] values =
		{
			("NAME", Bold(c.Display)), ("WHERE", Where(r, c)), ("BETWEEN", between), ("WAR", War(r, c.War)),
			("DATES", Plain(w.Span(from, to))), ("DATE", Plain(w.Date(from))),
			("N", Plain(w.Counted(shown.Count, "WIKI_N_BATTLES_AT_SEA", "battle at sea", "battles at sea"))),
			// The verb with the count, "one convoy attack is", "two convoy attacks are", as a warship "was sunk".
			("RAIDS", Plain(w.Counted(c.Raids.Count, "WIKI_N_CONVOY_ATTACKS_ARE", "convoy attack is", "convoy attacks are", none: true))),
		};
		page.Lead.AddRange(going
			? w.Runs("WIKI_SEA_CAMPAIGN_LEAD_GOING", "The $NAME$ has been fought at sea since $DATE$, $WHERE$, $BETWEEN$, part of the $WAR$. So far it has seen $N$, and $RAIDS$ counted in it.", values)
			: w.Runs("WIKI_SEA_CAMPAIGN_LEAD_OVER", "The $NAME$ was fought at sea $DATES$, $WHERE$, $BETWEEN$, part of the $WAR$. It comprised $N$, and $RAIDS$ counted in it.", values));
		if (!going)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			page.Lead.AddRange(Ended(r, outcome, named));
		}

		// Its course: where it opened, its costliest battle, each side's battles won - of the battles the reader may know of.
		if (shown.Count > 0)
		{
			int opening = shown[0];
			long opened = opening == c.Battles[0] ? from : r.Eng(opening).Start;
			int SideWon(int battle) => r.Victor(battle) is int v and not 0 ? r.SideAt(c.War, r.CampCountries(battle, v).FirstOrDefault() ?? "", r.Eng(battle).Start) : 0;
			var course = new List<List<CWikiRun>>
			{
				w.Runs("WIKI_CAMPAIGN_OPENED_AT_SEA", "It opened in $PLACE$ on $DATE$ with the $FIRST$.", ("PLACE", Join(Plain(SeaArticle(r, r.Eng(opening).Province)), Province(r, r.Eng(opening).Province))),
					("DATE", Plain(w.Date(opened))), ("FIRST", Battle(r, opening))),
			};
			// Its battles' warships sunk in their engagements of its war, as its result counts them; a battle fought in two wars at
			// once told as this war's part of it.
			var sunkIn = shown.ToDictionary(b => b, b => ShipsSunk(r, b, c.War));
			int costliest = shown.OrderByDescending(b => sunkIn[b]).ThenBy(b => b).First();
			if (sunkIn[costliest] > 0 && shown.Count > 1)
			{
				string sunkThere = w.Counted(sunkIn[costliest], "WIKI_N_WARSHIPS_WERE_SUNK", "warship was sunk", "warships were sunk");
				course.Add(OfTwoWars(r, costliest)
					? w.Runs("WIKI_CAMPAIGN_COSTLIEST_AT_SEA_OF_WAR", "Its costliest battle was the $B$, in which $N$ in the war's own fighting.", ("B", Battle(r, costliest)), ("N", Plain(sunkThere)))
					: w.Runs("WIKI_CAMPAIGN_COSTLIEST_AT_SEA", "Its costliest battle was the $B$, in which $N$.", ("B", Battle(r, costliest)), ("N", Plain(sunkThere))));
			}
			int won1 = shown.Count(b => SideWon(b) == 1), won2 = shown.Count(b => SideWon(b) == 2);
			if (won1 + won2 > 0)
			{
				course.Add(w.Runs("WIKI_CAMPAIGN_WON", "$A$ won $N$ and $B$ $M$.", ("A", named.Name(1, capital: true)),
					("N", Plain(w.Text("WIKI_N_OF_ITS_BATTLES", "$N$ of its battles", ("N", w.CountNone(won1))))), ("B", named.Name(2)),
					("M", Plain(w.CountNone(won2)))));
			}
			var told = new CWikiSection(w.Text("WIKI_SECTION_COURSE_CAMPAIGN", "Course"));
			told.Text(course.Select((x, i) => i == 0 ? x : Join(Plain(" "), x)).SelectMany(x => x).ToList());
			page.Sections.Add(told);
		}

		// Its battles, every one the reader may know of, in the order they began.
		var battles = new CWikiSection(w.Text("WIKI_SECTION_BATTLES_AT_SEA", "Battles"));
		battles.Blocks.Add(new CWikiBlock { Table = BattleTable(r, shown, c.War, 25), Hint = TwoWarsHint(r, shown) });
		page.Sections.Add(battles);

		// Each country's losses.
		if (total1.Concat(total2).Any(x => x > 0))
		{
			var losses = new CWikiSection(w.Text("WIKI_SECTION_CASUALTIES", "Casualties"));
			losses.Blocks.Add(new CWikiBlock
			{
				Table = CWikiWarPage.SideTable(r, new[] { (known1 ? lost1 : new List<string>(), lead1), (known2 ? lost2 : new List<string>(), lead2) },
					new[] { w.Text("WIKI_COL_WARSHIPS_SUNK", "Warships sunk"), w.Text("WIKI_COL_CONVOY_SHIPS_LOST", "Convoy ships lost"), w.Text("WIKI_COL_AIR_STRENGTH_LOST", "Air strength lost"),
						w.Text("WIKI_COL_DIVISIONS_LOST_AT_SEA", "Divisions lost at sea") },
					(t, _) => lost[t], new[] { named.Label(1), named.Label(2) }, shown: (column, exact) => column == 2 ? exact / 1000 : exact),
				Hint = drowned
					? w.Text("WIKI_NOTE_SEA_CAMPAIGN_LOSSES_DIVISIONS", "Warships sunk and air strength lost in its battles; convoy ships - escorts and transports - lost to the convoy attacks counted in it, each attack in the campaign of the nearest of its battles fought in the two months before it; divisions gone down with the ships carrying them in its battles. The game keeps no men aboard a ship, so their men are not counted.")
					: w.Text("WIKI_NOTE_SEA_CAMPAIGN_LOSSES", "Warships sunk and air strength lost in its battles; convoy ships - escorts and transports - lost to the convoy attacks counted in it, each attack in the campaign of the nearest of its battles fought in the two months before it."),
			});
			page.Sections.Add(losses);
		}
		CWikiNavbox.AddCampaign(r, page, c);
		CWikiNavbox.AddWar(r, page, c.War);
		return page;
	}

	/// <summary>The divisions a side lost at sea, as an infobox's line: "2 divisions lost at sea", a link to their list where any were.</summary>
	public static CWikiRun DivisionsLine(CWikiRecord r, long divisions)
	{
		string text = r.Words.CountedFigure(divisions, "WIKI_N_DIVISIONS_LOST_AT_SEA", "division lost at sea", "divisions lost at sea", none: true);
		return divisions > 0 ? new CWikiRun(text, new CWikiAddress(EWikiKind.List, "divisions-lost-at-sea")) : CWikiRun.Plain(text);
	}

	/// <summary>Its losses' columns, each country's: warships sunk, convoy ships lost, air strength lost in thousandths, divisions lost at sea.</summary>
	private const int Columns = 4;

	/// <summary>
	/// The lead's last sentence: how a campaign at sea ended, by the warships sunk - "It ended in a German victory, the Axis'
	/// side having sunk 12 warships for 4 of its own." - or inconclusively; its sides named as the page names them.
	/// </summary>
	private static List<CWikiRun> Ended(CWikiRecord r, CWikiCampaignResult.COutcome o, CWikiCampaignSides sides)
	{
		CWikiWords w = r.Words;
		if (o.Kind == EWikiCampaignResult.Sunk)
		{
			(CWikiCamp one, CWikiCamp other) = CWikiCampName.Pair(r, sides.Side1, sides.Side2, o.Hour);
			// In mid-sentence, as a battle's lead words its victory: "a German victory", "an Axis victory".
			CWikiCamp winner = o.Winner == 1 ? one : other;
			string victory = w.Text("WIKI_VICTORY_MID", "$ADJ$ victory", ("ADJ", winner.Victor));
			bool first = o.Winner == 1;
			return w.Runs("WIKI_SEA_CAMPAIGN_ENDED_WON", "It ended in $A$ $VICTORY$, $SIDE$ having sunk $X$ for $Y$ of its own.",
				("A", Plain(w.A(victory))), ("VICTORY", Plain(victory)), ("SIDE", sides.Name(first ? 1 : 2)),
				("X", Plain(w.Counted(first ? o.Gained1 : o.Gained2, "WIKI_N_WARSHIPS", "warship", "warships"))), ("Y", Plain(w.CountNone(first ? o.Gained2 : o.Gained1))));
		}
		if (o.Fought == 0)
		{
			// A warship of a country on neither side may have gone down in it all the same.
			return o.Neither > 0
				? w.Runs("WIKI_SEA_CAMPAIGN_ENDED_NONE_OF_SIDES", "It ended inconclusively, with no warship of either side sunk.")
				: w.Runs("WIKI_SEA_CAMPAIGN_ENDED_NONE", "It ended inconclusively, with no warship sunk.");
		}
		return w.Runs("WIKI_SEA_CAMPAIGN_ENDED_DRAWN", "It ended inconclusively, $A$ having lost $X$ and $B$ $Y$.",
			("A", sides.Name(1)), ("X", Plain(w.Counted(o.Gained2, "WIKI_N_WARSHIPS", "warship", "warships", none: true))),
			("B", sides.Name(2)), ("Y", Plain(w.CountNone(o.Gained1))));
	}

	/// <summary>
	/// Each country's losses in a campaign at sea, by its tag: warships sunk in its battles, convoy ships lost to its raids,
	/// air strength lost in its battles in thousandths, and divisions lost at sea in its battles
	/// (<see cref="CWikiCampaignResult.LostAtSea"/>).
	/// </summary>
	private static Dictionary<string, long[]> Losses(CWikiRecord r, CWikiCampaign c)
	{
		var lost = new Dictionary<string, long[]>();
		long[] Of(string tag) => lost.TryGetValue(tag, out var l) ? l : lost[tag] = new long[Columns];
		foreach (CWikiLoss division in CWikiCampaignResult.LostAtSea(r, c.War, c.Battles, CWikiAccess.Open(r.State, r)))
		{
			Of(division.Owner)[3]++;
		}
		CPlaythroughTable sunk = r.T("ship_sunk"), units = r.T("battle_unit"), raids = r.T("convoy_raid");
		foreach (CWikiRecord.CEngagement e in c.Engagements)
		{
			foreach (int row in sunk.Where(CWikiRecord.C(sunk, "battle"), e.Number))
			{
				Of(r.Text(sunk[row, CWikiRecord.C(sunk, "owner")]))[0]++;
			}
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), e.Number))
			{
				if (r.UnitKind(units[row, CWikiRecord.C(units, "unit")]) == EUnitKind.Air)
				{
					Of(r.Text(units[row, CWikiRecord.C(units, "owner")]))[2] += units[row, CWikiRecord.C(units, "strength_lost")];
				}
			}
			foreach (var open in r.OpenLosses(e.Number))
			{
				if (r.UnitKind(open.Unit) == EUnitKind.Air)
				{
					Of(open.Owner)[2] += open.Lost;
				}
			}
		}
		foreach (int row in c.Raids)
		{
			Of(r.Text(raids[row, CWikiRecord.C(raids, "convoy")]))[1] += raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
				+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
		}
		return lost;
	}

	/// <summary>
	/// The warships sunk in a battle, of either camp, in its engagements of a war (<see cref="CWikiCampaignResult.Own"/>): a
	/// campaign's count of it, which its result and its casualties add up.
	/// </summary>
	public static int ShipsSunk(CWikiRecord r, int battle, int war)
	{
		CPlaythroughTable sunk = r.T("ship_sunk");
		return CWikiCampaignResult.Own(r, war, new[] { battle }).Sum(n => sunk.Where(CWikiRecord.C(sunk, "battle"), n).Count);
	}

	/// <summary>Whether a battle holds engagements of more than one war.</summary>
	public static bool OfTwoWars(CWikiRecord r, int battle)
	{
		IReadOnlyList<int> list = r.EngagementsOf(battle);
		int war = r.Eng(list[0]).War;
		return list.Any(n => r.Eng(n).War != war);
	}

	/// <summary>
	/// The note under a campaign's table of battles at sea where one of them was fought in two wars at once, its warships
	/// sunk counted of the campaign's war alone; null where none was.
	/// </summary>
	public static string? TwoWarsHint(CWikiRecord r, IEnumerable<int> battles) => battles.Any(b => OfTwoWars(r, b))
		? r.Words.Text("WIKI_NOTE_CAMPAIGN_BATTLES_TWO_WARS", "A battle fought in two wars at once counts the warships sunk in this war's fighting of it alone, as the campaign does.")
		: null;

	/// <summary>
	/// Battles at sea of a war in a table: each its name, dates, victor and the warships sunk in its engagements of the war,
	/// in the order given; <paramref name="cap"/> rows drawn before "Show all".
	/// </summary>
	public static CWikiTable BattleTable(CWikiRecord r, IEnumerable<int> battles, int war, int cap)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable { Cap = cap };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false),
			(w.Text("WIKI_COL_VICTOR", "Victor"), false), (w.Text("WIKI_COL_WARSHIPS_SUNK", "Warships sunk"), true) });
		foreach (int battle in battles)
		{
			table.Rows.Add((new List<List<CWikiRun>> { Battle(r, battle), Plain(r.BattleDates(battle)), CWikiBattlesPage.VictorCell(r, battle),
				Plain(CWikiWords.Figure(ShipsSunk(r, battle, war))) }, false));
		}
		return table;
	}

	/// <summary>
	/// Where a campaign at sea was fought, for its infobox: the sea it is named after; else the zones of its battles that
	/// hold a fifth of them or more, most first and three at most - else the one of most - each a link.
	/// </summary>
	public static List<CWikiRun> Location(CWikiRecord r, CWikiCampaign c) => c.Sea.Length > 0
		? Plain(c.Sea)
		: List(r.Words, Zones(r, c).Select(zone => Province(r, zone)));

	/// <summary>Where it was fought, in running text: "in the Mediterranean Sea", "in the Devils Hole and the Dogger Bank".</summary>
	private static List<CWikiRun> Where(CWikiRecord r, CWikiCampaign c) => c.Sea.Length > 0
		? Plain(r.Words.Text("WIKI_IN_THE_SEA", "in the $SEA$", ("SEA", c.Sea)))
		: Join(Plain(r.Words.Text("WIKI_IN", "in ")), List(r.Words, Zones(r, c).Select(zone => Join(Plain(SeaArticle(r, zone)), Province(r, zone)))));

	/// <summary>"the " before a sea zone's name in running text, none before "The Narrows" or "Cape Finisterre".</summary>
	private static string SeaArticle(CWikiRecord r, int zone)
	{
		string name = r.Province(zone);
		return name.StartsWith("The ", System.StringComparison.Ordinal) || name.StartsWith("Cape ", System.StringComparison.Ordinal) ? "" : r.Words.Text("WIKI_THE_SPACE", "the ");
	}

	/// <summary>The zones of a campaign's battles that hold a fifth of them or more, most first and three at most, else the one of most.</summary>
	private static List<int> Zones(CWikiRecord r, CWikiCampaign c)
	{
		var counts = new Dictionary<int, (int Count, int First)>();
		for (int i = 0; i < c.Battles.Count; i++)
		{
			int zone = r.Eng(c.Battles[i]).Province;
			counts[zone] = counts.TryGetValue(zone, out var was) ? (was.Count + 1, was.First) : (1, i);
		}
		var ranked = counts.OrderByDescending(p => p.Value.Count).ThenBy(p => p.Value.First).Select(p => (p.Key, p.Value.Count)).ToList();
		var zones = ranked.Where(p => p.Count * 5 >= c.Battles.Count).Take(3).Select(p => p.Key).ToList();
		return zones.Count > 0 ? zones : ranked.Take(1).Select(p => p.Key).ToList();
	}
}
