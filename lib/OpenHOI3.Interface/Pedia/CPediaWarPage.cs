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
	private sealed class CLosses
	{
		public long Men, Air, Bombing;
		public int Ships, Convoy;
	}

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
		var losses = new Dictionary<string, CLosses>();
		CLosses Of(string tag) => losses.TryGetValue(tag, out var l) ? l : losses[tag] = new CLosses();
		var battleMen = new Dictionary<int, long[]>();
		var led = new Dictionary<int, HashSet<int>>();
		foreach (int number in engagements)
		{
			var e = r.Eng(number);
			int battle = r.BattleOf(number);
			foreach (int leader in new[] { e.AttackerLeader, e.DefenderLeader }.Where(l => l != 0))
			{
				(led.TryGetValue(leader, out var set) ? set : led[leader] = new HashSet<int>()).Add(battle);
			}
			foreach (int row in units.Where(CPediaRecord.C(units, "battle"), number))
			{
				CLosses l = Of(r.Text(units[row, CPediaRecord.C(units, "owner")]));
				long lost = units[row, CPediaRecord.C(units, "strength_lost")];
				switch (e.Kind)
				{
					case ECombatKind.Land:
						l.Men += CPediaRecord.Men(lost);
						long[] men = battleMen.TryGetValue(battle, out var m) ? m : battleMen[battle] = new long[3];
						men[r.Camp(number, units[row, CPediaRecord.C(units, "side")])] += CPediaRecord.Men(lost);
						break;
					case ECombatKind.Air:
						l.Air += lost;
						break;
					case ECombatKind.Naval:
						break;
					default:
						l.Bombing += lost;
						break;
				}
			}
		}
		for (int row = 0; row < sunk.Count; row++)
		{
			if (inWar.Contains(sunk[row, CPediaRecord.C(sunk, "battle")]))
			{
				Of(r.Text(sunk[row, CPediaRecord.C(sunk, "owner")])).Ships++;
			}
		}
		foreach (int row in raids.Where(CPediaRecord.C(raids, "war"), war))
		{
			Of(r.Text(raids[row, CPediaRecord.C(raids, "convoy")])).Convoy += raids[row, CPediaRecord.C(raids, "escorts_before")]
				- raids[row, CPediaRecord.C(raids, "escorts_after")] + raids[row, CPediaRecord.C(raids, "transports_before")]
				- raids[row, CPediaRecord.C(raids, "transports_after")];
		}
		CLosses Total(List<string> side) => new()
		{
			Men = side.Sum(t => Of(t).Men), Air = side.Sum(t => Of(t).Air), Bombing = side.Sum(t => Of(t).Bombing),
			Ships = side.Sum(t => Of(t).Ships), Convoy = side.Sum(t => Of(t).Convoy),
		};
		CLosses total1 = Total(side1), total2 = Total(side2);
		var battles = engagements.Select(r.BattleOf).Distinct().ToList();

		// Commanders of a side, the first of each service, so the army's are not lost under the air force's.
		List<int> Commanders(List<string> side, OpenHOI3.Sim.Leaders.ELeaderType? type = null) => led
			.Where(pair => r.State.Leaders.TryGetValue(pair.Key, out var l) && l.Country is { } c && side.Contains(c.Value) && (type is null || l.Type == type))
			.OrderByDescending(pair => pair.Value.Count).ThenBy(pair => pair.Key).Select(pair => pair.Key).ToList();

		var page = new CPediaPage(new CPediaAddress(EPediaKind.War, war.ToString()), r.WarName(war))
		{
			Kind = w.Text("OHP_KIND_WAR", "War"),
			From = Plain(w.Text("OHP_FROM", "From OpenHOI3Pedia, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			InfoboxTitle = r.WarName(war),
		};
		long begun = startRow >= 0 ? started.Hours[startRow] : 0;
		string dates = (startRow >= 0 ? w.Date(begun) : "?") + " – " + (endRow >= 0 ? w.Date(endedWar.Hours[endRow]) : w.Text("OHP_ONGOING", "ongoing"));
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_DATE", "Date"), Value = Plain(dates) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_RESULT", "Result"), Value = Plain(endRow >= 0 ? w.Text("OHP_ENDED", "Ended") : w.Text("OHP_ONGOING_CAP", "Ongoing")) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CPediaInfoRow { Left = Lines(r, side1), Right = Lines(r, side2) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CPediaRun> LeaderLines(List<int> leaders) => leaders.Take(3).Select((l, i) => i == 0 ? Leader(r, l) : Join(Plain("\n"), Leader(r, l))).SelectMany(x => x).ToList();
		List<int> Foremost(List<string> side) => new[] { OpenHOI3.Sim.Leaders.ELeaderType.Land, OpenHOI3.Sim.Leaders.ELeaderType.Sea, OpenHOI3.Sim.Leaders.ELeaderType.Air }
			.SelectMany(t => Commanders(side, t).Take(1)).ToList();
		page.Infobox.Add(new CPediaInfoRow { Left = LeaderLines(Foremost(side1)), Right = LeaderLines(Foremost(side2)) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_CASUALTIES", "Casualties and losses"), Band = true });
		List<CPediaRun> Lost(CLosses t) => Plain(w.Text("OHP_MEN_AND_SHIPS", "$MEN$ men\n$SHIPS$ ships", ("MEN", CPediaWords.Figure(t.Men)), ("SHIPS", CPediaWords.Figure(t.Ships + t.Convoy))));
		page.Infobox.Add(new CPediaInfoRow { Left = Lost(total1), Right = Lost(total2) });

		// The lead.
		// A war the record began in the middle of has no day it began: it is told as already being fought.
		page.Lead.AddRange(startRow >= 0
			? w.Runs("OHP_WAR_LEAD", "The $WAR$ began on $DATE$, when $A$ went to war with $B$. ",
				("WAR", Bold(r.WarName(war))), ("DATE", Plain(w.Date(begun))), ("A", Country(r, lead1)), ("B", Country(r, lead2)))
			: w.Runs("OHP_WAR_LEAD_BEFORE", "The $WAR$, between $A$ and $B$, was already being fought when this playthrough's record began on $DATE$. ",
				("WAR", Bold(r.WarName(war))), ("DATE", Plain(w.Date(r.Began))), ("A", Country(r, lead1)), ("B", Country(r, lead2))));
		int more1 = side1.Count - 1, more2 = side2.Count - 1;
		if (more1 > 0 || more2 > 0)
		{
			string Joined(int n, string lead) => w.Text("OHP_WAR_JOINED", "$N$ joined $C$'s side", ("N", w.Counted(n, "OHP_N_MORE_COUNTRIES", "more country", "more countries")),
				("C", r.Country(lead)));
			page.Lead.AddRange(Plain(CPediaWords.Capital(more1 > 0 && more2 > 0
				? Joined(more1, lead1) + w.Text("OHP_AND_PLAIN", ", and ") + Joined(more2, lead2) + ". "
				: Joined(more1 > 0 ? more1 : more2, more1 > 0 ? lead1 : lead2) + ". ")));
		}
		string across = w.Counted(battles.Count, "OHP_N_BATTLES", "battle", "battles", none: true);
		page.Lead.AddRange(w.Runs(endRow >= 0 ? "OHP_WAR_LEAD_ENDED" : "OHP_WAR_LEAD_GOING",
			endRow >= 0 ? "It ended on $END$, after $N$ on land, at sea and in the air." : "By $DATE$ it was still being fought, across $N$ on land, at sea and in the air.",
			("END", Plain(endRow >= 0 ? w.Date(endedWar.Hours[endRow]) : "")), ("DATE", Plain(w.Date(r.State.Date))), ("N", Plain(across))));

		AddCampaigns(r, page, war, battles.Count);
		CPediaPocketPage.AddPockets(r, page, war);

		// Casualties and commanders, told.
		var heaviest = side1.Concat(side2).OrderByDescending(t => Of(t).Men).FirstOrDefault();
		var casualties = new CPediaSection(w.Text("OHP_SECTION_CASUALTIES", "Casualties"));
		casualties.Text(Join(
			w.Runs("OHP_WAR_CASUALTIES", "In its battles on land the war cost $A$ and its allies $N$ men, and $B$ and its allies $M$. ",
				("A", Plain(r.Country(lead1))), ("N", Plain(CPediaWords.Figure(total1.Men))), ("B", Plain(r.Country(lead2))), ("M", Plain(CPediaWords.Figure(total2.Men)))),
			heaviest is null || Of(heaviest).Men == 0 ? new() : w.Runs("OHP_WAR_HEAVIEST", "$C$ lost the most, $N$ men. ", ("C", Country(r, heaviest)), ("N", Plain(CPediaWords.Figure(Of(heaviest).Men)))),
			total1.Ships + total2.Ships + total1.Convoy + total2.Convoy == 0 ? new() : w.Runs("OHP_WAR_AT_SEA", "At sea $N$ went down in battle and $M$ were lost from convoys.",
				("N", Plain(w.Counted(total1.Ships + total2.Ships, "OHP_N_WARSHIPS", "warship", "warships", none: true))),
				("M", Plain(w.Counted(total1.Convoy + total2.Convoy, "OHP_N_SHIPS", "ship", "ships", none: true))))));
		page.Sections.Add(casualties);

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
		List<List<CPediaRun>> Cells(List<CPediaRun> first, CLosses l) => new() { first, Plain(CPediaWords.Figure(l.Men)), Plain(CPediaWords.Figure(l.Ships)),
			Plain(CPediaWords.Figure(l.Convoy)), Plain(CPediaWords.Figure(l.Air / 1000)) };
		foreach ((List<string> side, string lead, CLosses total) in new[] { (side1, lead1, total1), (side2, lead2, total2) })
		{
			table.Rows.Add((new List<List<CPediaRun>> { Join(Country(r, lead), Plain(" " + w.Text("OHP_AND_ALLIES", "and allies"))), new(), new(), new(), new() }, true));
			foreach (string tag in side.OrderByDescending(t => Of(t).Men).Where(t => Of(t).Men + Of(t).Ships + Of(t).Convoy + Of(t).Air > 0))
			{
				table.Rows.Add((Cells(Country(r, tag), Of(tag)), false));
			}
			table.Rows.Add((Cells(Plain(w.Text("OHP_TOTAL", "Total")), total), true));
		}
		table.Rows.Add((Cells(Plain(w.Text("OHP_BOTH_SIDES", "Both sides")), new CLosses
		{
			Men = total1.Men + total2.Men, Ships = total1.Ships + total2.Ships, Convoy = total1.Convoy + total2.Convoy, Air = total1.Air + total2.Air,
		}), true));
		byCountry.Blocks.Add(new CPediaBlock { Table = table, Note = w.Text("OHP_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule.") });
		page.Statistics.Add(byCountry);

		var bloodiest = new CPediaSection(w.Text("OHP_STAT_BLOODIEST", "Bloodiest battles"));
		var bt = new CPediaTable();
		bt.Columns.AddRange(new[] { (w.Text("OHP_COL_BATTLE", "Battle"), false), (w.Text("OHP_COL_DATES", "Dates"), false), (w.Text("OHP_COL_ENGAGEMENTS", "Engagements"), true),
			(w.Text("OHP_COL_ATTACKERS", "Attackers"), false), (w.Text("OHP_COL_DEFENDERS", "Defenders"), false), (w.Text("OHP_COL_VICTOR", "Victor"), false),
			(w.Text("OHP_COL_MEN_LOST", "Men lost"), true) });
		foreach ((int battle, long[] men) in battleMen.OrderByDescending(p => p.Value[1] + p.Value[2]).Take(10))
		{
			var list = r.EngagementsOf(battle);
			int victor = r.Victor(battle);
			bt.Rows.Add((new List<List<CPediaRun>>
			{
				Battle(r, battle), Plain(w.Span(r.Eng(list[0]).Start, r.BattleEnd(battle))), Plain(list.Count.ToString()),
				List(w, r.CampCountries(battle, 1).Select(t => Country(r, t))), List(w, r.CampCountries(battle, 2).Select(t => Country(r, t))),
				Plain(victor == 1 ? w.Text("OHP_ATTACKERS", "Attackers") : victor == 2 ? w.Text("OHP_DEFENDERS", "Defenders") : "–"),
				Plain(CPediaWords.Figure(men[1] + men[2])),
			}, false));
		}
		bloodiest.Blocks.Add(new CPediaBlock { Table = bt, Note = w.Text("OHP_NOTE_BATTLE", "A battle is every engagement at one place, each begun within a week of the last.") });
		page.Statistics.Add(bloodiest);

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
}
