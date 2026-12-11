using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A war's page (<c>docs/mechanics/wiki.md</c>, section 4): its sides, its course as a timeline, campaigns, encirclements,
/// casualties by country and commanders, and in its statistics the men each side had under arms and the convoy ships
/// lost a month. Men are land battles' (a strength point a hundred); ships are those sunk in its battles and those lost
/// from convoys raided in it.
/// </summary>
public static class CWikiWarPage
{
	/// <summary>How many of a side's countries the infobox lists before "+N more".</summary>
	private const int InfoboxCountries = 8;

	/// <summary>How many of a side's commanders the infobox lists.</summary>
	private const int InfoboxCommanders = 4;

	/// <summary>A pocket of more than this many men is a step of the war's course.</summary>
	private const long CoursePocketMen = 50_000;

	public static CWikiPage? Build(CWikiRecord r, int war) => Build(r, war, null);

	public static CWikiPage? Build(CWikiRecord r, int war, CWikiAccess? access)
	{
		if (war < 1 || war > r.State.Wars.Count || !CWikiAsOf.WarBegun(r, war))
		{
			return null;
		}
		bool restricted = access is { FullAccess: false } && !access.IsWarEnded(war);
		CWikiWords w = r.Words;
		CPlaythroughTable started = r.T("war_started"), endedWar = r.T("war_ended");
		CWar game = r.State.Wars[war - 1];

		// The sides: who joined which, and left; a war under way as the record began has its sides from the game. A country
		// that changed sides is on both, each of its figures credited to the side it was on at the hour (CWikiBelligerents).
		Dictionary<string, (int Side, long Joined, long Left)> members = r.WarMembers(war);
		CWikiBelligerents sides = CWikiBelligerents.Of(r, war);
		string lead1 = sides.Lead1, lead2 = sides.Lead2;
		List<string> side1 = sides.Side1, side2 = sides.Side2;
		int SideAt(string tag, long hour) => members.ContainsKey(tag) ? r.SideAt(war, tag, hour) : 0;
		int startRow = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		int endRow = endedWar.Where(CWikiRecord.C(endedWar, "war"), war).FirstOrDefault(-1);
		bool known = startRow >= 0, over = endRow >= 0;
		long begun = known ? started.Hours[startRow] : 0;
		long warEnd = over ? endedWar.Hours[endRow] : r.Now;
		// A war the record found already over has no day it ended: its end's hour is when the record found it so. One over
		// before the record began is a page of its sides and no more - the record holds nothing of it.
		bool unseen = over && !CWikiRecord.EndSeen(endedWar, endRow), beforeRecord = unseen && !known && warEnd <= r.Began;

		// The war's engagements; each country's losses on each side; who led most, on which side, and in which camp of each battle.
		List<int> engagements = r.EngagementsOfWar(war);
		if (restricted)
		{
			engagements = engagements.Where(n => access!.IsBattleVisible(r.BattleOf(n))).ToList();
		}
		var losses = restricted ? WarLossesFiltered(r, war, members, access!) : r.WarLossesBySide(war);
		CWikiLosses Of(string tag, int side) => losses.TryGetValue((tag, side), out var l) ? l : new CWikiLosses();
		var led = new Dictionary<(int Leader, int Side), HashSet<int>>();
		var ledCamp = new Dictionary<(int Leader, int Battle), int>();
		foreach (int number in engagements)
		{
			var e = r.Eng(number);
			int battle = r.BattleOf(number);
			if (restricted && access!.BattleAccess(battle) != EWikiBattleAccess.Full)
			{
				continue;
			}
			foreach ((int leader, int gameSide) in new[] { (e.AttackerLeader, 1), (e.DefenderLeader, 2) })
			{
				if (leader == 0 || !r.LeaderFits(leader, e.Kind) || (restricted && !access!.IsLeaderVisible(leader)))
				{
					continue;
				}
				int camp = r.Camp(number, gameSide);
				ledCamp.TryAdd((leader, battle), camp);
				// The war's side he fought on, by his camp's first country then - not his country now, which may have changed.
				int on = SideAt(r.CampCountries(battle, camp).FirstOrDefault() ?? "", e.Start);
				if (on != 0)
				{
					(led.TryGetValue((leader, on), out var set) ? set : led[(leader, on)] = new HashSet<int>()).Add(battle);
				}
			}
		}
		CWikiLosses total1 = CWikiLosses.Sum(side1.Select(t => Of(t, 1))), total2 = CWikiLosses.Sum(side2.Select(t => Of(t, 2)));
		var battles = engagements.Select(r.BattleOf).Distinct().ToList();
		var victors = new Dictionary<int, int>();
		int VictorOf(int battle) => victors.TryGetValue(battle, out int v) ? v : victors[battle] = r.Victor(battle);
		// The war's side a battle's camp fought for, by its first country as the battle began; 0 for a camp of none of the war's countries.
		int SideOf(int battle, int camp) => SideAt(r.CampCountries(battle, camp).FirstOrDefault() ?? "", r.Eng(battle).Start);
		int WonBy(int battle) => VictorOf(battle) is int v and not 0 ? SideOf(battle, v) : 0;

		// Commanders of a side, by battles led for it, of a service or of all.
		List<int> Commanders(int side, ELeaderType? type = null) => led
			.Where(pair => pair.Key.Side == side && r.State.Leaders.TryGetValue(pair.Key.Leader, out var l) && (type is null || l.Type == type))
			.OrderByDescending(pair => pair.Value.Count).ThenBy(pair => pair.Key.Leader).Select(pair => pair.Key.Leader).ToList();

		// The war's result where the record tells one: a side's leading country annexed while it was fought.
		string annexedLead = "";
		if (over && !unseen)
		{
			CPlaythroughTable annexed = r.T("annexed");
			long from = known ? begun : r.Began;
			for (int row = annexed.FirstAtOrAfter(from); row < annexed.Count && annexed.Hours[row] <= warEnd + OpenHOI3.Sim.CGameState.HoursPerDay; row++)
			{
				string tag = r.Text(annexed[row, CWikiRecord.C(annexed, "country")]);
				if (tag == lead1 || tag == lead2)
				{
					annexedLead = tag;
					break;
				}
			}
		}

		var page = new CWikiPage(new CWikiAddress(EWikiKind.War, war.ToString()), r.WarName(war))
		{
			Kind = w.Text("WIKI_KIND_WAR", "War"),
			InfoboxTitle = r.WarName(war),
		};
		if (restricted)
		{
			page.Hatnotes.Add(Plain(w.Text("WIKI_WAR_INTEL_HATNOTE",
				"Foreign battle details, fielded strength and casualties in this ongoing war are limited to confirmed intelligence.")));
		}
		string dates = beforeRecord ? w.Text("WIKI_ENDED_BEFORE_RECORD", "Ended before the record began")
			: unseen ? (known ? w.Text("WIKI_SPAN_END_UNRECORDED", "$FROM$ – date not recorded", ("FROM", w.Date(begun)))
				: w.Text("WIKI_FROM_START_TO_UNRECORDED", "From the start to a date not recorded"))
			: known
			? (over ? w.Span(begun, warEnd) : w.OpenSpan(begun))
			: over ? w.Text("WIKI_FROM_START_TO", "From the start to $DATE$", ("DATE", w.Date(warEnd))) : w.Text("WIKI_SINCE_START_CAP", "Since the start");
		// How long it lasted, or has so far, under its dates where its first day is known: "(6 years, 1 day)".
		string lasting = known && !unseen ? w.Lasting(begun, warEnd) : "";
		if (lasting.Length > 0)
		{
			dates += "\n" + w.Text("WIKI_INFO_LASTING", "($N$)", ("N", lasting));
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(dates) });
		if (!beforeRecord)
		{
			AddResult(r, page, war, members, lead1, lead2, known ? begun : r.Began, over ? warEnd : -1, annexedLead);
		}
		if (battles.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"),
				Value = new() { new CWikiRun(CWikiWords.Figure(battles.Count), new CWikiAddress(EWikiKind.Battles, $"war-{war}")) } });
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ENGAGEMENTS", "Engagements"), Value = Plain(CWikiWords.Figure(engagements.Count)) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		// A country that changed sides is listed on both, with when it was on each.
		List<CWikiRun> Capped(List<string> side, int number)
		{
			var runs = side.Take(InfoboxCountries).Select((tag, i) => i == 0 ? sides.Member(tag, number) : Join(Plain("\n"), sides.Member(tag, number))).SelectMany(x => x).ToList();
			return side.Count <= InfoboxCountries ? runs
				: Join(runs, Plain("\n" + w.Text("WIKI_N_MORE", "+$N$ more", ("N", CWikiWords.Figure(side.Count - InfoboxCountries)))));
		}
		page.Infobox.Add(new CWikiInfoRow { Left = Capped(side1, 1), Right = Capped(side2, 2) });
		// A war over before the record began: its sides as the game keeps them, and a sentence saying so - no leaders, no
		// course and no figures, of which the record holds none.
		if (beforeRecord)
		{
			string[] leads = new[] { lead1, lead2 }.Where(tag => tag.Length > 0).ToArray();
			var onDate = ("DATE", Plain(w.Date(r.Began)));
			page.Lead.AddRange(leads.Length == 2
				? w.Runs("WIKI_WAR_LEAD_OVER_BEFORE", "The $WAR$, between $A$ and $B$, had ended before this playthrough's record began on $DATE$.",
					("WAR", Bold(r.WarName(war))), ("A", Named(r, leads[0])), ("B", Named(r, leads[1])), onDate)
				: leads.Length == 1
				? w.Runs("WIKI_WAR_LEAD_OVER_BEFORE_ONE", "The $WAR$, in which $A$ fought, had ended before this playthrough's record began on $DATE$.",
					("WAR", Bold(r.WarName(war))), ("A", Named(r, leads[0])), onDate)
				: w.Runs("WIKI_WAR_LEAD_OVER_BEFORE_NONE", "The $WAR$ had ended before this playthrough's record began on $DATE$.",
					("WAR", Bold(r.WarName(war))), onDate));
			CWikiNavbox.AddWar(r, page, war);
			return page;
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMANDERS", "Commanders and leaders"), Band = true });
		List<CWikiRun> LeaderLines(List<int> leaders) => leaders.Take(InfoboxCommanders).Select((l, i) => i == 0 ? Leader(r, l) : Join(Plain("\n"), Leader(r, l))).SelectMany(x => x).ToList();
		// Its leading countries' heads of state first, as an encyclopedia lists a war's leaders - the one in office as the war
		// began where the record saw him take office before it, else today's - then its foremost commanders.
		List<CWikiRun> Heads(string lead)
		{
			var country = r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(lead));
			if (country is null)
			{
				return new();
			}
			CPlaythroughTable ministers = r.T("minister");
			int code = r.Record.Texts.Find(lead);
			if (known && code != 0)
			{
				int at = ministers.Where(CWikiRecord.C(ministers, "country"), code).LastOrDefault(row => ministers.Hours[row] <= begun
					&& r.Text(ministers[row, CWikiRecord.C(ministers, "post")]) == Screens.CLobbyText.HeadOfStatePost, -1);
				if (at >= 0)
				{
					return Minister(r, lead, ministers[at, CWikiRecord.C(ministers, "minister")]);
				}
			}
			return CWikiAsOf.Government(r, country).TryGetValue(Screens.CLobbyText.HeadOfStatePost, out var head) ? Minister(r, lead, head.Id) : new();
		}
		// Then its foremost commanders: the leaders of its highest headquarters - its theatres where it had any - by rank
		// (the maintainer's: battles led put the air commanders, who fight most, first); where the record saw none, the
		// commander of each service who led most battles.
		List<int> Foremost(int side)
		{
			var heads = HeadquartersLeaders(r, members, side, side == 1 ? lead1 : lead2, known ? begun : r.Began, warEnd, war);
			if (restricted)
			{
				heads = heads.Where(access!.IsLeaderVisible).ToList();
			}
			return heads.Count > 0 ? heads
				: new[] { ELeaderType.Land, ELeaderType.Sea, ELeaderType.Air }.SelectMany(t => Commanders(side, t).Take(1)).ToList();
		}
		List<CWikiRun> Leaders(string lead, int side)
		{
			List<CWikiRun> heads = Heads(lead), commanders = LeaderLines(Foremost(side));
			return heads.Count == 0 ? commanders : commanders.Count == 0 ? heads : Join(heads, Plain("\n"), commanders);
		}
		page.Infobox.Add(new CWikiInfoRow { Left = Leaders(lead1, 1), Right = Leaders(lead2, 2) });
		// A line for each loss there was: a war fought on land alone says nothing of warships. A war whose battles were none
		// of its own, or cost nothing, has no casualties band: the lead says where its battles were counted.
		List<CWikiRun> Lost(CWikiLosses t)
		{
			var lines = new List<string>();
			if (t.Men > 0)
			{
				lines.Add(MenText(w, t.Men));
			}
			if (t.Ships > 0)
			{
				lines.Add(w.CountedFigure(t.Ships, "WIKI_N_WARSHIPS", "warship", "warships"));
			}
			if (t.Convoy > 0)
			{
				lines.Add(w.CountedFigure(t.Convoy, "WIKI_N_CONVOY_SHIPS", "convoy ship", "convoy ships"));
			}
			return Plain(lines.Count == 0 ? "–" : string.Join("\n", lines));
		}
		if (total1.Men + total1.Ships + total1.Convoy + total2.Men + total2.Ships + total2.Convoy > 0)
		{
			// Headed by what it tells: men alone "Casualties", ships alone "Losses".
			page.Infobox.Add(new CWikiInfoRow { Label = CWikiLossesHeading.Text(w, total1.Men + total2.Men > 0, total1.Ships + total1.Convoy + total2.Ships + total2.Convoy > 0), Band = true });
			page.Infobox.Add(new CWikiInfoRow { Left = Lost(total1), Right = Lost(total2) });
		}

		// The lead: how it began, how many took each side, how far it has gone.
		// A war the record began in the middle of has no day it began: it is told as already being fought.
		// Who began it against whom, as the record told the declaration - the year's page and the papers tell it so - not the
		// sides' leaders today, which may have changed.
		(string opener1, string opener2) = Openers(r, war, lead1, lead2);
		page.Lead.AddRange(known
			? w.Runs("WIKI_WAR_LEAD", "The $WAR$ began on $DATE$, when $A$ went to war with $B$.",
				("WAR", Bold(r.WarName(war))), ("DATE", Plain(w.Date(begun))), ("A", Named(r, opener1)), ("B", Named(r, opener2)))
			: w.Runs("WIKI_WAR_LEAD_BEFORE", "The $WAR$, between $A$ and $B$, was already being fought when this playthrough's record began on $DATE$.",
				("WAR", Bold(r.WarName(war))), ("DATE", Plain(w.Date(r.Began))), ("A", Named(r, lead1)), ("B", Named(r, lead2))));
		if (side1.Count + side2.Count > 2)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			// A side of one country stood alone: "In all, three countries were on the Soviet Union's side; Finland stood alone."
			// Each side named for the whole war (CWikiBelligerents.Whole): "the Allies' side" where a faction named it most of it.
			page.Lead.AddRange(side1.Count == 1 || side2.Count == 1
				? w.Runs("WIKI_WAR_LEAD_ALONE_ON", "In all, $N$ were on $A$; $B$ stood alone.",
					("N", Plain(w.Counted(Math.Max(side1.Count, side2.Count), "WIKI_N_COUNTRIES", "country", "countries"))),
					("A", sides.On(side1.Count == 1 ? 2 : 1)), ("B", sides.Name(side1.Count == 1 ? 1 : 2)))
				: w.Runs("WIKI_WAR_LEAD_SIDES_ON", "In all, $N$ were on $A$ and $M$ on $B$.",
					("N", Plain(w.Counted(side1.Count, "WIKI_N_COUNTRIES", "country", "countries"))), ("A", sides.On(1)),
					("M", Plain(w.Count(side2.Count))), ("B", sides.On(2))));
			// One that changed sides is counted on both.
			if (side1.Intersect(side2).ToList() is { Count: > 0 } changed)
			{
				page.Lead.Add(CWikiRun.Plain(" "));
				page.Lead.AddRange(changed.Count == 1
					? w.Runs("WIKI_WAR_LEAD_CHANGED_ONE", "$C$ changed sides in it and is counted on both.", ("C", Named(r, changed[0], capital: true)))
					: w.Runs("WIKI_WAR_LEAD_CHANGED", "$C$ changed sides in it and are counted on both.", ("C", List(w, changed.Select((t, i) => Named(r, t, capital: i == 0))))));
			}
		}
		page.Lead.Add(CWikiRun.Plain(" "));
		string across = BattlesWhere(r, battles);
		// A war whose battles went to an earlier one fought by the same countries (playthrough.md, section 2) says so, where
		// "after no battles" would say what is not so.
		List<CWikiRun> elsewhere = CountedElsewhere(r, war, battles.Count == 0);
		// One the record found over at a load has no day it ended to tell.
		page.Lead.AddRange(Plain(unseen ? (battles.Count == 0 && elsewhere.Count > 0 ? w.Text("WIKI_WAR_LEAD_ENDED_UNRECORDED", "It ended on a date the record does not hold.")
				: w.Text("WIKI_WAR_LEAD_ENDED_UNRECORDED_AFTER", "It ended on a date the record does not hold, after $N$.", ("N", across)))
			: over ? (battles.Count == 0 && elsewhere.Count > 0 ? w.Text("WIKI_WAR_LEAD_ENDED_ON", "It ended on $END$.", ("END", w.Date(warEnd)))
				: w.Text("WIKI_WAR_LEAD_ENDED", "It ended on $END$, after $N$.", ("END", w.Date(warEnd)), ("N", across)))
			: battles.Count == 0 ? (elsewhere.Count > 0 ? "" : w.Text("WIKI_WAR_LEAD_NONE_YET", "No battle of it has been fought yet."))
			: w.Text("WIKI_WAR_LEAD_GOING", "So far it has seen $N$.", ("N", across))));
		if (elsewhere.Count > 0)
		{
			if (page.Lead.Count > 0 && page.Lead[^1].Text.Length > 0 && !page.Lead[^1].Text.EndsWith(' '))
			{
				page.Lead.Add(CWikiRun.Plain(" "));
			}
			page.Lead.AddRange(elsewhere);
		}

		AddCourse(r, page, war, members, lead1, lead2, known ? begun : -1, over ? warEnd : -1, annexedLead, restricted ? access : null);
		AddTurn(r, page, war, sides, known ? begun : r.Began, warEnd, over, restricted ? access : null);
		// Its fronts on maps: as it stands or ended in the infobox, and at its start and each side's largest (wiki.md, section 5a).
		Maps.CWikiWarMap.AddTo(r, page, war, lead1, lead2, known ? begun : r.Began, over ? warEnd : -1);

		// A war with no battle yet has no campaigns, battles or losses to tell: its sections wait for them.
		if (battles.Count > 0)
		{
			AddCampaigns(r, page, war, sides, WonBy, restricted ? access : null);
		}
		if (CWikiBattlesPage.MajorBattles(r, battles, new CWikiAddress(EWikiKind.Battles, $"war-{war}"), battles.Count, restricted ? access : null) is { } major)
		{
			page.Sections.Add(major);
		}
		CWikiPocketPage.AddPockets(r, page, war, access: restricted ? access : null);

		// Casualties: who lost the most, the sea told; each country's losses on each side in a table. Attrition is not a war's:
		// the record keeps a country's losses to it by the month, not by the war it was fighting, and a country in two wars at
		// once would be counted in both - it is on the country's page alone.
		var told = new List<List<CWikiRun>>();
		long MenOf(string tag) => CWikiRecord.Men(Of(tag, 1).LandStrength + Of(tag, 2).LandStrength);
		var heaviest = side1.Concat(side2).Distinct().OrderByDescending(MenOf).FirstOrDefault();
		if (heaviest is not null && MenOf(heaviest) > 0 && side1.Count + side2.Count > 2)
		{
			told.Add(w.Runs("WIKI_WAR_HEAVIEST", "$C$ lost the most men in land battles, $N$.", ("C", Named(r, heaviest, capital: true)), ("N", Plain(CWikiWords.Figure(MenOf(heaviest))))));
		}
		int ships = total1.Ships + total2.Ships, convoy = total1.Convoy + total2.Convoy;
		if (ships + convoy > 0)
		{
			string warships = w.Text("WIKI_WAR_SUNK", "$N$ went down in battle", ("N", w.Counted(ships, "WIKI_N_WARSHIPS", "warship", "warships")));
			string convoys = w.Text("WIKI_WAR_CONVOY_LOST", "$N$ were lost from convoys", ("N", w.Counted(convoy, "WIKI_N_SHIPS", "ship", "ships")));
			told.Add(Plain(w.Text("WIKI_WAR_AT_SEA", "At sea, $WHAT$.", ("WHAT", ships > 0 && convoy > 0 ? warships + w.Text("WIKI_LIST_AND", " and ") + convoys : ships > 0 ? warships : convoys))));
		}
		var casualties = new CWikiSection(w.Text("WIKI_SECTION_CASUALTIES", "Casualties"));
		if (told.Count > 0)
		{
			casualties.Text(told.Select((t, i) => i == 0 ? t : Join(Plain(" "), t)).SelectMany(x => x).ToList());
		}
		if (total1.Men + total2.Men + ships + convoy + total1.Air + total2.Air > 0)
		{
			var table = SideTable(r, new[] { (side1, lead1), (side2, lead2) },
				new[] { w.Text("WIKI_COL_MEN", "Men"), w.Text("WIKI_COL_SHIPS_SUNK", "Ships sunk"),
					w.Text("WIKI_COL_CONVOY", "Convoy ships"), w.Text("WIKI_COL_AIR_LOST", "Air strength lost") },
				(t, side) => new[] { Of(t, side).LandStrength, Of(t, side).Ships, Of(t, side).Convoy, Of(t, side).Air },
				new[] { sides.Label(1), sides.Label(2) }, sides.Member,
				shown: (column, exact) => column switch { 0 => CWikiRecord.Men(exact), 3 => exact / 1000, _ => exact });
			casualties.Blocks.Add(new CWikiBlock { Table = table, Hint = side1.Intersect(side2).Any()
				? w.Text("WIKI_NOTE_MEN_SIDES", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule. A country that changed sides is on each with what it lost while on it, a battle's by the hour it began.")
				: w.Text("WIKI_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule.") });
		}
		if (casualties.Blocks.Count > 0)
		{
			page.Sections.Add(casualties);
		}
		CWikiWallPage.AddLink(r, page, war);
		CWikiSection? convoyChart = AddConvoys(r, page, war, members, sides, restricted ? access : null);
		AddAftermath(r, page, war, members, lead1, lead2, known ? begun : r.Began, over ? warEnd : -1);

		// Commanders: each side's five of the army and navy who led most, in a table; those of the air force apart, below it -
		// air battles far outnumber the rest and are seldom decided, so a table of all would be airmen with no record.
		// Each by the flag of his own country as he last led in the war (CWikiAsOf.LeaderCountryAt, leader_country), as his
		// page and the records name him - not the owner of the units he led, which may be another's (German divisions lent to
		// Italy), nor his side's leader's; the owner of most of the units he led in its battles only for a commander the game
		// no longer holds.
		var engaged = engagements.ToHashSet();
		CPlaythroughTable ledUnits = r.T("battle_unit");
		string CountryOf(int leader)
		{
			List<int> led = ledUnits.Where(CWikiRecord.C(ledUnits, "leader"), leader).Where(row => engaged.Contains(ledUnits[row, CWikiRecord.C(ledUnits, "battle")])).ToList();
			if (r.State.Leaders.ContainsKey(leader))
			{
				return led.Count > 0 ? CWikiAsOf.LeaderCountryAt(r, leader, ledUnits.Hours[led[^1]]) : CWikiAsOf.LeaderCountry(r, leader);
			}
			var owners = led
				.GroupBy(row => ledUnits[row, CWikiRecord.C(ledUnits, "owner")]).OrderByDescending(g => g.Count()).ThenBy(g => g.First()).FirstOrDefault();
			return owners is not null ? r.Text(owners.Key) : "";
		}
		var commanders = new CWikiTable();
		commanders.Columns.AddRange(new[] { (w.Text("WIKI_COL_COMMANDER", "Commander"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
			(w.Text("WIKI_COL_SERVICE", "Service"), false), (w.Text("WIKI_COL_BATTLES_LED", "Battles led"), true), (w.Text("WIKI_COL_WON_LOST", "Won–lost"), true) });
		var airmen = new CWikiTable { Fit = true };
		airmen.Columns.AddRange(new[] { (w.Text("WIKI_COL_COMMANDER", "Commander"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
			(w.Text("WIKI_COL_BATTLES_LED", "Battles led"), true) });
		foreach (int side in new[] { 1, 2 })
		{
			foreach (int leader in Commanders(side, ELeaderType.Air).Take(AirCommanders))
			{
				airmen.Rows.Add((new List<List<CWikiRun>> { Leader(r, leader), FlagCell(r, CountryOf(leader)), Plain(CWikiWords.Figure(led[(leader, side)].Count)) }, false));
			}
			foreach (int leader in Commanders(side).Where(l => r.State.Leaders[l].Type != ELeaderType.Air).Take(5))
			{
				int won = led[(leader, side)].Count(b => VictorOf(b) != 0 && VictorOf(b) == ledCamp[(leader, b)]);
				int lost = led[(leader, side)].Count(b => VictorOf(b) != 0 && VictorOf(b) != ledCamp[(leader, b)]);
				commanders.Rows.Add((new List<List<CWikiRun>>
				{
					Leader(r, leader), FlagCell(r, CountryOf(leader)), Plain(CWikiWords.Capital(Service(w, r.State.Leaders[leader].Type))),
					Plain(CWikiWords.Figure(led[(leader, side)].Count)), Plain($"{won}–{lost}"),
				}, false));
			}
		}
		if (commanders.Rows.Count + airmen.Rows.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_SECTION_COMMANDERS", "Commanders"));
			if (commanders.Rows.Count > 0)
			{
				section.Blocks.Add(new CWikiBlock { Table = commanders, Hint = w.Text("WIKI_NOTE_COMMANDERS_LAND_SEA",
					"Each side's five commanders of the army and navy who led most often in its battles; won–lost, the battles his side won and lost.") });
			}
			if (airmen.Rows.Count > 0)
			{
				section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_SUB_IN_THE_AIR", "In the air") });
				section.Blocks.Add(new CWikiBlock { Table = airmen, Hint = w.Text("WIKI_NOTE_COMMANDERS_AIR",
					"Each side's three commanders of the air force who led most often in its battles.") });
			}
			page.Sections.Add(section);
		}
		AddSeeAlso(r, page, war, battles, members);

		// Statistics: the men under arms, the men lost a month and to date, then the convoy ships lost.
		AddFielded(r, page, war, r.WarSpans(war), sides, begun, warEnd, restricted ? access : null);
		if (battles.Count > 0)
		{
			if (restricted)
			{
				AddFilteredLossChart(r, page, war, sides, known ? begun : r.Began, warEnd, access!);
			}
			else
			{
				page.Statistics.AddRange(CWikiWarLossChart.Sections(r, war, sides, known ? begun : r.Began, warEnd));
			}
		}
		if (convoyChart is not null)
		{
			page.Statistics.Add(convoyChart);
		}
		CWikiNavbox.AddWar(r, page, war);
		if (!restricted)
		{
			CWikiWarShape.Add(r, page, war, sides, known ? begun : r.Began, warEnd, over);
		}
		return page;
	}

	/// <summary>A battle's kind as a page says it.</summary>
	public static string KindName(CWikiWords w, ECombatKind kind) => kind switch
	{
		ECombatKind.Land => w.Text("WIKI_KIND_LAND", "land"),
		ECombatKind.Naval => w.Text("WIKI_KIND_NAVAL", "naval"),
		ECombatKind.Air => w.Text("WIKI_KIND_AIR", "air"),
		ECombatKind.GroundBombing => w.Text("WIKI_KIND_BOMBING", "bombing"),
		ECombatKind.LandBombing => w.Text("WIKI_KIND_GROUND_ATTACK", "ground attack"),
		_ => w.Text("WIKI_KIND_NAVAL_BOMBING", "bombing of ships"),
	};

	/// <summary>A leader's service, lower case: "army", "navy", "air force".</summary>
	public static string Service(CWikiWords w, ELeaderType type) => type switch
	{
		ELeaderType.Land => w.Text("WIKI_SERVICE_ARMY", "army"),
		ELeaderType.Sea => w.Text("WIKI_SERVICE_NAVY", "navy"),
		_ => w.Text("WIKI_SERVICE_AIR", "air force"),
	};

	/// <summary>
	/// A country as running text names it, "the" before a name that takes one - "The" at a sentence's start - with its flag
	/// where a timeline or an infobox shows one.
	/// </summary>
	public static List<CWikiRun> Named(CWikiRecord r, string tag, bool capital = false, bool flag = false)
	{
		List<CWikiRun> runs = Prose(r, tag);
		if (runs.Count == 0)
		{
			return runs;
		}
		if (capital)
		{
			runs = Capitalised(runs);
		}
		if (flag)
		{
			runs[^1] = runs[^1] with { Flag = tag };
		}
		return runs;
	}

	/// <summary>A country's name as a phrase's text gives it, with "the" where it takes one: for a note or a chart's label.</summary>
	public static string NameText(CWikiRecord r, string tag) => r.TakesThe(tag) ? r.Words.Text("WIKI_THE", "the") + " " + r.Country(tag) : r.Country(tag);

	/// <summary>A country in a narrow column: its flag, its name on hover, a link.</summary>
	public static List<CWikiRun> FlagCell(CWikiRecord r, string tag) => string.IsNullOrEmpty(tag)
		? Plain("–") : new() { new CWikiRun(r.Country(tag), new CWikiAddress(EWikiKind.Country, tag), Flag: tag, FlagOnly: true) };

	/// <summary>Men as a page counts them: "1 man", "17,900 men".</summary>
	public static string MenText(CWikiWords w, long men) => men == 1 ? w.Text("WIKI_N_MEN_ONE", "$N$ man", ("N", "1"))
		: w.Text("WIKI_N_MEN", "$N$ men", ("N", CWikiWords.Figure(men)));

	/// <summary>
	/// Battles counted by where they were fought, only the places there were any: "two battles on land", "23 battles, 16 of
	/// them on land and 7 in the air". At sea is a naval battle; an air battle or any bombing is in the air.
	/// </summary>
	public static string BattlesWhere(CWikiRecord r, IReadOnlyCollection<int> battles)
	{
		CWikiWords w = r.Words;
		string total = w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles", none: true);
		var where = battles.GroupBy(b => r.Eng(b).Kind switch { ECombatKind.Land => 0, ECombatKind.Naval => 1, _ => 2 }).OrderBy(g => g.Key)
			.Select(g => (g.Key, Count: g.Count())).ToList();
		string Place(int key) => key switch
		{
			0 => w.Text("WIKI_ON_LAND", "on land"),
			1 => w.Text("WIKI_AT_SEA", "at sea"),
			_ => w.Text("WIKI_IN_THE_AIR", "in the air"),
		};
		if (where.Count == 0)
		{
			return total;
		}
		if (where.Count == 1)
		{
			return w.Text("WIKI_BATTLES_ALL_WHERE", "$N$ $WHERE$", ("N", total), ("WHERE", Place(where[0].Key)));
		}
		var parts = where.Select((x, i) => i == 0 ? w.Text("WIKI_N_OF_THEM_WHERE", "$N$ of them $WHERE$", ("N", w.Count(x.Count)), ("WHERE", Place(x.Key)))
			: $"{w.Count(x.Count)} {Place(x.Key)}").ToList();
		return w.Text("WIKI_BATTLES_WHERE", "$N$, $LIST$", ("N", total), ("LIST", w.And(parts)));
	}

	/// <summary>
	/// Where a war's battles were counted, where an earlier war took some or all of them (<see cref="CWikiRecord.WarsTakingBattles"/>):
	/// "Its battles were counted in the War of German Aggression, which its countries were fighting against each other at
	/// the same time: a battle goes to the first war its two sides are opposed in." <paramref name="none"/> for a war with
	/// no battle of its own; else those between its countries at war in both. Empty where no earlier war took any.
	/// </summary>
	public static List<CWikiRun> CountedElsewhere(CWikiRecord r, int war, bool none)
	{
		List<int> takers = r.WarsTakingBattles(war);
		if (takers.Count == 0)
		{
			return new List<CWikiRun>();
		}
		CWikiWords w = r.Words;
		var named = List(w, takers.Select(t => Join(Plain(w.Text("WIKI_THE", "the") + " "), War(r, t))));
		return none
			? w.Runs("WIKI_WAR_COUNTED_IN", "Its battles were counted in $WARS$, which its countries were fighting against each other at the same time: a battle goes to the first war its two sides are opposed in.",
				("WARS", named))
			: w.Runs("WIKI_WAR_PARTLY_COUNTED_IN", "Battles between those of its countries also at war with each other in $WARS$ were counted there: a battle goes to the first war its two sides are opposed in.",
				("WARS", named));
	}

	/// <summary>
	/// Losses by country, a side at a time: the side's total in bold - "Germany and allies" - and its countries after it,
	/// its leading country and each that lost something; a side of one country is one row; both sides' total last. A
	/// column nobody lost anything in is left out, a nought shown as a dash. Where <paramref name="shown"/> is given the
	/// values are exact - strength in thousandths - and it makes each figure shown of one, a column at a time: a side's and
	/// both sides' totals are of the exact figures, rounded once.
	/// </summary>
	public static CWikiTable SideTable(CWikiRecord r, IReadOnlyList<(List<string> Countries, string Lead)> sides, IReadOnlyList<string> headers, Func<string, long[]> values,
		Func<int, long, long>? shown = null) =>
		SideTable(r, sides, headers, (tag, _) => values(tag), shown: shown);

	/// <summary>
	/// <see cref="SideTable(CWikiRecord, IReadOnlyList{ValueTuple{List{string}, string}}, IReadOnlyList{string}, Func{string, long[]}, Func{int, long, long})"/>
	/// with each country's figures on each side, the sides numbered from 1 in the order given - a country that changed sides
	/// a row on each - and, where given, each side's total named by <paramref name="labels"/> and each country by
	/// <paramref name="member"/>.
	/// </summary>
	public static CWikiTable SideTable(CWikiRecord r, IReadOnlyList<(List<string> Countries, string Lead)> sides, IReadOnlyList<string> headers, Func<string, int, long[]> values,
		IReadOnlyList<string>? labels = null, Func<string, int, List<CWikiRun>>? member = null, Func<int, long, long>? shown = null)
	{
		CWikiWords w = r.Words;
		var known = new Dictionary<(string, int), long[]>();
		long[] Exact(string tag, int side) => known.TryGetValue((tag, side), out var v) ? v : known[(tag, side)] = values(tag, side);
		// A row's figures as shown; a total's are of the exact figures, made shown once.
		long[] Shown(long[] exact) => shown is null ? exact : exact.Select((x, i) => shown(i, x)).ToArray();
		long[] Of(string tag, int side) => Shown(Exact(tag, side));
		long[] Sum(IEnumerable<(string Tag, int Side)> rows)
		{
			var sum = new long[headers.Count];
			foreach ((string tag, int side) in rows)
			{
				long[] v = Exact(tag, side);
				for (int i = 0; i < sum.Length; i++)
				{
					sum[i] += v[i];
				}
			}
			return Shown(sum);
		}
		List<CWikiRun> Name(string tag, int side) => member?.Invoke(tag, side) ?? Country(r, tag);
		var all = sides.SelectMany((s, i) => s.Countries.Select(t => (Tag: t, Side: i + 1))).ToList();
		var columns = Enumerable.Range(0, headers.Count).Where(i => all.Any(x => Of(x.Tag, x.Side)[i] != 0)).DefaultIfEmpty(0).ToList();
		var table = new CWikiTable();
		table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		table.Columns.AddRange(columns.Select(i => (headers[i], true)));
		// A side's row is bold by its runs, not a total row: a total row is drawn last, and a side's heads its countries.
		List<List<CWikiRun>> Cells(List<CWikiRun> first, long[] v, bool bold = false) => new[] { first }
			.Concat(columns.Select(i => Plain(v[i] == 0 ? "–" : CWikiWords.Figure(v[i]))))
			.Select(cell => bold ? cell.Select(run => run with { Bold = true }).ToList() : cell).ToList();
		for (int index = 0; index < sides.Count; index++)
		{
			(List<string> countries, string lead) = sides[index];
			int side = index + 1;
			if (countries.Count == 1)
			{
				table.Rows.Add((Cells(Name(countries[0], side), Of(countries[0], side), bold: true), false));
			}
			else if (countries.Count > 1)
			{
				table.Rows.Add((Cells(labels is not null ? Plain(labels[index]) : Join(Country(r, lead), Plain(" " + w.Text("WIKI_AND_ALLIES", "and allies"))),
					Sum(countries.Select(t => (t, side))), bold: true), false));
				var listed = countries.Where(t => t == lead || Of(t, side).Any(x => x != 0)).OrderByDescending(t => Of(t, side)[columns[0]]).ThenBy(t => t != lead).ToList();
				// Allies that lost nothing leave the leading country's row the side's again: it is not repeated.
				if (listed.Count > 1)
				{
					foreach (string tag in listed)
					{
						table.Rows.Add((Cells(Name(tag, side), Of(tag, side)), false));
					}
				}
			}
		}
		if (sides.Count(s => s.Countries.Count > 0) > 1)
		{
			table.Rows.Add((Cells(Plain(w.Text("WIKI_BOTH_SIDES", "Both sides")), Sum(all)), true));
		}
		return table;
	}

	/// <summary>
	/// The course of the war, a timeline: its start, each country that joined it or left, each campaign opened, each pocket
	/// of more than 50,000 men, its end. <paramref name="begun"/> and <paramref name="ended"/> are -1 where the record has none.
	/// </summary>
	private static void AddCourse(CWikiRecord r, CWikiPage page, int war, Dictionary<string, (int Side, long Joined, long Left)> members,
		string lead1, string lead2, long begun, long ended, string annexedLead, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable sides = r.T("war_side"), annexed = r.T("annexed"), pockets = r.T("pocket_started");
		var entries = new List<(long Hour, int Order, List<CWikiRun> Runs)>();
		(string opener1, string opener2) = Openers(r, war, lead1, lead2);
		if (begun >= 0)
		{
			entries.Add((begun, 0, w.Runs("WIKI_COURSE_BEGAN", "$A$ went to war with $B$", ("A", Named(r, opener1, true, true)), ("B", Named(r, opener2, flag: true)))));
			// The pacts its outbreak ended between countries of its two sides: a non-aggression pact broken, access withdrawn.
			foreach (var (kind, country, other) in CWikiPacts.EndedBetween(r, begun, tag => members.ContainsKey(tag) ? r.SideAt(war, tag, begun) : 0))
			{
				entries.Add((begun, 0, CWikiPacts.Unstopped(CWikiPacts.Sentence(r, kind, country, other, made: false))));
			}
		}
		// Countries named in a step: four, and how many more.
		List<CWikiRun> Countries(List<string> tags)
		{
			// One more than four is named too: never "and one others".
			var named = tags.Take(tags.Count == 5 ? 5 : 4).Select((t, i) => Named(r, t, i == 0, true)).ToList();
			if (tags.Count > 5)
			{
				named.Add(Plain(w.Text("WIKI_N_OTHERS", "$N$ others", ("N", w.Count(tags.Count - 4)))));
			}
			return List(w, named);
		}
		var steps = sides.Where(CWikiRecord.C(sides, "war"), war).Select(row => (Hour: (long)sides.Hours[row], Tag: r.Text(sides[row, CWikiRecord.C(sides, "country")]),
			Side: sides[row, CWikiRecord.C(sides, "attacking")] == 1 ? 1 : 2, Joined: sides[row, CWikiRecord.C(sides, "joined")] == 1))
			// The two who began it are its start; all who left as it ended, its end.
			.Where(x => !(x.Joined && x.Hour == begun && (x.Tag == opener1 || x.Tag == opener2)) && !(!x.Joined && ended >= 0 && x.Hour >= ended - OpenHOI3.Sim.CGameState.HoursPerDay));
		foreach (var step in steps.GroupBy(x => (x.Hour, x.Side, x.Joined)))
		{
			List<string> tags = step.Select(x => x.Tag).Distinct().ToList();
			if (step.Key.Joined)
			{
				// The side as it stood then (CWikiWarSide): its leader's faction, else the one the war began by or against while
				// it was still in it, else the first of the side still in it then, as the day's page and the papers name it.
				var side = CWikiWarSide.At(r, war, step.Key.Side, step.Key.Hour, tags);
				entries.Add((step.Key.Hour, 1, side.Leader.Length > 0
					? w.Runs("WIKI_COURSE_JOINED_ON", "$LIST$ joined the war on $SIDE$", ("LIST", Countries(tags)), ("SIDE", CWikiWarSide.Possessive(r, side)))
					: w.Runs("WIKI_COURSE_JOINED_SIDE", "$LIST$ joined the war", ("LIST", Countries(tags)))));
				continue;
			}
			// One that left as it was annexed is told so.
			var gone = new List<string>();
			foreach (string tag in tags)
			{
				int code = r.Record.Texts.Find(tag);
				int row = code == 0 ? -1 : annexed.Where(CWikiRecord.C(annexed, "country"), code, step.Key.Hour - OpenHOI3.Sim.CGameState.HoursPerDay,
					step.Key.Hour + OpenHOI3.Sim.CGameState.HoursPerDay + 1).FirstOrDefault(-1);
				if (row >= 0)
				{
					entries.Add((step.Key.Hour, 1, w.Runs("WIKI_COURSE_ANNEXED", "$C$ was annexed by $BY$",
						("C", Named(r, tag, true, true)), ("BY", Named(r, r.Text(annexed[row, CWikiRecord.C(annexed, "by")]), flag: true)))));
				}
				else
				{
					gone.Add(tag);
				}
			}
			if (gone.Count > 0)
			{
				entries.Add((step.Key.Hour, 1, w.Runs("WIKI_COURSE_LEFT", "$LIST$ left the war", ("LIST", Countries(gone)))));
			}
		}
		foreach (CWikiCampaign c in r.AllCampaigns(war))
		{
			if (access is not null && !access.IsCampaignVisible(c.Id))
			{
				continue;
			}
			int firstBattle = access is null ? c.Battles[0] : c.Battles.FirstOrDefault(access.IsBattleVisible);
			if (firstBattle == 0)
			{
				continue;
			}
			entries.Add((r.Eng(firstBattle).Start, 2, w.Runs("WIKI_COURSE_CAMPAIGN", "The $C$ opened with the $B$",
				("C", CWikiBattlesPage.CampaignLink(r, c)), ("B", Battle(r, firstBattle)))));
			// And its end, as its page tells it: the day its last battle to end ended, that battle named - none for one still
			// fought, or of one battle, which opened and closed it.
			var visBattles = access is null ? c.Battles : c.Battles.Where(access.IsBattleVisible).ToList();
			if (visBattles.Count > 1 && c.Battles.All(r.BattleOver))
			{
				int last = visBattles.OrderBy(r.BattleEnd).Last();
				entries.Add((r.BattleEnd(last), 2, last == firstBattle
					? w.Runs("WIKI_COURSE_CAMPAIGN_ENDED_SAME", "The $C$ ended as the $B$ that opened it ended", ("C", CWikiBattlesPage.CampaignLink(r, c)), ("B", Battle(r, last)))
					: w.Runs("WIKI_COURSE_CAMPAIGN_ENDED", "The $C$ ended with the $B$", ("C", CWikiBattlesPage.CampaignLink(r, c)), ("B", Battle(r, last)))));
			}
		}
		foreach (int row in pockets.Where(CWikiRecord.C(pockets, "war"), war).Where(row => pockets[row, CWikiRecord.C(pockets, "men")] > CoursePocketMen))
		{
			int pocketId = pockets[row, CWikiRecord.C(pockets, "pocket")];
			if (access is not null && !access.IsPocketVisible(pocketId))
			{
				continue;
			}
			entries.Add((pockets[row, CWikiRecord.C(pockets, "formed")], 3, w.Runs("WIKI_COURSE_POCKET", "The $P$ trapped $N$ men of $C$",
				("P", new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket, pocketId.ToString())) }),
				("N", Plain(CWikiWords.Figure(pockets[row, CWikiRecord.C(pockets, "men")]))),
				("C", Named(r, r.Text(pockets[row, CWikiRecord.C(pockets, "country")]), flag: true)))));
		}
		if (ended >= 0)
		{
			List<CWikiRun>? script = CWikiSettlement.Ending(r, war) is { How: OpenHOI3.Sim.Playthrough.ESettlement.Script } ending
				? ScriptOf(r, ending.Hour, ending.Country, ending.By) : null;
			entries.Add((ended, 9, annexedLead.Length > 0
				? w.Runs("WIKI_COURSE_ENDED_ANNEXED", "The war ended with $C$ annexed", ("C", Named(r, annexedLead, flag: true)))
				: script is not null ? w.Runs("WIKI_COURSE_ENDED_BY", "The war ended, brought to an end by $E$", ("E", script))
				: Plain(w.Text("WIKI_COURSE_ENDED", "The war ended"))));
		}
		// Above the timeline, which a long war's joinings fill, its largest moments in a few lines: its bloodiest battles and
		// the most valuable cities that fell in it.
		List<CWikiRun> told = Highlights(r, war, begun >= 0 ? begun : r.Began, ended >= 0 ? ended : r.Now, access);
		if (entries.Count < 2 && told.Count == 0)
		{
			return;
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_COURSE", "Course of the war"));
		if (told.Count > 0)
		{
			section.Text(told);
		}
		if (entries.Count >= 2)
		{
			var timeline = new CWikiTimeline { Cap = 10 };
			foreach (var entry in entries.OrderBy(e => e.Hour).ThenBy(e => e.Order))
			{
				timeline.Entries.Add(new CWikiEntry(w.ShortDate(entry.Hour), entry.Runs));
			}
			section.Blocks.Add(new CWikiBlock { Timeline = timeline });
		}
		page.Sections.Add(section);
	}

	/// <summary>How many of a war's bloodiest battles, and of its most valuable cities that fell, its course names.</summary>
	public const int CourseBattles = 3, CourseCities = 4;

	/// <summary>
	/// A war's largest moments, for the head of its course: its <see cref="CourseBattles"/> bloodiest battles on land by the
	/// men they cost, each with its dates; and the <see cref="CourseCities"/> provinces of most victory points whose control
	/// passed from one of its sides to the other while it was fought - each country's side by the hour, while it was in the
	/// war - told in the order they fell, each at its first fall, with the country it fell to and the day. Empty where it
	/// has neither.
	/// </summary>
	private static List<CWikiRun> Highlights(CWikiRecord r, int war, long from, long to, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		var sentences = new List<List<CWikiRun>>();
		List<int> bloodiest = r.EngagementsOfWar(war).Select(r.BattleOf).Distinct()
			.Where(b => (access is null || access.BattleAccess(b) == EWikiBattleAccess.Full) && r.LandMenLost(b) > 0)
			.OrderByDescending(r.LandMenLost).ThenBy(b => b).Take(CourseBattles).ToList();
		if (bloodiest.Count > 0)
		{
			// Each with its dates: "2–17 September 1939", "since 3 May 1951" for one still fought.
			var named = bloodiest.Select(b => Join(Battle(r, b), Plain(" ("), Plain(r.BattleOver(b)
				? w.Span(r.Eng(b).Start, r.BattleEnd(b)) : w.Text("WIKI_SINCE_DATE", "since $DATE$", ("DATE", w.Date(r.Eng(b).Start)))), Plain(")"))).ToList();
			sentences.Add(bloodiest.Count == 1
				? w.Runs("WIKI_COURSE_BLOODIEST_ONE", "Its bloodiest battle was the $B$.", ("B", named[0]))
				: w.Runs("WIKI_COURSE_BLOODIEST", "Its bloodiest battles were the $B$.", ("B", List(w, named.Select((x, i) => i == 0 ? x : Join(Plain(w.Text("WIKI_THE", "the") + " "), x))))));
		}
		// Each province's first fall from one side to the other, and to whom.
		CPlaythroughTable control = r.T("province_controller");
		var fell = new Dictionary<int, (long Hour, string To)>();
		for (int row = control.FirstAtOrAfter(from); row < control.Count && control.Hours[row] <= to; row++)
		{
			int province = control[row, CWikiRecord.C(control, "province")];
			if (fell.ContainsKey(province) || province <= 0 || province >= r.State.Provinces.Count || r.State.Province(province).Points <= 0)
			{
				continue;
			}
			long hour = control.Hours[row];
			string giver = r.Text(control[row, CWikiRecord.C(control, "from")]), taker = r.Text(control[row, CWikiRecord.C(control, "to")]);
			int a = r.SideIn(war, giver, hour), b = r.SideIn(war, taker, hour);
			if (a != 0 && b != 0 && a != b)
			{
				fell[province] = (hour, taker);
			}
		}
		var cities = fell.OrderByDescending(pair => r.State.Province(pair.Key).Points).ThenBy(pair => pair.Value.Hour).ThenBy(pair => pair.Key)
			.Take(CourseCities).OrderBy(pair => pair.Value.Hour).ThenBy(pair => pair.Key).ToList();
		if (cities.Count > 0)
		{
			var named = cities.Select(pair => w.Runs("WIKI_COURSE_CITY_FELL", "$P$ (to $C$, $DATE$)", ("P", Province(r, pair.Key)),
				("C", Named(r, pair.Value.To)), ("DATE", Plain(w.Date(pair.Value.Hour))))).ToList();
			sentences.Add(cities.Count == 1
				? w.Runs("WIKI_COURSE_CITIES_ONE", "The most valuable city to fall in it, by victory points, was $LIST$.", ("LIST", named[0]))
				: w.Runs("WIKI_COURSE_CITIES", "The most valuable cities to fall in it, by victory points, were $LIST$.", ("LIST", List(w, named))));
		}
		return sentences.Select((x, i) => i == 0 ? x : Join(Plain(" "), x)).SelectMany(x => x).ToList();
	}

	/// <summary>The fewest months, land battles and provinces passed between the sides that how a war turned is told for.</summary>
	public const int TurnMonths = 6, TurnBattles = 20, TurnProvinces = 10;

	/// <summary>
	/// How the war turned, a section after its course: the ground each side held a month at a time - of the provinces whose
	/// control passed between the two sides in it (<c>province_controller</c>), each counted for the side of the country
	/// controlling it while that country was in the war - and the land battles each side won a month; and a sentence naming
	/// the turning point, the month a side held most ground before losing it again, with how fast it lost it after. Only for
	/// a war of six months, twenty battles on land and ten provinces passed between the sides.
	/// </summary>
	private static void AddTurn(CWikiRecord r, CWikiPage page, int war, CWikiBelligerents sides, long from, long to, bool over, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		const long Day = OpenHOI3.Sim.CGameState.HoursPerDay;
		// Its side at an hour, in a span it was in the war: a country that left and joined again had none between, and one
		// that changed sides is on each in its turn.
		int SideAt(string tag, long hour) => r.SideIn(war, tag, hour);

		// The ground fought over: every province that passed from one side to the other while the war was fought.
		CPlaythroughTable control = r.T("province_controller");
		var contested = new SortedSet<int>();
		for (int row = control.FirstAtOrAfter(from); row < control.Count && control.Hours[row] <= to; row++)
		{
			long hour = control.Hours[row];
			int a = SideAt(r.Text(control[row, CWikiRecord.C(control, "from")]), hour), b = SideAt(r.Text(control[row, CWikiRecord.C(control, "to")]), hour);
			if (a != 0 && b != 0 && a != b)
			{
				contested.Add(control[row, CWikiRecord.C(control, "province")]);
			}
		}
		var land = r.EngagementsOfWar(war).Where(n => r.Eng(n).Kind == ECombatKind.Land).Select(r.BattleOf).Distinct()
			.Where(b => access is null || access.IsBattleVisible(b)).ToList();
		// The hours of the chart: the war's first, the first of each month after, and its last.
		var hours = new List<long> { from };
		var first = CWikiRecord.DateOf(from);
		for (var month = new OpenHOI3.Sim.CDate(first.Year, first.Month, 1).AddMonths(1); month.DayNumber * Day < to; month = month.AddMonths(1))
		{
			hours.Add(month.DayNumber * Day);
		}
		// A war over is counted last at its last hour fought: as it ends every country has left it, and holds nothing for a side.
		long lastFought = over ? Math.Max(from, to - 1) : to;
		if (hours[^1] < lastFought)
		{
			hours.Add(lastFought);
		}
		if (hours.Count < TurnMonths + 1 || land.Count < TurnBattles || contested.Count < TurnProvinces)
		{
			return;
		}

		// Who held each province at an hour: the last change by then, else the first change's giver.
		string HeldAt(int province, long hour)
		{
			var changes = r.ControlOf(province);
			int last = changes.FindLastIndex(c => c.Hour <= hour);
			return last >= 0 ? changes[last].To : changes[0].From;
		}
		var held = new long[2][] { new long[hours.Count], new long[hours.Count] };
		var points = new long[2][] { new long[hours.Count], new long[hours.Count] };
		for (int i = 0; i < hours.Count; i++)
		{
			foreach (int province in contested)
			{
				int side = SideAt(HeldAt(province, hours[i]), hours[i]);
				if (side != 0)
				{
					held[side - 1][i]++;
					points[side - 1][i] += province < r.State.Provinces.Count ? r.State.Province(province).Points : 0;
				}
			}
		}
		var ground = new CWikiChart { Unit = w.Text("WIKI_CHART_PROVINCES", "Provinces") };
		ground.Lines.Add((sides.Label(1), 0));
		ground.Lines.Add((sides.Label(2), 1));
		for (int i = 0; i < hours.Count; i++)
		{
			ground.Points.Add(((int)(hours[i] / Day), new[] { held[0][i], held[1][i] }));
		}

		// The land battles each side won, by the month each ended.
		var won = new SortedDictionary<int, long[]>();
		for (int i = 0; i < hours.Count; i++)
		{
			var d = CWikiRecord.DateOf(hours[i]);
			int month = new OpenHOI3.Sim.CDate(d.Year, d.Month, 1).DayNumber;
			// A month only just begun as the war ends, or as the record is read, has no battles to tell yet.
			if (i == 0 || i < hours.Count - 1 || hours[i] - month * Day >= Day)
			{
				won.TryAdd(month, new long[2]);
			}
		}
		foreach (int battle in land.Where(r.BattleOver))
		{
			int victor = r.Victor(battle);
			int side = victor == 0 ? 0 : r.SideAt(war, r.CampCountries(battle, victor).FirstOrDefault() ?? "", r.Eng(battle).Start);
			var d = CWikiRecord.DateOf(r.BattleEnd(battle));
			if (side != 0 && won.TryGetValue(new OpenHOI3.Sim.CDate(d.Year, d.Month, 1).DayNumber, out var month))
			{
				month[side - 1]++;
			}
		}
		var battles = new CWikiChart { Unit = w.Text("WIKI_CHART_BATTLES_WON", "Battles won") };
		battles.Lines.Add((sides.Label(1), 0));
		battles.Lines.Add((sides.Label(2), 1));
		foreach ((int day, long[] values) in won)
		{
			battles.Points.Add((day, values));
		}

		// The turning point: the side that lost most of the ground it once held, from the month it held most.
		var section = new CWikiSection(w.Text("WIKI_SECTION_TURN", "How the war turned"));
		var told = new List<CWikiRun>();
		int last = hours.Count - 1;
		long enough = Math.Max(5, contested.Count / 10);
		var turned = new[] { 1, 2 }.Select(s => (Side: s, Peak: Array.IndexOf(held[s - 1], held[s - 1].Max())))
			.Select(x => (x.Side, x.Peak, Fall: held[x.Side - 1][x.Peak] - held[x.Side - 1][last]))
			.Where(x => x.Fall >= enough).OrderByDescending(x => x.Fall).ToList();
		List<CWikiRun> Name(int side, bool capital) => sides.Name(side, capital);
		if (turned.Count > 0)
		{
			(int side, int peak, long fall) = turned[0];
			double months = (hours[last] - hours[peak]) / (Day * 30.44);
			long rate = (long)Math.Round(fall / Math.Max(1, months));
			string pace = months >= 2 && rate >= 1
				? w.Text("WIKI_TURN_RATE", "an average of $N$ a month", ("N", w.Counted(rate, "WIKI_N_PROVINCES", "province", "provinces")))
				: w.Counted(fall, "WIKI_N_PROVINCES", "province", "provinces");
			told.AddRange(peak == 0
				? w.Runs(over ? "WIKI_TURN_LOST_FROM_START" : "WIKI_TURN_LOSING_FROM_START",
					over ? "$SIDE$ lost ground from the start, $PACE$." : "$SIDE$ has lost ground since the start, $PACE$.",
					("SIDE", Name(side, true)), ("PACE", Plain(pace)))
				: w.Runs(over ? "WIKI_TURN_PEAK" : "WIKI_TURN_PEAK_GOING",
					over ? "$SIDE$ held most ground in $MONTH$; from then on it lost $PACE$." : "$SIDE$ held most ground in $MONTH$; since then it has lost $PACE$.",
					("SIDE", Name(side, true)), ("MONTH", Plain(CWikiWords.MonthYear(w, hours[peak]))), ("PACE", Plain(pace))));
		}
		else
		{
			// No side gave back what it took: the one that gained, if either did.
			int gainer = held[0][last] - held[0][0] >= held[1][last] - held[1][0] ? 1 : 2;
			long gain = held[gainer - 1][last] - held[gainer - 1][0];
			if (gain >= enough)
			{
				told.AddRange(w.Runs(over ? "WIKI_TURN_GAINED" : "WIKI_TURN_GAINING", over ? "$SIDE$ gained ground through the war, $N$ in all." : "$SIDE$ has gained ground through the war, $N$ so far.",
					("SIDE", Name(gainer, true)), ("N", Plain(w.Counted(gain, "WIKI_N_PROVINCES", "province", "provinces")))));
			}
		}
		// Where it stands: who holds the ground fought over, and its victory points where it has any.
		if (told.Count > 0)
		{
			told.Add(CWikiRun.Plain(" "));
		}
		long allPoints = contested.Sum(p => p < r.State.Provinces.Count ? (long)r.State.Province(p).Points : 0);
		int whole = held[0][last] == contested.Count ? 1 : held[1][last] == contested.Count ? 2 : 0;
		if (whole != 0)
		{
			// One side holds it all: "When it ended, Nationalist Spain held all 231 provinces that passed between the sides."
			told.AddRange(w.Runs(over ? "WIKI_TURN_ENDED_ALL" : "WIKI_TURN_NOW_ALL",
				over ? "When it ended, $A$ held all $N$ that passed between the sides$VP$." : "Today $A$ holds all $N$ that have passed between the sides$VP$.",
				("A", Name(whole, false)), ("N", Plain(w.Counted(contested.Count, "WIKI_N_PROVINCES", "province", "provinces"))),
				("VP", Plain(allPoints > 0 ? w.Text("WIKI_TURN_VP_ALL", ", and their $V$ victory points", ("V", CWikiWords.Figure(allPoints))) : ""))));
		}
		else
		{
			told.AddRange(w.Runs(over ? "WIKI_TURN_ENDED" : "WIKI_TURN_NOW",
				over ? "When it ended, $A$ held $N1$ and $B$ $N2$ of the $N$ that passed between the sides$VP$." : "Today $A$ holds $N1$ and $B$ $N2$ of the $N$ that have passed between the sides$VP$.",
				("A", Name(1, false)), ("N1", Plain(w.CountNone(held[0][last]))), ("B", Name(2, false)), ("N2", Plain(w.CountNone(held[1][last]))),
				("N", Plain(w.Counted(contested.Count, "WIKI_N_PROVINCES", "province", "provinces"))),
				("VP", Plain(allPoints > 0 ? w.Text("WIKI_TURN_VP", ", with $V1$ and $V2$ of their $V$ victory points",
					("V1", w.CountNone(points[0][last])), ("V2", w.CountNone(points[1][last])), ("V", CWikiWords.Figure(allPoints))) : ""))));
		}
		section.Text(told);
		section.Blocks.Add(new CWikiBlock { Chart = ground, Hint = w.Text("WIKI_NOTE_TURN_GROUND",
			"On the first of each month, the provinces each side controlled of those whose control passed between the two sides in the war; a country's while it was in the war.") });
		section.Blocks.Add(new CWikiBlock { Chart = battles, Hint = w.Text("WIKI_NOTE_TURN_BATTLES", "The battles on land each side won, by the month each ended.") });
		page.Sections.Add(section);
	}

	/// <summary>
	/// The war's campaigns (<see cref="CWikiRecord.Campaigns"/>), a table of links to their pages: each one's dates, who
	/// opened it, its battles, how many each side won, and the men lost in them - a table a continent, each under its name,
	/// where they were fought on more than one, as an encyclopedia's campaign box groups a war's theatres.
	/// </summary>
	private static void AddCampaigns(CWikiRecord r, CWikiPage page, int war, CWikiBelligerents sides, Func<int, int> wonBy, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		var campaigns = r.Campaigns(war, out int smaller);
		var atSea = r.CampaignsAtSea(war, out int smallerAtSea);
		if (access is not null)
		{
			campaigns = campaigns.Where(c => access.IsCampaignVisible(c.Id)).ToList();
			atSea = atSea.Where(c => access.IsCampaignVisible(c.Id)).ToList();
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_CAMPAIGNS", "Campaigns"));
		if (campaigns.Count == 0)
		{
			section.Text(Plain(w.Text("WIKI_NO_CAMPAIGNS_STOOD", "No campaign stood out of its fighting on land.")));
			AddCampaignsAtSea(r, section, atSea, smallerAtSea, sides, wonBy, false);
			page.Sections.Add(section);
			return;
		}
		section.Text(Plain(w.Text("WIKI_CAMPAIGNS_LEAD", "The fighting on land fell into $N$", ("N", w.Counted(campaigns.Count, "WIKI_N_CAMPAIGNS", "campaign", "campaigns")))
			+ (smaller == 1 ? w.Text("WIKI_CAMPAIGNS_SMALLER_END_ONE", ", besides a smaller one.")
				: smaller > 1 ? w.Text("WIKI_CAMPAIGNS_SMALLER_END", ", besides $N$ smaller ones.", ("N", w.Count(smaller))) : ".")));
		var continents = CWikiCampaignGrouping.ByContinent(campaigns);
		foreach ((string continent, List<CWikiCampaign> fought) in continents)
		{
			if (continents.Count > 1)
			{
				section.Blocks.Add(new CWikiBlock { Subheading = CWikiCampaignGrouping.ContinentHeading(r, continent) });
			}
			var table = new CWikiTable { Cap = 10 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_CAMPAIGN", "Campaign"), false), (w.Text("WIKI_COL_DATES", "Dates"), false),
				(w.Text("WIKI_COL_OPENED_BY", "Opened by"), false), (w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_WON", "Won"), true),
				(w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
			foreach (var c in fought)
			{
				var cb = access is null ? c.Battles : c.Battles.Where(access.IsBattleVisible).ToList();
				int won1 = cb.Count(b => wonBy(b) == 1), won2 = cb.Count(b => wonBy(b) == 2);
				bool exactMen = access is null || cb.All(b => access.BattleAccess(b) == EWikiBattleAccess.Full);
				table.Rows.Add((new List<List<CWikiRun>>
				{
					CWikiBattlesPage.CampaignLink(r, c), Plain(r.CampaignDates(c, cell: true)), FlagCell(r, r.CampCountries(cb.Count > 0 ? cb[0] : c.Battles[0], 1).FirstOrDefault() ?? ""),
					Plain(CWikiWords.Figure(cb.Count)), Plain($"{won1}–{won2}"),
					Plain(!exactMen ? "?" : cb.Any(r.LossesOpen) ? "–" : CWikiWords.Figure(CWikiRecord.Men(cb.Sum(r.LandStrengthLost)))),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_CAMPAIGNS_WON_BY", "Won: the battles won by $A$, then by $B$.",
				("A", sides.Text(1)), ("B", sides.Text(2))) });
		}
		AddCampaignsAtSea(r, section, atSea, smallerAtSea, sides, wonBy, true);
		page.Sections.Add(section);
	}

	/// <summary>
	/// The war's campaigns at sea (<see cref="CWikiRecord.CampaignsAtSea"/>), after those on land, under "At sea" as an
	/// encyclopedia's box puts its other campaigns last: a sentence of how many, and a table - each one's dates, who opened
	/// it, its battles, how many each side won, and the warships and convoy ships sunk in it. Nothing for a war with none.
	/// </summary>
	private static void AddCampaignsAtSea(CWikiRecord r, CWikiSection section, List<CWikiCampaign> atSea, int smaller, CWikiBelligerents sides,
		Func<int, int> wonBy, bool heading)
	{
		if (atSea.Count == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		if (heading)
		{
			section.Blocks.Add(new CWikiBlock { Subheading = CWikiCampaignGrouping.ContinentHeading(r, CWikiCampaignGrouping.AtSea) });
		}
		section.Blocks.Add(new CWikiBlock { Paragraph = Plain(w.Text("WIKI_CAMPAIGNS_AT_SEA_LEAD", "The fighting at sea fell into $N$", ("N", w.Counted(atSea.Count, "WIKI_N_CAMPAIGNS", "campaign", "campaigns")))
			+ (smaller == 1 ? w.Text("WIKI_CAMPAIGNS_SMALLER_END_ONE", ", besides a smaller one.")
				: smaller > 1 ? w.Text("WIKI_CAMPAIGNS_SMALLER_END", ", besides $N$ smaller ones.", ("N", w.Count(smaller))) : ".")) });
		var table = new CWikiTable { Cap = 10 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_CAMPAIGN", "Campaign"), false), (w.Text("WIKI_COL_DATES", "Dates"), false),
			(w.Text("WIKI_COL_OPENED_BY", "Opened by"), false), (w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_WON", "Won"), true),
			(w.Text("WIKI_COL_WARSHIPS_SUNK", "Warships sunk"), true), (w.Text("WIKI_COL_CONVOY_SHIPS_LOST", "Convoy ships lost"), true) });
		foreach (var c in atSea)
		{
			int won1 = c.Battles.Count(b => wonBy(b) == 1), won2 = c.Battles.Count(b => wonBy(b) == 2);
			(int ships1, int ships2) = CWikiCampaignResult.ShipsLost(r, c, c.Battles);
			(int convoy1, int convoy2) = CWikiCampaignResult.ConvoyLost(r, c);
			table.Rows.Add((new List<List<CWikiRun>>
			{
				CWikiBattlesPage.CampaignLink(r, c), Plain(r.CampaignDates(c, cell: true)), FlagCell(r, r.CampCountries(c.Battles[0], 1).FirstOrDefault() ?? ""),
				Plain(CWikiWords.Figure(c.Battles.Count)), Plain($"{won1}–{won2}"), Plain($"{CWikiWords.Figure(ships1)}–{CWikiWords.Figure(ships2)}"),
				Plain($"{CWikiWords.Figure(convoy1)}–{CWikiWords.Figure(convoy2)}"),
			}, false));
		}
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_CAMPAIGNS_AT_SEA", "Won: the battles won by $A$, then by $B$. Warships sunk in its battles and convoy ships lost to the convoy attacks counted in it: those lost by $A$, then by $B$.",
			("A", sides.Text(1)), ("B", sides.Text(2))) });
	}

	/// <summary>The men each side of the war had in the field, all its land units wherever they stood, on the first of each month.</summary>
	private static void AddFielded(CWikiRecord r, CWikiPage page, int war, Dictionary<string, (int Side, List<(long From, long To)> Spans)> members,
		CWikiBelligerents sides, long from, long to, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable months = r.T("unit_month"), created = r.T("unit_created");
		var landUnit = new HashSet<int>();
		for (int row = 0; row < created.Count; row++)
		{
			if ((EUnitKind)created[row, CWikiRecord.C(created, "kind")] == EUnitKind.Division)
			{
				landUnit.Add(created[row, CWikiRecord.C(created, "unit")]);
			}
		}
		var fielded = new SortedDictionary<long, long[]>();
		for (int row = months.FirstAtOrAfter(from - 31 * 24); row < months.Count && months.Hours[row] <= to; row++)
		{
			long hour = months.Hours[row];
			string owner = r.Text(months[row, CWikiRecord.C(months, "owner")]);
			if (!landUnit.Contains(months[row, CWikiRecord.C(months, "unit")])
				|| !members.TryGetValue(owner, out var m) || !CWikiRecord.InWarAt(m.Spans, hour))
			{
				continue;
			}
			if (access is not null && !access.HasFullCountryAccess(owner) && hour > access.KnownUpToHour(owner))
			{
				continue;
			}
			// Its side as of the month's row: one that changed sides counts for each in its turn.
			int side = r.SideAt(war, owner, hour);
			long[] at = fielded.TryGetValue(hour, out var s) ? s : fielded[hour] = new long[2];
			at[(side == 0 ? m.Side : side) - 1] += months[row, CWikiRecord.C(months, "strength")] / 10;
		}
		if (fielded.Count < 2)
		{
			return;
		}
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN", "Men") };
		chart.Lines.Add((sides.Label(1), 0));
		chart.Lines.Add((sides.Label(2), 1));
		foreach ((long hour, long[] values) in fielded)
		{
			chart.Points.Add(((int)(hour / OpenHOI3.Sim.CGameState.HoursPerDay), values));
		}
		var stat = new CWikiSection(w.Text("WIKI_STAT_FIELDED_WAR", "Men under arms"));
		stat.Blocks.Add(new CWikiBlock { Chart = chart, Hint = w.Text("WIKI_NOTE_FIELDED_WAR", "On the first of each month, every division of each side's countries while at war, wherever it stood. Each campaign's page has the men in its own theatres.") });
		page.Statistics.Add(stat);
	}

	private static Dictionary<(string Country, int Side), CWikiLosses> WarLossesFiltered(CWikiRecord r, int war,
		Dictionary<string, (int Side, long Joined, long Left)> members, CWikiAccess access)
	{
		var by = new Dictionary<(string, int), CWikiLosses>();
		CWikiLosses At(string tag, int side) => by.TryGetValue((tag, side), out var l) ? l : by[(tag, side)] = new CWikiLosses();
		int SideAt(string tag, long hour) => members.ContainsKey(tag) ? r.SideAt(war, tag, hour) : 0;

		CPlaythroughTable units = r.T("battle_unit"), sunk = r.T("ship_sunk"), raids = r.T("convoy_raid");
		foreach (int n in r.EngagementsOfWar(war))
		{
			var e = r.Eng(n);
			int battle = r.BattleOf(n);
			bool fullBattle = access.BattleAccess(battle) == EWikiBattleAccess.Full;
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), n))
			{
				string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
				if (owner.Length == 0)
				{
					continue;
				}
				if (!fullBattle && !access.HasFullCountryAccess(owner) && (e.Ongoing || e.End > access.KnownUpToHour(owner)))
				{
					continue;
				}
				int side = SideAt(owner, e.Start);
				if (side == 0)
				{
					continue;
				}
				int u = units[row, CWikiRecord.C(units, "unit")];
				long lost = units[row, CWikiRecord.C(units, "strength_lost")];
				EUnitKind kind = r.UnitKind(u);
				if (kind == EUnitKind.Air)
				{
					At(owner, side).Air += lost;
				}
				else if (kind != EUnitKind.Navy)
				{
					At(owner, side).LandStrength += lost;
				}
			}
			foreach (var open in r.OpenLosses(n))
			{
				if (!access.HasFullCountryAccess(open.Owner))
				{
					continue;
				}
				int side = SideAt(open.Owner, e.Start);
				if (side == 0)
				{
					continue;
				}
				EUnitKind kind = r.UnitKind(open.Unit);
				if (kind == EUnitKind.Air)
				{
					At(open.Owner, side).Air += open.Lost;
				}
				else if (kind != EUnitKind.Navy)
				{
					At(open.Owner, side).LandStrength += open.Lost;
				}
			}
			foreach (int row in sunk.Where(CWikiRecord.C(sunk, "battle"), n))
			{
				int brigade = sunk[row, CWikiRecord.C(sunk, "brigade")];
				string owner = r.Text(sunk[row, CWikiRecord.C(sunk, "owner")]);
				if (owner.Length == 0 || r.IsConvoyShip(brigade) || r.ShipEnd(row) != EUnitRemoval.Sunk)
				{
					continue;
				}
				if (!access.HasFullCountryAccess(owner) && !access.IsShipKnown(brigade))
				{
					continue;
				}
				int side = SideAt(owner, sunk.Hours[row]);
				if (side != 0)
				{
					At(owner, side).Ships++;
				}
			}
		}
		foreach (int row in raids.Where(CWikiRecord.C(raids, "war"), war))
		{
			string convoy = r.Text(raids[row, CWikiRecord.C(raids, "convoy")]);
			string raider = r.Text(raids[row, CWikiRecord.C(raids, "raider")]);
			if (convoy.Length == 0)
			{
				continue;
			}
			if (!access.HasFullCountryAccess(convoy) && !access.HasFullCountryAccess(raider) && raids.Hours[row] > access.KnownUpToHour(convoy))
			{
				continue;
			}
			int side = SideAt(convoy, raids.Hours[row]);
			if (side != 0)
			{
				At(convoy, side).Convoy += raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
					+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
			}
		}
		return by;
	}

	private static void AddFilteredLossChart(CWikiRecord r, CWikiPage page, int war, CWikiBelligerents sides, long from, long to, CWikiAccess access)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit");
		var monthly = new SortedDictionary<int, long[]>();
		foreach (int n in r.EngagementsOfWar(war))
		{
			var e = r.Eng(n);
			if (e.Ongoing || e.Start < from || e.Start > to)
			{
				continue;
			}
			int battle = r.BattleOf(n);
			bool fullBattle = access.BattleAccess(battle) == EWikiBattleAccess.Full;
			var d = CWikiRecord.DateOf(e.End);
			int month = new OpenHOI3.Sim.CDate(d.Year, d.Month, 1).DayNumber;
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), n))
			{
				int u = units[row, CWikiRecord.C(units, "unit")];
				if (r.UnitKind(u) is EUnitKind.Air or EUnitKind.Navy)
				{
					continue;
				}
				string owner = r.Text(units[row, CWikiRecord.C(units, "owner")]);
				if (owner.Length == 0 || (!fullBattle && !access.HasFullCountryAccess(owner) && e.End > access.KnownUpToHour(owner)))
				{
					continue;
				}
				int side = r.SideAt(war, owner, e.Start);
				if (side is not (1 or 2))
				{
					continue;
				}
				long[] at = monthly.TryGetValue(month, out var v) ? v : monthly[month] = new long[2];
				at[side - 1] += units[row, CWikiRecord.C(units, "strength_lost")];
			}
		}
		if (monthly.Count < 2)
		{
			return;
		}
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_MEN", "Men") };
		chart.Lines.Add((sides.Label(1), 0));
		chart.Lines.Add((sides.Label(2), 1));
		foreach ((int day, long[] raw) in monthly)
		{
			chart.Points.Add((day, new[] { CWikiRecord.Men(raw[0]), CWikiRecord.Men(raw[1]) }));
		}
		var stat = new CWikiSection(w.Text("WIKI_STAT_LOSSES_MONTH", "Men lost a month"));
		stat.Blocks.Add(new CWikiBlock { Chart = chart, Hint = w.Text("WIKI_NOTE_MEN", "Men lost in land battles: a point of a brigade's strength is a hundred men, the game's own rule.") });
		page.Statistics.Add(stat);
	}

	/// <summary>
	/// The war on the convoys: its raids, the ships each side lost from its convoys, how often the escorts beat the raiders
	/// off, the deadliest raiders; and, returned for the statistics, each side's convoy ships lost month by month.
	/// </summary>
	private static CWikiSection? AddConvoys(CWikiRecord r, CWikiPage page, int war, Dictionary<string, (int Side, long Joined, long Left)> members,
		CWikiBelligerents sides, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable raids = r.T("convoy_raid");
		var rows = raids.Where(CWikiRecord.C(raids, "war"), war);
		if (access is not null)
		{
			rows = rows.Where(row =>
			{
				string convoy = r.Text(raids[row, CWikiRecord.C(raids, "convoy")]);
				string raider = r.Text(raids[row, CWikiRecord.C(raids, "raider")]);
				return access.HasFullCountryAccess(convoy) || access.HasFullCountryAccess(raider) || raids.Hours[row] <= access.KnownUpToHour(convoy);
			}).ToList();
		}
		if (rows.Count == 0)
		{
			return null;
		}
		int Lost(int row) => raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
			+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")];
		// The convoy's owner's side at the raid's hour.
		int SideOf(int row) => members.ContainsKey(r.Text(raids[row, CWikiRecord.C(raids, "convoy")])) ? r.SideAt(war, r.Text(raids[row, CWikiRecord.C(raids, "convoy")]), raids.Hours[row]) : 0;
		int lost1 = rows.Where(row => SideOf(row) == 1).Sum(Lost), lost2 = rows.Where(row => SideOf(row) == 2).Sum(Lost);
		int beaten = rows.Count(row => raids[row, CWikiRecord.C(raids, "beaten_off")] == 1);
		var section = new CWikiSection(w.Text("WIKI_SECTION_CONVOYS", "War on the convoys"));
		section.Text(Join(
			w.Runs("WIKI_CONVOYS_LEAD", "Raiders struck at convoys $N$; $A$ lost $L1$ from its convoys and $B$ $L2$. ",
				("N", Plain(w.Times(rows.Count))), ("A", sides.Name(1)), ("L1", Plain(w.Counted(lost1, "WIKI_N_SHIPS", "ship", "ships", none: true))),
				("B", sides.Name(2)), ("L2", Plain(w.Counted(lost2, "WIKI_N_SHIPS", "ship", "ships", none: true)))),
			Plain(beaten == 0 ? w.Text("WIKI_CONVOYS_NEVER_BEATEN", "The escorts never beat them off.")
				: w.Text("WIKI_CONVOYS_BEATEN", "The escorts beat them off $N$.", ("N", w.Times(beaten))))));
		var raiders = rows.GroupBy(row => raids[row, CWikiRecord.C(raids, "unit")])
			.Where(g => access is null || access.IsUnitKnown(g.Key))
			.Select(g => (Unit: g.Key, Raids: g.Count(), Sunk: g.Sum(Lost),
				Country: r.Text(raids[g.First(), CWikiRecord.C(raids, "raider")]))).Where(x => x.Sunk > 0).OrderByDescending(x => x.Sunk).Take(8).ToList();
		if (raiders.Count > 0)
		{
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_RAIDER", "Raider"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_RAIDS", "Raids"), true), (w.Text("WIKI_COL_CONVOY_SHIPS_SUNK", "Convoy ships sunk"), true) });
			foreach (var x in raiders)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Unit(r, x.Unit), FlagCell(r, x.Country), Plain(CWikiWords.Figure(x.Raids)), Plain(CWikiWords.Figure(x.Sunk)) }, false));
			}
			section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_DEADLIEST_RAIDERS", "The deadliest raiders"), Table = table });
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
			var d = CWikiRecord.DateOf(raids.Hours[row]);
			int month = new OpenHOI3.Sim.CDate(d.Year, d.Month, 1).DayNumber;
			long[] at = monthly.TryGetValue(month, out var v) ? v : monthly[month] = new long[2];
			at[side - 1] += Lost(row);
		}
		if (monthly.Count <= 1)
		{
			return null;
		}
		var chart = new CWikiChart { Unit = w.Text("WIKI_CHART_SHIPS", "Ships") };
		chart.Lines.Add((sides.Label(1), 0));
		chart.Lines.Add((sides.Label(2), 1));
		foreach ((int day, long[] values) in monthly)
		{
			chart.Points.Add((day, values));
		}
		var stat = new CWikiSection(w.Text("WIKI_STAT_CONVOY_LOSSES", "Convoy ships lost"));
		stat.Blocks.Add(new CWikiBlock { Chart = chart, Hint = w.Text("WIKI_NOTE_CONVOYS", "Escorts and transports lost to raids, by the month they were lost in.") });
		return stat;
	}

	/// <summary>How many lines of territorial changes the infobox gives before "+N more".</summary>
	private const int InfoboxChanges = 3;

	/// <summary>
	/// The infobox's result, where the record tells one - how the war ended (a peace named after the capital of the country
	/// that gained most by it, or a white peace; a capitulation; an annexation; a puppet made; an event), else a side's
	/// leading country annexed while it was fought - with the other countries of it annexed, a line each; then its
	/// territorial changes, who gained how many provinces from whom (<see cref="CWikiSettlement"/>).
	/// <paramref name="end"/> is -1 for a war going on.
	/// </summary>
	private static void AddResult(CWikiRecord r, CWikiPage page, int war, Dictionary<string, (int Side, long Joined, long Left)> members,
		string lead1, string lead2, long from, long end, string annexedLead)
	{
		CWikiWords w = r.Words;
		CWikiSettlement.CEnding? ending = end >= 0 ? CWikiSettlement.Ending(r, war) : null;
		List<CWikiSettlement.CChange> changes = CWikiSettlement.Changes(r, war, members, from, end);
		var lines = new List<List<CWikiRun>>();
		if (ending is not null && ResultOf(r, war, ending, changes) is { } result)
		{
			lines.Add(result);
		}
		else if (annexedLead.Length > 0)
		{
			// "Finnish defeat"; where both are "Spanish", a civil war's, the victor by name.
			string winner = annexedLead == lead1 ? lead2 : lead1;
			lines.Add(r.Adjective(annexedLead) != r.Adjective(winner)
				? w.Runs("WIKI_WAR_RESULT_ANNEXED", "$ADJ$ defeat; $C$ annexed", ("ADJ", Plain(r.Adjective(annexedLead))), ("C", Named(r, annexedLead, flag: true)))
				: w.Runs("WIKI_WAR_RESULT_VICTORY_ANNEXED", "Victory of $W$; $C$ annexed", ("W", Named(r, winner, flag: true)), ("C", Named(r, annexedLead, flag: true))));
		}
		if (end >= 0)
		{
			// The others of it annexed while it was fought: "Poland annexed by Germany".
			string told = ending?.How == OpenHOI3.Sim.Playthrough.ESettlement.Annexation ? ending.Country : annexedLead;
			foreach (var (_, country, by) in Annexations(r, members, from, end).Where(a => a.Country != told).Take(InfoboxChanges))
			{
				lines.Add(w.Runs("WIKI_WAR_RESULT_ALSO_ANNEXED", "$C$ annexed by $BY$", ("C", Named(r, country, true, true)), ("BY", Named(r, by))));
			}
		}
		// A government sent into exile by a war goal enforced, and still in exile as the war ended: "Government of Poland in exile".
		bool StillExiled(string tag) => CWikiPacts.Exiles(r, tag).Where(x => x.Hour <= end).Select(x => x.Entered).DefaultIfEmpty(false).Last();
		foreach (string exiled in CWikiPacts.Goals(r, war).Where(g => g.Exiled && end >= 0).Select(g => g.Country).Distinct().Where(StillExiled).Take(InfoboxChanges))
		{
			lines.Add(w.Runs("WIKI_WAR_RESULT_EXILED", "Government of $C$ in exile", ("C", Named(r, exiled, flag: true))));
		}
		if (lines.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RESULT", "Result"),
				Value = lines.Select((l, i) => i == 0 ? l : Join(Plain("\n"), l)).SelectMany(x => x).ToList() });
		}
		var pairs = changes.GroupBy(c => (c.To, c.From)).OrderByDescending(g => g.Count()).ThenBy(g => g.Min(c => c.Hour)).ToList();
		if (pairs.Count == 0)
		{
			return;
		}
		var gained = pairs.Take(InfoboxChanges).Select(g => w.Runs(end < 0 ? "WIKI_WAR_HAS_GAINED_FROM" : "WIKI_WAR_GAINED_FROM",
			end < 0 ? "$C$ has gained $N$ from $L$" : "$C$ gained $N$ from $L$",
			("C", Named(r, g.Key.To, true, true)), ("N", Plain(w.Counted(g.Count(), "WIKI_N_PROVINCES", "province", "provinces"))), ("L", Named(r, g.Key.From)))).ToList();
		if (pairs.Count > InfoboxChanges)
		{
			gained.Add(Plain(w.Text("WIKI_N_MORE", "+$N$ more", ("N", CWikiWords.Figure(pairs.Count - InfoboxChanges)))));
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TERRITORY", "Territorial changes"),
			Value = gained.Select((l, i) => i == 0 ? l : Join(Plain("\n"), l)).SelectMany(x => x).ToList() });
	}

	/// <summary>
	/// A war's end in the infobox's words: "Peace of Moscow" - the capital of the country that gained most as it ended - or
	/// "White peace" where nothing changed hands; "Finnish capitulation"; "Polish defeat; Poland annexed by Germany"; "Czech
	/// defeat; Czechoslovakia made a puppet of Germany"; "Ended by an event", "Chinese surrender; ended by an event" where
	/// the country whose leaving ended it surrendered that day. Null where the record does not say how.
	/// </summary>
	private static List<CWikiRun>? ResultOf(CWikiRecord r, int war, CWikiSettlement.CEnding ending, List<CWikiSettlement.CChange> changes)
	{
		CWikiWords w = r.Words;
		// Where both are "Spanish", a civil war's, by name: "Victory of Nationalist Spain; Republican Spain annexed".
		bool sameAdjective = r.Adjective(ending.Country) == r.Adjective(ending.By);
		if (sameAdjective && ending.How is OpenHOI3.Sim.Playthrough.ESettlement.Annexation or OpenHOI3.Sim.Playthrough.ESettlement.Puppet)
		{
			return ending.How == OpenHOI3.Sim.Playthrough.ESettlement.Annexation
				? w.Runs("WIKI_WAR_RESULT_VICTORY_ANNEXED", "Victory of $W$; $C$ annexed", ("W", Named(r, ending.By, flag: true)), ("C", Named(r, ending.Country, flag: true)))
				: w.Runs("WIKI_WAR_RESULT_VICTORY_PUPPET", "Victory of $W$; $C$ made a puppet", ("W", Named(r, ending.By, flag: true)), ("C", Named(r, ending.Country, flag: true)));
		}
		List<CWikiRun> Defeat() => Plain(w.Text("WIKI_WAR_RESULT_DEFEAT", "$ADJ$ defeat", ("ADJ", r.Adjective(ending.Country))));
		switch (ending.How)
		{
			case OpenHOI3.Sim.Playthrough.ESettlement.Peace:
				string gainer = PeaceGainer(changes, ending);
				int capital = gainer.Length > 0 && r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(gainer)) is { } won ? won.Capital : 0;
				return gainer.Length == 0 ? Plain(w.Text("WIKI_WAR_RESULT_WHITE_PEACE", "White peace"))
					: capital > 0 ? w.Runs("WIKI_WAR_RESULT_PEACE_OF", "Peace of $P$", ("P", Province(r, capital)))
					: Plain(w.Text("WIKI_WAR_RESULT_PEACE", "Peace"));
			case OpenHOI3.Sim.Playthrough.ESettlement.Capitulation:
				return sameAdjective ? Join(Plain(w.Text("WIKI_WAR_RESULT_CAPITULATION_OF", "Capitulation of ")), Named(r, ending.Country, flag: true))
					: Plain(w.Text("WIKI_WAR_RESULT_CAPITULATION", "$ADJ$ capitulation", ("ADJ", r.Adjective(ending.Country))));
			case OpenHOI3.Sim.Playthrough.ESettlement.Annexation:
				return Join(Defeat(), w.Runs("WIKI_WAR_RESULT_ANNEXED_BY", "; $C$ annexed by $BY$", ("C", Named(r, ending.Country, flag: true)), ("BY", Named(r, ending.By))));
			case OpenHOI3.Sim.Playthrough.ESettlement.Puppet:
				return Join(Defeat(), w.Runs("WIKI_WAR_RESULT_PUPPET", "; $C$ made a puppet of $BY$", ("C", Named(r, ending.Country, flag: true)), ("BY", Named(r, ending.By))));
			case OpenHOI3.Sim.Playthrough.ESettlement.Script:
				// An event answering a surrender that day: "Chinese surrender; ended by an event"; the event, or the decision,
				// named where the record tells which it was (ScriptOf).
				List<CWikiRun>? script = ScriptOf(r, ending.Hour, ending.Country, ending.By);
				bool surrendered = CWikiSettlement.Surrenders(r, war).Any(s => s.Country == ending.Country && s.Hour > ending.Hour - OpenHOI3.Sim.CGameState.HoursPerDay);
				if (script is not null)
				{
					return surrendered
						? (sameAdjective ? w.Runs("WIKI_WAR_RESULT_SURRENDER_OF_BY", "Surrender of $C$; ended by $E$", ("C", Plain(r.Country(ending.Country))), ("E", script))
							: w.Runs("WIKI_WAR_RESULT_SURRENDER_BY", "$ADJ$ surrender; ended by $E$", ("ADJ", Plain(r.Adjective(ending.Country))), ("E", script)))
						: w.Runs("WIKI_WAR_RESULT_BY", "Ended by $E$", ("E", script));
				}
				return surrendered
					? Plain(sameAdjective ? w.Text("WIKI_WAR_RESULT_SURRENDER_OF_EVENT", "Surrender of $C$; ended by an event", ("C", r.Country(ending.Country)))
						: w.Text("WIKI_WAR_RESULT_SURRENDER_EVENT", "$ADJ$ surrender; ended by an event", ("ADJ", r.Adjective(ending.Country))))
					: Plain(w.Text("WIKI_WAR_RESULT_EVENT", "Ended by an event"));
			default:
				return null;
		}
	}

	/// <summary>Of a peace's two parties, the one that gained most provinces as the war ended; none where nothing changed hands.</summary>
	private static string PeaceGainer(List<CWikiSettlement.CChange> changes, CWikiSettlement.CEnding ending) => changes
		.Where(c => c.AtEnd && c.How == OpenHOI3.Sim.Playthrough.ESettlement.Peace).GroupBy(c => c.To)
		.OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "";

	/// <summary>The countries of a war annexed by another of it while it was fought, in order: when, which, by whom.</summary>
	private static List<(long Hour, string Country, string By)> Annexations(CWikiRecord r, Dictionary<string, (int Side, long Joined, long Left)> members, long from, long end)
	{
		CPlaythroughTable annexed = r.T("annexed");
		var found = new List<(long, string, string)>();
		long to = end < 0 ? long.MaxValue : end + OpenHOI3.Sim.CGameState.HoursPerDay;
		for (int row = annexed.FirstAtOrAfter(from); row < annexed.Count && annexed.Hours[row] <= to; row++)
		{
			string country = r.Text(annexed[row, CWikiRecord.C(annexed, "country")]), by = r.Text(annexed[row, CWikiRecord.C(annexed, "by")]);
			if (members.TryGetValue(country, out var m) && members.ContainsKey(by) && (m.Joined < 0 || annexed.Hours[row] >= m.Joined))
			{
				found.Add((annexed.Hours[row], country, by));
			}
		}
		return found;
	}

	/// <summary>
	/// The war's aftermath: how it ended, in a sentence; how much land changed owner between its countries while it was fought
	/// and as it ended; a timeline of its settling - surrenders with the share of victory points occupied, peaces, annexations,
	/// puppets made, countries released, a country leaving by an event; and a table of what each country gained and lost,
	/// with the most valuable province of each by victory points. Nothing where there is nothing to tell.
	/// </summary>
	private static void AddAftermath(CWikiRecord r, CWikiPage page, int war, Dictionary<string, (int Side, long Joined, long Left)> members,
		string lead1, string lead2, long from, long end)
	{
		CWikiWords w = r.Words;
		CWikiSettlement.CEnding? ending = end >= 0 ? CWikiSettlement.Ending(r, war) : null;
		List<CWikiSettlement.CChange> changes = CWikiSettlement.Changes(r, war, members, from, end);
		var section = new CWikiSection(w.Text("WIKI_SECTION_AFTERMATH", "Aftermath"));

		// How it ended, and the land.
		var told = new List<List<CWikiRun>>();
		if (ending is not null && EndingSentence(r, ending, changes, lead1, lead2) is { } ended)
		{
			told.Add(ended);
		}
		int during = changes.Count(c => !c.AtEnd), atEnd = changes.Count(c => c.AtEnd);
		string Provinces(int n) => w.Counted(n, "WIKI_N_PROVINCES", "province", "provinces");
		if (end < 0 && during > 0)
		{
			told.Add(Plain(during == 1
				? w.Text("WIKI_AFTERMATH_LAND_GOING_ONE", "Since it began, one province has changed owner between its countries.")
				: w.Text("WIKI_AFTERMATH_LAND_GOING", "Since it began, $N$ have changed owner between its countries.", ("N", Provinces(during)))));
		}
		else if (during > 0 && atEnd > 0)
		{
			told.Add(Plain(w.Text("WIKI_AFTERMATH_LAND_BOTH", "While it was fought $N$ changed owner between its countries, and $M$ more as it ended.",
				("N", Provinces(during)), ("M", w.Count(atEnd)))));
		}
		else if (during > 0)
		{
			told.Add(Plain(w.Text("WIKI_AFTERMATH_LAND_DURING", "While it was fought $N$ changed owner between its countries.", ("N", Provinces(during)))));
		}
		else if (atEnd > 0)
		{
			told.Add(Plain(w.Text("WIKI_AFTERMATH_LAND_END", "As it ended, $N$ changed owner.", ("N", Provinces(atEnd)))));
		}
		if (told.Count > 0)
		{
			section.Text(told.Select((t, i) => i == 0 ? t : Join(Plain(" "), t)).SelectMany(x => x).ToList());
		}

		// Its settling, step by step.
		var entries = new List<(long Hour, List<CWikiRun> Runs)>();
		var surrenders = CWikiSettlement.Surrenders(r, war);
		foreach (var (hour, country, to, occupied) in surrenders)
		{
			// The share occupied where there was any: a country holding no land surrenders whatever its share.
			entries.Add((hour, occupied >= 10
				? w.Runs("WIKI_AFTERMATH_SURRENDERED", "$C$ surrendered to $BY$, $P$% of its victory points occupied",
					("C", Named(r, country, true, true)), ("BY", Named(r, to, flag: true)), ("P", Plain((occupied / 10).ToString())))
				: w.Runs("WIKI_AFTERMATH_SURRENDERED_PLAIN", "$C$ surrendered to $BY$", ("C", Named(r, country, true, true)), ("BY", Named(r, to, flag: true)))));
		}
		// The war goals enforced at each capitulation, and what each did: an annexation or a puppet made by one is its entry.
		var goals = CWikiPacts.Goals(r, war);
		foreach (CWikiPacts.CGoal goal in goals)
		{
			entries.Add((goal.Hour, CWikiPacts.GoalSentence(r, goal, period: false, (tag, first) => Named(r, tag, first, true))));
		}
		foreach (var (hour, country, by) in Annexations(r, members, from, end).Where(a => !goals.Any(g => g.Annexed && g.Country == a.Country && g.Hour == a.Hour)))
		{
			entries.Add((hour, w.Runs("WIKI_COURSE_ANNEXED", "$C$ was annexed by $BY$", ("C", Named(r, country, true, true)), ("BY", Named(r, by, flag: true)))));
		}
		static long Day(long hour) => hour / OpenHOI3.Sim.CGameState.HoursPerDay;
		// Each peace accepted, by who offered it: what the record tells of it in place of each side's leaving.
		var peaces = CWikiPacts.Peaces(r, war);
		foreach (var (hour, actor, recipient, provinces) in peaces)
		{
			entries.Add((hour, provinces > 0
				? w.Runs("WIKI_AFTERMATH_PEACE_OFFERED", "$A$ offered peace and $B$ accepted it, and $N$ changed owner",
					("A", Named(r, actor, true, true)), ("B", Named(r, recipient, flag: true)), ("N", Plain(w.Counted(provinces, "WIKI_N_PROVINCES", "province", "provinces"))))
				: w.Runs("WIKI_AFTERMATH_PEACE_OFFERED_WHITE", "$A$ offered peace and $B$ accepted it, and no land changed hands",
					("A", Named(r, actor, true, true)), ("B", Named(r, recipient, flag: true)))));
		}
		foreach (var step in CWikiSettlement.Steps(r, war).GroupBy(s => (Day(s.Hour), s.How, s.By)))
		{
			List<CWikiRun> who = List(w, step.Select(s => s.Country).Distinct().Select((t, i) => Named(r, t, i == 0, true)));
			long hour = step.First().Hour;
			switch (step.Key.How)
			{
				// A peace the record tells by who offered it is that entry.
				case OpenHOI3.Sim.Playthrough.ESettlement.Peace when peaces.Any(p => p.Hour == hour):
					break;
				case OpenHOI3.Sim.Playthrough.ESettlement.Peace:
					entries.Add((hour, step.Key.By.Length > 0
						? w.Runs("WIKI_AFTERMATH_PEACE", "$C$ made peace with $BY$", ("C", who), ("BY", Named(r, step.Key.By, flag: true)))
						: w.Runs("WIKI_AFTERMATH_PEACE_ALONE", "$C$ made peace", ("C", who))));
					break;
				// A capitulation of a country that surrendered that day is its surrender's entry.
				case OpenHOI3.Sim.Playthrough.ESettlement.Capitulation when !step.All(s => surrenders.Any(x => x.Country == s.Country && Day(x.Hour) == Day(s.Hour))):
					entries.Add((hour, w.Runs("WIKI_AFTERMATH_CAPITULATED", "$C$ capitulated to $BY$", ("C", who), ("BY", Named(r, step.Key.By, flag: true)))));
					break;
				case OpenHOI3.Sim.Playthrough.ESettlement.Puppet when step.All(s => goals.Any(g => g.Puppet && g.Country == s.Country && g.Hour == s.Hour)):
					break;
				case OpenHOI3.Sim.Playthrough.ESettlement.Puppet:
					entries.Add((hour, w.Runs("WIKI_AFTERMATH_PUPPET", "$C$ was made a puppet of $BY$", ("C", who), ("BY", Named(r, step.Key.By, flag: true)))));
					break;
				case OpenHOI3.Sim.Playthrough.ESettlement.Script:
					entries.Add((hour, ScriptOf(r, hour, step.First().Country, step.Key.By) is { } script
						? w.Runs("WIKI_AFTERMATH_BY", "$C$ left the war by $E$", ("C", who), ("E", script))
						: w.Runs("WIKI_AFTERMATH_BY_EVENT", "$C$ left the war by an event", ("C", who))));
					break;
			}
		}
		foreach (var released in changes.Where(c => c.How == OpenHOI3.Sim.Playthrough.ESettlement.Release).GroupBy(c => (c.To, c.From)))
		{
			entries.Add((released.Min(c => c.Hour), w.Runs("WIKI_AFTERMATH_RELEASED", "$C$ was released from $FROM$ with $N$",
				("C", Named(r, released.Key.To, true, true)), ("FROM", Named(r, released.Key.From, flag: true)),
				("N", Plain(w.Counted(released.Count(), "WIKI_N_PROVINCES", "province", "provinces"))))));
		}
		if (entries.Count > 0)
		{
			var timeline = new CWikiTimeline { Cap = 10 };
			timeline.Entries.AddRange(entries.OrderBy(e => e.Hour).Select(e => new CWikiEntry(w.ShortDate(e.Hour), e.Runs)));
			section.Blocks.Add(new CWikiBlock { Timeline = timeline });
		}
		// A capitulation before the record kept war goals: what they gave is not known, and said so.
		long kept = CWikiPacts.RecordedSince(r);
		// A capitulation follows each surrender; one told without it (a script's surrender mode) is a leaving by capitulation.
		var capitulations = surrenders.Select(s => s.Hour)
			.Concat(CWikiSettlement.Steps(r, war).Where(s => s.How == OpenHOI3.Sim.Playthrough.ESettlement.Capitulation).Select(s => s.Hour)).ToList();
		if (capitulations.Count > 0 && (kept < 0 || capitulations.Min() < kept))
		{
			section.Text(new List<CWikiRun> { new(w.Text("WIKI_AFTERMATH_GOALS_NOT_RECORDED",
				"Which war goals were enforced at its capitulations is not recorded: the record did not keep them then."), Muted: true) });
		}

		// What each country gained and lost.
		var countries = changes.Select(c => c.To).Concat(changes.Select(c => c.From)).Distinct()
			.Select(t => (Tag: t, Gained: changes.Where(c => c.To == t).Select(c => c.Province).ToList(), Lost: changes.Where(c => c.From == t).Select(c => c.Province).ToList()))
			.OrderByDescending(x => x.Gained.Count).ThenByDescending(x => x.Lost.Count).ThenBy(x => x.Tag, StringComparer.Ordinal).ToList();
		if (countries.Count > 0)
		{
			var table = new CWikiTable { Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_GAINED", "Gained"), true),
				(w.Text("WIKI_COL_LOST", "Lost"), true), (w.Text("WIKI_COL_MOST_VALUABLE_GAINED", "Most valuable gained"), false),
				(w.Text("WIKI_COL_MOST_VALUABLE_LOST", "Most valuable lost"), false) });
			List<CWikiRun> Figure(int n) => Plain(n == 0 ? "–" : CWikiWords.Figure(n));
			List<CWikiRun> Valuable(List<int> provinces) => CWikiSettlement.MostValuable(r, provinces) is int p and > 0 ? Province(r, p) : Plain("–");
			foreach (var x in countries)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Country(r, x.Tag), Figure(x.Gained.Count), Figure(x.Lost.Count), Valuable(x.Gained), Valuable(x.Lost) }, false));
			}
			section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_TERRITORIAL_CHANGES", "Territorial changes"), Table = table,
				Hint = w.Text("WIKI_NOTE_TERRITORIAL_CHANGES", "Provinces that changed owner between the war's countries, or went to a country released, while it was fought and as it ended - each counted once, by its owner before and after; the most valuable by victory points.") });
		}
		if (section.Blocks.Count > 0)
		{
			page.Sections.Add(section);
		}
	}

	/// <summary>
	/// The event or decision a country's leaving of a war by a script's effect was the work of, as "the event X" or "the
	/// decision Y", linked where it has a page. Of the events fired or answered in that very hour, and the decisions taken
	/// then, those whose effects that ran then, at any depth, can leave a war: <c>end_war</c>, which names the other party,
	/// or <c>leave_faction</c>, which names none. An event's are its immediate ones in the hour it fired and the option
	/// chosen in the hour it was answered; where the record holds no answer to one fired that hour, every option must
	/// hold it, for which was chosen is not known. First those of the leaving country or its other party; where the
	/// leaving named no other party - a faction left - and none of theirs did it, any country's that leaves a faction (an
	/// event of Germany's making every country leave the Axis). Null where the record names none, or more than one: the
	/// event that ended it is not guessed at.
	/// </summary>
	internal static List<CWikiRun>? ScriptOf(CWikiRecord r, long hour, string country, string by) =>
		CWikiScriptCause.Of(r, hour, country, by, LeavingWar, by.Length == 0 ? LeavingFaction : null);

	/// <summary>The effects that leave a war: <c>end_war</c>, which names the other party, and <c>leave_faction</c>.</summary>
	private static readonly string[] LeavingWar = { "end_war", "leave_faction" };

	/// <summary>The effect that leaves a war naming no other party, looked for in any country's scripts.</summary>
	private static readonly string[] LeavingFaction = { "leave_faction" };

	/// <summary>
	/// How the war ended, a sentence: "The war ended on 6 October 1939, when Poland was annexed by Germany." Null where the
	/// record does not say how.
	/// </summary>
	private static List<CWikiRun>? EndingSentence(CWikiRecord r, CWikiSettlement.CEnding ending, List<CWikiSettlement.CChange> changes, string lead1, string lead2)
	{
		CWikiWords w = r.Words;
		var date = ("DATE", Plain(w.Date(ending.Hour)));
		var country = ("C", Named(r, ending.Country));
		var by = ("BY", Named(r, ending.By));
		switch (ending.How)
		{
			case OpenHOI3.Sim.Playthrough.ESettlement.Peace:
				string gainer = PeaceGainer(changes, ending);
				int capital = gainer.Length > 0 && r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(gainer)) is { } won ? won.Capital : 0;
				return gainer.Length == 0
					? w.Runs("WIKI_WAR_ENDED_WHITE_PEACE", "The war ended on $DATE$ in a white peace between $A$ and $B$, nothing changing hands.",
						date, ("A", Named(r, lead1)), ("B", Named(r, lead2)))
					: capital > 0
					? w.Runs("WIKI_WAR_ENDED_PEACE_OF", "The war ended on $DATE$ with the Peace of $P$ between $A$ and $B$.",
						date, ("P", Province(r, capital)), ("A", Named(r, lead1)), ("B", Named(r, lead2)))
					: w.Runs("WIKI_WAR_ENDED_PEACE", "The war ended on $DATE$ with a peace between $A$ and $B$.", date, ("A", Named(r, lead1)), ("B", Named(r, lead2)));
			case OpenHOI3.Sim.Playthrough.ESettlement.Capitulation:
				return w.Runs("WIKI_WAR_ENDED_CAPITULATION", "The war ended on $DATE$, when $C$ capitulated to $BY$.", date, country, by);
			case OpenHOI3.Sim.Playthrough.ESettlement.Annexation:
				return w.Runs("WIKI_WAR_ENDED_ANNEXATION", "The war ended on $DATE$, when $C$ was annexed by $BY$.", date, country, by);
			case OpenHOI3.Sim.Playthrough.ESettlement.Puppet:
				return w.Runs("WIKI_WAR_ENDED_PUPPET", "The war ended on $DATE$, when $C$ was made a puppet of $BY$.", date, country, by);
			case OpenHOI3.Sim.Playthrough.ESettlement.Script:
				return ScriptOf(r, ending.Hour, ending.Country, ending.By) is { } script
					? w.Runs("WIKI_WAR_ENDED_BY", "The war ended on $DATE$, brought to an end by $E$.", date, ("E", script))
					: w.Runs("WIKI_WAR_ENDED_EVENT", "The war ended on $DATE$, brought to an end by an event.", date);
			default:
				return null;
		}
	}
	/// <summary>
	/// The leaders of a side's highest headquarters while the war was fought (<c>docs/mechanics/wiki.md</c>, section 4, the
	/// war page): of its theatres where its countries had any, else of its army groups, then its armies, then its corps -
	/// a headquarters the side's by the country that raised it. Its leading country's first, then its allies' in the order
	/// they joined; of a country, the highest rank first, then who held such a command longest between
	/// <paramref name="from"/> and <paramref name="to"/>. None where the record saw no headquarters led.
	/// </summary>
	public static List<int> HeadquartersLeaders(CWikiRecord r, IReadOnlyDictionary<string, (int Side, long Joined, long Left)> members, int side, string lead,
		long from, long to, int war)
	{
		// A headquarters counts for the side only while the country that raised it was on it (CWikiRecord.SideSpans): one
		// that changed sides is of each in its turn.
		var on = r.SideSpans(war);
		bool OnSide(string owner) => on.TryGetValue(owner, out var spans) && spans.Any(s => s.Side == side);
		long Within(string owner, long start, long end)
		{
			if (!on.TryGetValue(owner, out var spans))
			{
				return Math.Max(0, end - start);
			}
			long sum = 0;
			foreach ((long a, long b, int s) in spans)
			{
				if (s == side)
				{
					sum += Math.Max(0, Math.Min(end, b < 0 ? end : b) - Math.Max(start, a));
				}
			}
			return sum;
		}
		long Joined(string owner) => on.TryGetValue(owner, out var list) && list.FindIndex(s => s.Side == side) is >= 0 and int i ? list[i].From
			: members.TryGetValue(owner, out var m) ? m.Joined : long.MaxValue;
		CPlaythroughTable created = r.T("unit_created"), given = r.T("unit_leader"), removed = r.T("unit_removed");
		var kinds = new Dictionary<int, EUnitKind>();
		var raisedBy = new Dictionary<int, string>();
		// The columns found once, not for each of millions of rows.
		int createdKind = CWikiRecord.C(created, "kind"), createdOwner = CWikiRecord.C(created, "owner"), createdUnit = CWikiRecord.C(created, "unit");
		int removedUnit = CWikiRecord.C(removed, "unit"), givenUnit = CWikiRecord.C(given, "unit"), givenTo = CWikiRecord.C(given, "to");
		for (int row = 0; row < created.Count; row++)
		{
			var kind = (EUnitKind)created[row, createdKind];
			if (kind > EUnitKind.Corps)
			{
				continue;
			}
			string owner = r.Text(created[row, createdOwner]);
			if (OnSide(owner) && kinds.TryAdd(created[row, createdUnit], kind))
			{
				raisedBy[created[row, createdUnit]] = owner;
			}
		}
		var gone = new Dictionary<int, long>();
		for (int row = 0; row < removed.Count; row++)
		{
			gone.TryAdd(removed[row, removedUnit], removed.Hours[row]);
		}
		// Each leader's hours at the head of a headquarters of each kind, within the war.
		var held = new Dictionary<(int Leader, EUnitKind Kind), long>();
		var serving = new Dictionary<int, string>();
		var since = new Dictionary<int, (int Leader, long Hour)>();
		void Close(int unit, long hour)
		{
			if (since.Remove(unit, out var was) && was.Leader != 0)
			{
				long hours = Within(raisedBy[unit], Math.Max(was.Hour, from), Math.Min(hour, to));
				if (hours > 0)
				{
					held[(was.Leader, kinds[unit])] = held.GetValueOrDefault((was.Leader, kinds[unit])) + hours;
					serving.TryAdd(was.Leader, raisedBy[unit]);
				}
			}
		}
		for (int row = 0; row < given.Count && given.Hours[row] <= to; row++)
		{
			int unit = given[row, givenUnit];
			if (kinds.ContainsKey(unit))
			{
				Close(unit, given.Hours[row]);
				since[unit] = (given[row, givenTo], given.Hours[row]);
			}
		}
		foreach (int unit in since.Keys.ToList())
		{
			Close(unit, gone.TryGetValue(unit, out long end) ? end : to);
		}
		foreach (EUnitKind kind in new[] { EUnitKind.Theatre, EUnitKind.ArmyGroup, EUnitKind.Army, EUnitKind.Corps })
		{
			var leaders = held.Where(h => h.Key.Kind == kind && r.State.Leaders.ContainsKey(h.Key.Leader)).ToList();
			if (leaders.Count > 0)
			{
				int Order(int leader) => serving[leader] == lead ? -1 : members.ContainsKey(serving[leader]) ? 0 : 1;
				return leaders.OrderBy(h => Order(h.Key.Leader)).ThenBy(h => Joined(serving[h.Key.Leader])).ThenBy(h => serving[h.Key.Leader], StringComparer.Ordinal)
					.ThenByDescending(h => r.State.Leaders[h.Key.Leader].Rank).ThenByDescending(h => h.Value).ThenBy(h => h.Key.Leader)
					.Select(h => h.Key.Leader).ToList();
			}
		}
		return new List<int>();
	}

	/// <summary>How many of each side's air force commanders the "Commanders" section lists apart, under "In the air".</summary>
	public const int AirCommanders = 3;

	/// <summary>How many pairs of belligerents the war's "See also" leads to.</summary>
	public const int PairsSeen = 5;

	/// <summary>
	/// The war's "See also": the lists of battles between the pairs of belligerents of opposing sides that met most often
	/// in its battles - its side 1's country named first - up to <see cref="PairsSeen"/>, the most first. A pair is counted
	/// as a country's list of battles counts it (<see cref="CWikiRivals"/>): the two in opposing camps of one battle, a
	/// battle of coalitions counting for each pair. Each list holds all of the two's battles, not this war's alone, so the
	/// section names no figure.
	/// </summary>
	private static void AddSeeAlso(CWikiRecord r, CWikiPage page, int war, List<int> battles, Dictionary<string, (int Side, long Joined, long Left)> members)
	{
		var met = new Dictionary<(string One, string Other), int>();
		foreach (int battle in battles)
		{
			List<string> one = r.CampCountries(battle, 1), two = r.CampCountries(battle, 2);
			long began = r.Eng(battle).Start;
			foreach (string x in one.Where(t => !two.Contains(t)))
			{
				foreach (string y in two.Where(t => !one.Contains(t)))
				{
					// Each on its side as the battle began.
					int sx = members.ContainsKey(x) ? r.SideAt(war, x, began) : 0, sy = members.ContainsKey(y) ? r.SideAt(war, y, began) : 0;
					if (sx == 0 || sy == 0 || sx == sy)
					{
						continue;
					}
					var pair = sx == 1 ? (x, y) : (y, x);
					met[pair] = met.GetValueOrDefault(pair) + 1;
				}
			}
		}
		if (met.Count == 0)
		{
			return;
		}
		var see = new CWikiList();
		foreach (var pair in met.OrderByDescending(p => p.Value).ThenBy(p => p.Key.One, StringComparer.Ordinal).ThenBy(p => p.Key.Other, StringComparer.Ordinal).Take(PairsSeen))
		{
			see.Items.Add(new List<CWikiRun> { new(CWikiVersusPage.Title(r, 'C', pair.Key.One, pair.Key.Other), CWikiVersusPage.Address('C', pair.Key.One, pair.Key.Other)) });
		}
		var section = new CWikiSection(r.Words.Text("WIKI_SECTION_SEE_ALSO", "See also"));
		section.Blocks.Add(new CWikiBlock { List = see });
		page.Sections.Add(section);
	}

	/// <summary>
	/// Who began a war and against whom: the record's declaration (<c>war_started</c>), where it told one; else the sides'
	/// leaders given - a war under way as the record began.
	/// </summary>
	public static (string Attacker, string Defender) Openers(CWikiRecord r, int war, string lead1, string lead2)
	{
		CPlaythroughTable started = r.T("war_started");
		int row = started.Where(CWikiRecord.C(started, "war"), war).FirstOrDefault(-1);
		return row < 0 ? (lead1, lead2)
			: (r.Text(started[row, CWikiRecord.C(started, "attacker")]), r.Text(started[row, CWikiRecord.C(started, "defender")]));
	}

	/// <summary>
	/// Who led a side of a war at an hour, as a side is named when a country joins it or is at war with it: the country
	/// that began the war on it, or that it was begun against (<see cref="Openers"/>, the game's first of the side for a war
	/// under way as the record began), while it was still in the war; once it had left - annexed, made a puppet, at peace -
	/// the first of the side, in the order they joined, still in it then. Those passed over are the joiners themselves. A
	/// country holding no land then (<see cref="CWikiRecord.Extent"/>) - a government in exile - is passed over as one that
	/// had left, unless none of the side in the war held any. Empty where the record holds none of the side in the war then.
	/// The side is named by the leader's faction where it was in one (<see cref="CWikiWarSide"/>).
	/// </summary>
	public static string SideLeader(CWikiRecord r, int war, int side, long hour, ICollection<string>? passed = null)
	{
		var game = war >= 1 && war <= r.State.Wars.Count ? r.State.Wars[war - 1] : null;
		static string Lead(List<OpenHOI3.Sim.Countries.CCountryTag>? leads) => leads is { Count: > 0 } ? leads[0].Value : "";
		(string attacker, string defender) = Openers(r, war, Lead(game?.Attackers), Lead(game?.Defenders));
		string opener = side == 1 ? attacker : defender;
		var members = r.WarSpans(war);
		string Find(bool holdingLand)
		{
			bool Passed(string tag) => passed is not null && passed.Contains(tag) || holdingLand && r.Extent.At(tag, hour) == 0;
			// The opener while it was in it on this side; one the record never told joining or leaving is taken to be. Each on
			// the side it was on then (CWikiRecord.SideIn): one that changed sides leads neither side it left.
			if (opener.Length > 0 && !Passed(opener) && (!members.ContainsKey(opener) || r.SideIn(war, opener, hour) == side))
			{
				return opener;
			}
			foreach (string tag in members.Keys)
			{
				if (r.SideIn(war, tag, hour) == side && !Passed(tag))
				{
					return tag;
				}
			}
			return "";
		}
		return Find(holdingLand: true) is { Length: > 0 } leader ? leader : Find(holdingLand: false);
	}
}
