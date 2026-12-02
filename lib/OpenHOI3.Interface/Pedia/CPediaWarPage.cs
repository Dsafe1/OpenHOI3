using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A war's page (<c>docs/mechanics/pedia.md</c>, section 4): its sides, campaigns, encirclements, casualties and
/// commanders told, and in its statistics each country's losses, its bloodiest battles, the men each side fielded in
/// each campaign, its pockets in figures and its battles by kind. Men are land battles' (a strength point a hundred);
/// ships are those sunk in its battles and those lost from convoys raided in it.
/// </summary>
public static class CPediaWarPage
{

	public static CPediaPage? Build(CPediaRecord r, int war)
	{
		if (war < 1 || war > r.State.Wars.Count)
		{
			return null;
		}
		CPediaWords w = r.Words;
		CPlaythroughTable started = r.T("war_started"), sides = r.T("war_side"), endedWar = r.T("war_ended"), ended = r.T("battle_ended");
		CPlaythroughTable units = r.T("battle_unit"), sunk = r.T("ship_sunk"), raids = r.T("convoy_raid");
		CWar game = r.State.Wars[war - 1];

		// The sides: who joined which, and left; a war under way as the record began has its sides from the game.
		var members = new Dictionary<string, (int Side, long Joined, long Left)>();
		foreach (int row in sides.Where(CPediaRecord.C(sides, "war"), war))
		{
			string tag = r.Text(sides[row, CPediaRecord.C(sides, "country")]);
			int side = sides[row, CPediaRecord.C(sides, "attacking")] == 1 ? 1 : 2;
			bool joined = sides[row, CPediaRecord.C(sides, "joined")] == 1;
			(int Side, long Joined, long Left) was = members.GetValueOrDefault(tag, (side, -1L, -1L));
			members[tag] = joined ? (side, was.Joined < 0 ? sides.Hours[row] : was.Joined, -1) : (was.Side, was.Joined, sides.Hours[row]);
		}
		foreach (var tag in game.Attackers)
		{
			members.TryAdd(tag.Value, (1, -1, -1));
		}
		foreach (var tag in game.Defenders)
		{
			members.TryAdd(tag.Value, (2, -1, -1));
		}
		List<string> Side(int side) => members.Where(m => m.Value.Side == side).OrderBy(m => m.Value.Joined).Select(m => m.Key).ToList();
		List<string> side1 = Side(1), side2 = Side(2);
		string lead1 = game.Attackers.Count > 0 ? game.Attackers[0].Value : side1.FirstOrDefault() ?? "";
		string lead2 = game.Defenders.Count > 0 ? game.Defenders[0].Value : side2.FirstOrDefault() ?? "";
		int startRow = started.Where(CPediaRecord.C(started, "war"), war).FirstOrDefault(-1);
		int endRow = endedWar.Where(CPediaRecord.C(endedWar, "war"), war).FirstOrDefault(-1);

		// The war's engagements; each country's losses; each battle's men lost by camp; who led most.
		List<int> engagements = ended.Where(CPediaRecord.C(ended, "war"), war).Select(row => ended[row, CPediaRecord.C(ended, "battle")]).ToList();
		var inWar = new HashSet<int>(engagements);
		var losses = r.WarLosses(war);
		CPediaLosses Of(string tag) => losses.TryGetValue(tag, out var l) ? l : new CPediaLosses();
		var battleMen = new Dictionary<int, long[]>();
		var led = new Dictionary<int, HashSet<int>>();
		var ledSide = new Dictionary<int, int>();
		foreach (int number in engagements)
		{
			var e = r.Eng(number);
			int battle = r.BattleOf(number);
			foreach ((int leader, int gameSide) in new[] { (e.AttackerLeader, 1), (e.DefenderLeader, 2) })
			{
				if (leader == 0 || !r.LeaderFits(leader, e.Kind))
				{
					continue;
				}
				(led.TryGetValue(leader, out var set) ? set : led[leader] = new HashSet<int>()).Add(battle);
				// The war's side he fought on, by his camp's first country - not his country now, which may have changed.
				string campCountry = r.CampCountries(battle, r.Camp(number, gameSide)).FirstOrDefault() ?? "";
				if (members.TryGetValue(campCountry, out var m))
				{
					ledSide.TryAdd(leader, m.Side);
				}
			}
			if (e.Kind != ECombatKind.Land)
			{
				continue;
			}
			foreach (int row in units.Where(CPediaRecord.C(units, "battle"), number))
			{
				long[] men = battleMen.TryGetValue(battle, out var m) ? m : battleMen[battle] = new long[3];
				men[r.Camp(number, units[row, CPediaRecord.C(units, "side")])] += CPediaRecord.Men(units[row, CPediaRecord.C(units, "strength_lost")]);
			}
		}
		CPediaLosses total1 = CPediaLosses.Sum(side1.Select(Of)), total2 = CPediaLosses.Sum(side2.Select(Of));
		var battles = engagements.Select(r.BattleOf).Distinct().ToList();

		// Commanders of a side, the first of each service, so the army's are not lost under the air force's.
		List<int> Commanders(List<string> side, OpenHOI3.Sim.Leaders.ELeaderType? type = null) => led
			.Where(pair => r.State.Leaders.TryGetValue(pair.Key, out var l) && ledSide.GetValueOrDefault(pair.Key) == (side == side1 ? 1 : 2) && (type is null || l.Type == type))
			.OrderByDescending(pair => pair.Value.Count).ThenBy(pair => pair.Key).Select(pair => pair.Key).ToList();

		var page = new CPediaPage(new CPediaAddress(EPediaKind.War, war.ToString()), r.WarName(war))
		{
			Kind = w.Text("OHP_KIND_WAR", "War"),
			From = Plain(w.Text("OHP_FROM", "From OpenHOI3Pedia, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			InfoboxTitle = r.WarName(war),
		};
		long begun = startRow >= 0 ? started.Hours[startRow] : 0;
		string dates = (startRow >= 0 ? w.Date(begun) : w.Text("OHP_BEFORE_DATE", "before $DATE$", ("DATE", w.Date(r.Began)))) + " – "
			+ (endRow >= 0 ? w.Date(endedWar.Hours[endRow]) : w.Text("OHP_ONGOING", "ongoing"));
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_DATE", "Date"), Value = Plain(dates) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CPediaInfoRow { Left = Lines(r, side1), Right = Lines(r, side2) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CPediaRun> LeaderLines(List<int> leaders) => leaders.Take(3).Select((l, i) => i == 0 ? Leader(r, l) : Join(Plain("\n"), Leader(r, l))).SelectMany(x => x).ToList();
		// Its leading countries' heads of state first, as an encyclopedia lists a war's leaders, then its foremost commanders.
		List<CPediaRun> Heads(string lead)
		{
			var country = r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(lead));
			return country is not null && country.Government.TryGetValue(Screens.CLobbyText.HeadOfStatePost, out var head)
				? Join(Minister(r, lead, head.Id), Plain("\n")) : new();
		}
		List<int> Foremost(List<string> side) => new[] { OpenHOI3.Sim.Leaders.ELeaderType.Land, OpenHOI3.Sim.Leaders.ELeaderType.Sea, OpenHOI3.Sim.Leaders.ELeaderType.Air }
			.SelectMany(t => Commanders(side, t).Take(1)).ToList();
		page.Infobox.Add(new CPediaInfoRow { Left = Join(Heads(lead1), LeaderLines(Foremost(side1))), Right = Join(Heads(lead2), LeaderLines(Foremost(side2))) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_CASUALTIES", "Casualties and losses"), Band = true });
		List<CPediaRun> Lost(CPediaLosses t) => Plain(w.Text("OHP_MEN_AND_SHIPS", "$MEN$ men\n$SHIPS$\n$CONVOY$", ("MEN", CPediaWords.Figure(t.Men)),
			("SHIPS", w.Counted(t.Ships, "OHP_N_WARSHIPS", "warship", "warships", none: true)), ("CONVOY", w.Counted(t.Convoy, "OHP_N_CONVOY_SHIPS", "convoy ship", "convoy ships", none: true))));
		page.Infobox.Add(new CPediaInfoRow { Left = Lost(total1), Right = Lost(total2) });

		// The lead.
		// A war the record began in the middle of has no day it began: it is told as already being fought.
		page.Lead.AddRange(startRow >= 0
			? w.Runs("OHP_WAR_LEAD", "The $WAR$ began on $DATE$, when $A$ went to war with $B$. ",
				("WAR", Bold(r.WarName(war))), ("DATE", Plain(w.Date(begun))), ("A", Country(r, lead1)), ("B", Country(r, lead2)))
			: w.Runs("OHP_WAR_LEAD_BEFORE", "The $WAR$, between $A$ and $B$, was already being fought when this playthrough's record began on $DATE$. ",
				("WAR", Bold(r.WarName(war))), ("DATE", Plain(w.Date(r.Began))), ("A", Country(r, lead1)), ("B", Country(r, lead2))));
		// Who joined each side, by name: the most important three, by what they lost in it.
		List<CPediaRun> Joined(List<string> side, string lead)
		{
			var others = side.Where(t => t != lead).OrderByDescending(t => Of(t).Men).ThenBy(t => t).ToList();
			var named = others.Take(3).Select(t => Prose(r, t)).ToList();
			return others.Count == 0 ? new()
				: w.Runs(others.Count > 3 ? "OHP_WAR_JOINED_AMONG" : "OHP_WAR_JOINED_ALL", others.Count > 3 ? "$N$ joined $C$, among them $LIST$" : "$LIST$ joined $C$",
					("N", Plain(CPediaWords.Capital(w.Counted(others.Count, "OHP_N_OTHER_COUNTRIES", "other country", "other countries")))), ("C", Prose(r, lead)), ("LIST", List(w, named)));
		}
		List<CPediaRun> joined1 = Joined(side1, lead1), joined2 = Joined(side2, lead2);
		if (joined1.Count > 0 && joined2.Count > 0)
		{
			page.Lead.AddRange(Join(joined1, Plain(w.Text("OHP_SEMICOLON", "; "))));
			var second = joined2.ToList();
			if (second.Count > 0 && second[0].Text.Length > 0 && second[0].Link is null)
			{
				second[0] = second[0] with { Text = char.ToLowerInvariant(second[0].Text[0]) + second[0].Text[1..] };
			}
			page.Lead.AddRange(Join(second, Plain(". ")));
		}
		else if (joined1.Count + joined2.Count > 0)
		{
			page.Lead.AddRange(Join(joined1.Count > 0 ? joined1 : joined2, Plain(". ")));
		}
		string across = w.Counted(battles.Count, "OHP_N_BATTLES", "battle", "battles", none: true);
		page.Lead.AddRange(w.Runs(endRow >= 0 ? "OHP_WAR_LEAD_ENDED" : "OHP_WAR_LEAD_GOING",
			endRow >= 0 ? "It ended on $END$, after $N$ on land, at sea and in the air." : "By $DATE$ it was still being fought, across $N$ on land, at sea and in the air.",
			("END", Plain(endRow >= 0 ? w.Date(endedWar.Hours[endRow]) : "")), ("DATE", Plain(w.Date(r.State.Date))), ("N", Plain(across))));

		AddCampaigns(r, page, war, battles.Count);
		page.Sections.Add(CPediaBattlesPage.MajorBattles(r, battles, new CPediaAddress(EPediaKind.Battles, $"war-{war}"), battles.Count));
		CPediaPocketPage.AddPockets(r, page, war);

		// Casualties and commanders, told.
		var heaviest = side1.Concat(side2).OrderByDescending(t => Of(t).Men).FirstOrDefault();
		var casualties = new CPediaSection(w.Text("OHP_SECTION_CASUALTIES", "Casualties"));
		casualties.Text(Join(
			w.Runs("OHP_WAR_CASUALTIES", "In its battles on land the war cost $A$ and its allies $N$ men, and $B$ and its allies $M$. ",
				("A", Plain(r.Country(lead1))), ("N", Plain(CPediaWords.Figure(total1.Men))), ("B", Plain(r.Country(lead2))), ("M", Plain(CPediaWords.Figure(total2.Men)))),
			heaviest is null || Of(heaviest).Men == 0 || side1.Count + side2.Count <= 2 ? new() : w.Runs("OHP_WAR_HEAVIEST", "$C$ lost the most, $N$ men. ", ("C", Country(r, heaviest)), ("N", Plain(CPediaWords.Figure(Of(heaviest).Men)))),
			total1.Ships + total2.Ships + total1.Convoy + total2.Convoy == 0 ? new() : w.Runs("OHP_WAR_AT_SEA", "At sea $N$ went down in battle and $M$ were lost from convoys.",
				("N", Plain(w.Counted(total1.Ships + total2.Ships, "OHP_N_WARSHIPS", "warship", "warships", none: true))),
				("M", Plain(w.Counted(total1.Convoy + total2.Convoy, "OHP_N_SHIPS", "ship", "ships", none: true))))));
		long warEnd = endRow >= 0 ? endedWar.Hours[endRow] : r.State.TotalHours;
		long Attrition(List<string> side) => r.LossesByCause(side, begun, warEnd, r.IsDivision).GetValueOrDefault(ELossCause.Attrition) / 10;
		long attrition1 = Attrition(side1), attrition2 = Attrition(side2);
		if (attrition1 + attrition2 > 0)
		{
			casualties.Text(w.Runs("OHP_WAR_ATTRITION", "Away from the battles, attrition - the march, the cold, want of supply - cost $A$'s side $N$ men more and $B$'s side $M$.",
				("A", Plain(r.Country(lead1))), ("N", Plain(CPediaWords.Figure(attrition1))), ("B", Plain(r.Country(lead2))), ("M", Plain(CPediaWords.Figure(attrition2)))));
		}
		page.Sections.Add(casualties);
		AddConvoys(r, page, war, members);

		var commanders = new CPediaSection(w.Text("OHP_SECTION_COMMANDERS", "Commanders"));
		List<CPediaRun> Services(List<string> side)
		{
			var parts = new List<List<CPediaRun>>();
			foreach ((var type, string key, string where) in new[] { (OpenHOI3.Sim.Leaders.ELeaderType.Land, "OHP_ON_LAND", "on land"),
				(OpenHOI3.Sim.Leaders.ELeaderType.Air, "OHP_IN_THE_AIR", "in the air"), (OpenHOI3.Sim.Leaders.ELeaderType.Sea, "OHP_AT_SEA", "at sea") })
			{
				List<int> best = Commanders(side, type).Take(2).ToList();
				if (best.Count > 0)
				{
					parts.Add(Join(List(w, best.Select(l => Leader(r, l))), Plain(" " + w.Text(key, where))));
				}
			}
			return List(w, parts);
		}
		// A side no commander led in battle is left out of the sentence, not given an empty clause.
		List<CPediaRun> services1 = Services(side1), services2 = Services(side2);
		if (services1.Count > 0 && services2.Count > 0)
		{
			commanders.Text(w.Runs("OHP_WAR_COMMANDERS", "$A$'s side was led most often by $AC$; $B$'s by $BC$.",
				("A", Plain(r.Country(lead1))), ("AC", services1), ("B", Plain(r.Country(lead2))), ("BC", services2)));
		}
		else if (services1.Count + services2.Count > 0)
		{
			commanders.Text(w.Runs("OHP_WAR_COMMANDERS_ONE", "$A$'s side was led most often by $AC$.",
				("A", Plain(r.Country(services1.Count > 0 ? lead1 : lead2))), ("AC", services1.Count > 0 ? services1 : services2)));
		}
		if (commanders.Blocks.Count > 0)
		{
			page.Sections.Add(commanders);
		}

		// Statistics: casualties by country with totals, the bloodiest battles, battles by kind, commanders by battles led.
		var byCountry = new CPediaSection(w.Text("OHP_STAT_CASUALTIES", "Casualties by country"));
		var table = new CPediaTable();
		table.Columns.AddRange(new[] { (w.Text("OHP_COL_COUNTRY", "Country"), false), (w.Text("OHP_COL_MEN", "Men"), true),
			(w.Text("OHP_COL_SHIPS_SUNK", "Ships sunk"), true), (w.Text("OHP_COL_CONVOY", "Convoy ships"), true), (w.Text("OHP_COL_AIR", "Air strength"), true) });
		List<List<CPediaRun>> Cells(List<CPediaRun> first, CPediaLosses l) => new() { first, Plain(CPediaWords.Figure(l.Men)), Plain(CPediaWords.Figure(l.Ships)),
			Plain(CPediaWords.Figure(l.Convoy)), Plain(CPediaWords.Figure(l.Air / 1000)) };
		foreach ((List<string> side, string lead, CPediaLosses total) in new[] { (side1, lead1, total1), (side2, lead2, total2) })
		{
			table.Rows.Add((new List<List<CPediaRun>> { Join(Country(r, lead), Plain(" " + w.Text("OHP_AND_ALLIES", "and allies"))), new(), new(), new(), new() }, true));
			foreach (string tag in side.OrderByDescending(t => Of(t).Men).Where(t => Of(t).Men + Of(t).Ships + Of(t).Convoy + Of(t).Air > 0))
			{
				table.Rows.Add((Cells(Country(r, tag), Of(tag)), false));
			}
			table.Rows.Add((Cells(Plain(w.Text("OHP_TOTAL", "Total")), total), true));
		}
		table.Rows.Add((Cells(Plain(w.Text("OHP_BOTH_SIDES", "Both sides")), CPediaLosses.Sum(new[] { total1, total2 })), true));
		byCountry.Blocks.Add(new CPediaBlock { Table = table, Note = w.Text("OHP_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule.") });
		page.Statistics.Add(byCountry);



		AddFielded(r, page, members, lead1, lead2, begun, endRow >= 0 ? endedWar.Hours[endRow] : r.State.TotalHours);

		var kinds = new CPediaSection(w.Text("OHP_STAT_KINDS", "Battles by kind"));
		kinds.Text(Plain(string.Join(", ", battles.GroupBy(b => r.Eng(b).Kind).OrderByDescending(g => g.Count())
			.Select(g => $"{CPediaWords.Figure(g.Count())} {KindName(w, g.Key)}")) + "; " + w.Text("OHP_ENGAGEMENTS_IN_ALL", "$N$ engagements in all", ("N", CPediaWords.Figure(engagements.Count)))));
		page.Statistics.Add(kinds);
		return page;
	}

	/// <summary>A battle's kind as a page says it.</summary>
	public static string KindName(CPediaWords w, ECombatKind kind) => kind switch
	{
		ECombatKind.Land => w.Text("OHP_KIND_LAND", "land"),
		ECombatKind.Naval => w.Text("OHP_KIND_NAVAL", "naval"),
		ECombatKind.Air => w.Text("OHP_KIND_AIR", "air"),
		ECombatKind.GroundBombing => w.Text("OHP_KIND_BOMBING", "bombing"),
		ECombatKind.LandBombing => w.Text("OHP_KIND_GROUND_ATTACK", "ground attack"),
		_ => w.Text("OHP_KIND_NAVAL_BOMBING", "bombing of ships"),
	};

	private static string Capital(string text) => text.Length > 0 ? char.ToUpperInvariant(text[0]) + text[1..] : text;

	/// <summary>
	/// The war's campaigns (<see cref="CPediaRecord.Campaigns"/>), a table of links to their pages, which hold each one's
	/// figures; and a link to the list of all its battles.
	/// </summary>
	private static void AddCampaigns(CPediaRecord r, CPediaPage page, int war, int battles)
	{
		CPediaWords w = r.Words;
		var campaigns = r.Campaigns(war, out int smaller);
		var section = new CPediaSection(w.Text("OHP_SECTION_CAMPAIGNS", "Campaigns"));
		var all = new List<CPediaRun> { new(w.Text("OHP_ALL_BATTLES", "all $N$ battles", ("N", CPediaWords.Figure(battles))), new CPediaAddress(EPediaKind.Battles, $"war-{war}")) };
		if (campaigns.Count == 0)
		{
			section.Text(Join(Plain(w.Text("OHP_NO_CAMPAIGNS", "No campaign of ten battles or more was fought; ")), all, Plain(w.Text("OHP_IN_A_LIST", " are in a list of their own."))));
			page.Sections.Add(section);
			return;
		}
		section.Text(Join(Plain(w.Text("OHP_CAMPAIGNS_LEAD", "The fighting on land fell into $N$", ("N", w.Counted(campaigns.Count, "OHP_N_CAMPAIGNS", "campaign", "campaigns")))
			+ (smaller > 0 ? w.Text("OHP_CAMPAIGNS_SMALLER", ", besides $N$ smaller ones of fewer than ten battles; ", ("N", w.Count(smaller))) : "; ")),
			all, Plain(w.Text("OHP_IN_A_LIST", " are in a list of their own."))));
		var table = new CPediaTable();
		table.Columns.AddRange(new[] { (w.Text("OHP_COL_CAMPAIGN", "Campaign"), false), (w.Text("OHP_COL_DATES", "Dates"), false),
			(w.Text("OHP_COL_OPENED_BY", "Opened by"), false), (w.Text("OHP_COL_FIRST_BATTLE", "First battle"), false), (w.Text("OHP_COL_BATTLES", "Battles"), true) });
		foreach (var c in campaigns)
		{
			table.Rows.Add((new List<List<CPediaRun>>
			{
				CPediaBattlesPage.CampaignLink(r, c), Plain(w.Span(c.Engagements[0].Start, c.Engagements.Max(e => e.End))),
				Country(r, r.CampCountries(c.Battles[0], 1).FirstOrDefault() ?? ""), Battle(r, c.Battles[0]), Plain(c.Battles.Count.ToString()),
			}, false));
		}
		section.Blocks.Add(new CPediaBlock { Table = table });
		page.Sections.Add(section);
	}

	/// <summary>The men each side of the war had in the field, all its land units wherever they stood, on the first of each month.</summary>
	private static void AddFielded(CPediaRecord r, CPediaPage page, Dictionary<string, (int Side, long Joined, long Left)> members, string lead1, string lead2, long from, long to)
	{
		CPediaWords w = r.Words;
		CPlaythroughTable months = r.T("unit_month"), created = r.T("unit_created");
		var landUnit = new HashSet<int>();
		for (int row = 0; row < created.Count; row++)
		{
			if ((EUnitKind)created[row, CPediaRecord.C(created, "kind")] == EUnitKind.Division)
			{
				landUnit.Add(created[row, CPediaRecord.C(created, "unit")]);
			}
		}
		var fielded = new SortedDictionary<long, long[]>();
		for (int row = months.FirstAtOrAfter(from - 31 * 24); row < months.Count && months.Hours[row] <= to; row++)
		{
			long hour = months.Hours[row];
			if (!landUnit.Contains(months[row, CPediaRecord.C(months, "unit")])
				|| !members.TryGetValue(r.Text(months[row, CPediaRecord.C(months, "owner")]), out var m) || hour < m.Joined - 31 * 24 || (m.Left > 0 && hour > m.Left))
			{
				continue;
			}
			long[] at = fielded.TryGetValue(hour, out var s) ? s : fielded[hour] = new long[2];
			at[m.Side - 1] += months[row, CPediaRecord.C(months, "strength")] / 10;
		}
		if (fielded.Count < 2)
		{
			return;
		}
		var chart = new CPediaChart { Unit = w.Text("OHP_CHART_MEN", "Men") };
		chart.Lines.Add((w.Text("OHP_SIDE_AND_ALLIES", "$C$ and allies", ("C", r.Country(lead1))), 0));
		chart.Lines.Add((w.Text("OHP_SIDE_AND_ALLIES", "$C$ and allies", ("C", r.Country(lead2))), 1));
		foreach ((long hour, long[] values) in fielded)
		{
			chart.Points.Add(((int)(hour / OpenHOI3.Sim.CGameState.HoursPerDay), values));
		}
		var stat = new CPediaSection(w.Text("OHP_STAT_FIELDED_WAR", "Men under arms"));
		stat.Blocks.Add(new CPediaBlock { Chart = chart, Note = w.Text("OHP_NOTE_FIELDED_WAR", "On the first of each month, every division of each side's countries while at war, wherever it stood. Each campaign's page has the men in its own theatres.") });
		page.Statistics.Add(stat);
	}

	/// <summary>
	/// The war on the convoys: its raids, the ships each side lost from its convoys, how often the escorts beat the raiders
	/// off, the deadliest raiders; and in the statistics, each side's convoy ships lost month by month.
	/// </summary>
	private static void AddConvoys(CPediaRecord r, CPediaPage page, int war, Dictionary<string, (int Side, long Joined, long Left)> members)
	{
		CPediaWords w = r.Words;
		CPlaythroughTable raids = r.T("convoy_raid");
		var rows = raids.Where(CPediaRecord.C(raids, "war"), war);
		if (rows.Count == 0)
		{
			return;
		}
		int Lost(int row) => raids[row, CPediaRecord.C(raids, "escorts_before")] - raids[row, CPediaRecord.C(raids, "escorts_after")]
			+ raids[row, CPediaRecord.C(raids, "transports_before")] - raids[row, CPediaRecord.C(raids, "transports_after")];
		int SideOf(int row) => members.TryGetValue(r.Text(raids[row, CPediaRecord.C(raids, "convoy")]), out var m) ? m.Side : 0;
		int lost1 = rows.Where(row => SideOf(row) == 1).Sum(Lost), lost2 = rows.Where(row => SideOf(row) == 2).Sum(Lost);
		int beaten = rows.Count(row => raids[row, CPediaRecord.C(raids, "beaten_off")] == 1);
		string lead1 = members.Where(m => m.Value.Side == 1).Select(m => m.Key).FirstOrDefault() ?? "", lead2 = members.Where(m => m.Value.Side == 2).Select(m => m.Key).FirstOrDefault() ?? "";
		var section = new CPediaSection(w.Text("OHP_SECTION_CONVOYS", "War on the convoys"));
		section.Text(Plain(w.Text("OHP_CONVOYS_LEAD", "Raiders struck at convoys $N$; $A$'s side lost $L1$ from its convoys and $B$'s side $L2$. The escorts beat the raiders off $BEATEN$.",
			("N", w.Times(rows.Count)), ("A", r.Country(lead1)), ("L1", w.Counted(lost1, "OHP_N_SHIPS", "ship", "ships", none: true)),
			("B", r.Country(lead2)), ("L2", w.Counted(lost2, "OHP_N_SHIPS", "ship", "ships", none: true)),
			("BEATEN", beaten == 0 ? w.Text("OHP_NEVER", "never") : w.Times(beaten)))));
		var raiders = rows.GroupBy(row => raids[row, CPediaRecord.C(raids, "unit")]).Select(g => (Unit: g.Key, Raids: g.Count(), Sunk: g.Sum(Lost),
			Country: r.Text(raids[g.First(), CPediaRecord.C(raids, "raider")]))).Where(x => x.Sunk > 0).OrderByDescending(x => x.Sunk).Take(8).ToList();
		if (raiders.Count > 0)
		{
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_RAIDER", "Raider"), false), (w.Text("OHP_COL_COUNTRY", "Country"), false),
				(w.Text("OHP_COL_RAIDS", "Raids"), true), (w.Text("OHP_COL_SHIPS_SUNK", "Ships sunk"), true) });
			foreach (var x in raiders)
			{
				table.Rows.Add((new List<List<CPediaRun>> { Unit(r, x.Unit), Country(r, x.Country), Plain(x.Raids.ToString()), Plain(x.Sunk.ToString()) }, false));
			}
			section.Blocks.Add(new CPediaBlock { Subheading = w.Text("OHP_DEADLIEST_RAIDERS", "The deadliest raiders"), Table = table });
		}
		page.Sections.Add(section);

		// Each side's convoy ships lost, a month at a time.
		var monthly = new SortedDictionary<int, long[]>();
		foreach (int row in rows)
		{
			int side = SideOf(row);
			if (side == 0)
			{
				continue;
			}
			var d = CPediaRecord.DateOf(raids.Hours[row]);
			int month = new OpenHOI3.Sim.CDate(d.Year, d.Month, 1).DayNumber;
			long[] at = monthly.TryGetValue(month, out var v) ? v : monthly[month] = new long[2];
			at[side - 1] += Lost(row);
		}
		if (monthly.Count > 1)
		{
			var chart = new CPediaChart { Unit = w.Text("OHP_CHART_SHIPS", "Ships") };
			chart.Lines.Add((w.Text("OHP_SIDE_AND_ALLIES", "$C$ and allies", ("C", r.Country(lead1))), 0));
			chart.Lines.Add((w.Text("OHP_SIDE_AND_ALLIES", "$C$ and allies", ("C", r.Country(lead2))), 1));
			foreach ((int day, long[] values) in monthly)
			{
				chart.Points.Add((day, values));
			}
			var stat = new CPediaSection(w.Text("OHP_STAT_CONVOY_LOSSES", "Convoy ships lost"));
			stat.Blocks.Add(new CPediaBlock { Chart = chart, Note = w.Text("OHP_NOTE_CONVOYS", "Escorts and transports lost to raids, by the month they were lost in.") });
			page.Statistics.Add(stat);
		}
	}
}
