using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A unit's war diary and a ship's log (<c>docs/mechanics/wiki.md</c>, section 4, <i>Unit</i> and <i>Ship</i>): its own
/// record day by day, a month a fold, each row of the record one fixed sentence - "14:00, Briançon: attacked the Italian
/// positions in the First Battle of Pinerolo; thrown back." - with the hour the record told it and where the unit stood
/// then; a day's moves one line, the days with nothing told one line, "18–30 September: at Vercelli."; and a fleet's or a
/// ship's patrols, from leaving a port to entering one, numbered, each ending where it came back or how it was lost.
/// Nothing is written that the record does not hold: no prose is made up, and a battle's line is dated when the unit's
/// part in it ended - the record keeps no hour a unit joined a fight.
/// </summary>
public static class CWikiWarDiary
{
	/// <summary>A line of the diary: its hour, its place in the hour, its sentence, whether it is a move, and the province moved to.</summary>
	private sealed record CLine(long Hour, int Order, List<CWikiRun> Runs, int MovedTo = 0, int MovedFrom = 0);

	/// <summary>The lines a month's timeline shows before "Show all".</summary>
	public const int MonthCap = 40;

	/// <summary>A unit's war diary, a section after its others: nothing for a unit whose record says nothing beyond its making.</summary>
	public static void Add(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed");
		int c = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
		if (c < 0 || !r.HeldAny(id))
		{
			return;
		}
		EUnitKind kind = r.UnitKind(id);
		long madeAt = created.Hours[c];
		int gone = removed.Where(CWikiRecord.C(removed, "unit"), id).FirstOrDefault(-1);
		long goneAt = gone >= 0 ? removed.Hours[gone] : -1;
		var road = r.Road(id);
		var lines = new List<CLine>();
		int Place(long hour) => At(road, hour);
		List<CWikiRun> Line(long hour, int place, List<CWikiRun> sentence) => Join(Plain(Time(hour) + ", "), Province(r, place), Plain(": "), sentence);

		int madeIn = created[c, CWikiRecord.C(created, "province")];
		lines.Add(new CLine(madeAt, 0, Line(madeAt, madeIn, Plain(r.AtStart(madeAt)
			? r.BeganLate ? w.Text("WIKI_DIARY_AT_START_LATE", "in service as the chronicle began.") : w.Text("WIKI_DIARY_AT_START", "in service as the game began.")
			: w.Text("WIKI_DIARY_RAISED", "raised.")))));
		// Its moves - a wing's flights are its missions' and no move of its own, its changes of base its orders.
		if (kind != EUnitKind.Air)
		{
			for (int i = 1; i < road.Count; i++)
			{
				lines.Add(new CLine(road[i].Hour, 5, new(), road[i].Province, road[i - 1].Province));
			}
		}
		Battles(r, lines, new[] { (id, madeAt, goneAt < 0 ? long.MaxValue : goneAt + 1) }, Place, Line, goneAt);
		if (kind is EUnitKind.Navy or EUnitKind.Air)
		{
			Missions(r, lines, id, Place, Line);
		}
		Carried(r, lines, id, kind, Line);
		Leaders(r, lines, id, Place, Line);
		CPlaythroughTable owners = r.T("unit_owner"), renamed = r.T("unit_renamed");
		foreach (int row in owners.Where(CWikiRecord.C(owners, "unit"), id))
		{
			long hour = owners.Hours[row];
			lines.Add(new CLine(hour, 3, Line(hour, Place(hour), w.Runs("WIKI_DIARY_PASSED", "passed from $FROM$ to $TO$.",
				("FROM", Country(r, r.Text(owners[row, CWikiRecord.C(owners, "from")]))), ("TO", Country(r, r.Text(owners[row, CWikiRecord.C(owners, "to")])))))));
		}
		foreach (int row in renamed.Where(CWikiRecord.C(renamed, "unit"), id))
		{
			long hour = renamed.Hours[row];
			string name = r.Text(renamed[row, CWikiRecord.C(renamed, "name")]);
			lines.Add(new CLine(hour, 3, Line(hour, Place(hour), Plain(w.Text("WIKI_DIARY_RENAMED", "renamed the $NAME$.", ("NAME", name.Contains('§') ? CWikiRecord.Clean(name) : name))))));
		}
		// A fleet's ships sunk while in it, and the warships its ships sank.
		if (kind == EUnitKind.Navy)
		{
			var stays = CWikiUnitPage.Stays(r, id, r.BrigadesOf(id));
			CPlaythroughTable sunk = r.T("ship_sunk");
			foreach (int row in CWikiUnitPage.Sinkings(r, stays))
			{
				long hour = sunk.Hours[row];
				lines.Add(new CLine(hour, 4, Line(hour, Place(hour), w.Runs("WIKI_DIARY_SANK", "sank the $SHIP$.", ("SHIP", Ship(r, sunk[row, CWikiRecord.C(sunk, "brigade")]))))));
			}
			// Its own ships sunk while in it: one gone with it, or by an event, is not.
			foreach (var stay in stays.Where(s => s.Sunk))
			{
				lines.Add(new CLine(stay.To, 4, Line(stay.To, Place(stay.To), w.Runs("WIKI_DIARY_SHIP_LOST", "the $SHIP$ was sunk.", ("SHIP", Ship(r, stay.Ship))))));
			}
		}
		if (gone >= 0)
		{
			var reason = (EUnitRemoval)removed[gone, CWikiRecord.C(removed, "reason")];
			int where = removed[gone, CWikiRecord.C(removed, "province")];
			lines.Add(new CLine(goneAt, 9, Line(goneAt, where > 0 ? where : Place(goneAt), Ending(r, id, reason, goneAt))));
		}
		if (lines.Count <= 1)
		{
			return;
		}
		bool fleet = kind == EUnitKind.Navy;
		var section = new CWikiSection(fleet ? w.Text("WIKI_SECTION_LOG", "Log") : w.Text("WIKI_SECTION_WAR_DIARY", "War diary"));
		if (fleet)
		{
			AddPatrols(r, section, road, id, goneAt, gone >= 0 ? (EUnitRemoval)removed[gone, CWikiRecord.C(removed, "reason")] : EUnitRemoval.Unknown,
				new[] { (id, madeAt, goneAt < 0 ? long.MaxValue : goneAt + 1) });
		}
		// A division's men on the first of each month head its month. Not a headquarters': its unit_month is its own brigade's
		// alone, not the formation's under it, as its page's strength chart is left off.
		var men = new Dictionary<int, long>();
		if (kind == EUnitKind.Division)
		{
			CPlaythroughTable months = r.T("unit_month");
			foreach (int row in months.Where(CWikiRecord.C(months, "unit"), id))
			{
				men[CWikiRecord.MonthOf(months.Hours[row])] = CWikiRecord.Men(months[row, CWikiRecord.C(months, "strength")]);
			}
		}
		Fold(r, section, lines, road, madeAt, goneAt, fleet, kind == EUnitKind.Air, Line, men);
		section.Explain(w.Text("WIKI_NOTE_WAR_DIARY",
			"Each line a row of the record, at the hour it was told and where the unit then stood; a fight's line when its part in it ended, the record keeping no hour it joined one. A day's moves are one line; days with nothing told, one."));
		page.Sections.Add(section);
	}

	/// <summary>
	/// A ship's log and patrols, a section of its page: the fleets it sailed in - joining each - their moves and battles
	/// while it was in them, and its sinking.
	/// </summary>
	public static void AddToShip(CWikiRecord r, CWikiPage page, int ship)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable created = r.T("brigade_created"), moved = r.T("brigade_moved"), sunk = r.T("ship_sunk");
		int made = created.Where(CWikiRecord.C(created, "brigade"), ship).FirstOrDefault(-1);
		if (made < 0)
		{
			return;
		}
		int lost = sunk.Where(CWikiRecord.C(sunk, "brigade"), ship).FirstOrDefault(-1);
		long end = lost >= 0 ? sunk.Hours[lost] : -1;
		// Its stays in fleets: from when, to when (exclusive), in order.
		var joins = new List<(long From, int Fleet)> { (created.Hours[made], created[made, CWikiRecord.C(created, "unit")]) };
		foreach (int row in moved.Where(CWikiRecord.C(moved, "brigade"), ship))
		{
			joins.Add((moved.Hours[row], moved[row, CWikiRecord.C(moved, "to")]));
		}
		var windows = new List<(int Unit, long From, long To)>();
		for (int i = 0; i < joins.Count; i++)
		{
			long to = i + 1 < joins.Count ? joins[i + 1].From : end >= 0 ? end + 1 : long.MaxValue;
			if (joins[i].Fleet != 0 && to > joins[i].From)
			{
				windows.Add((joins[i].Fleet, joins[i].From, to));
			}
		}
		if (windows.Count == 0)
		{
			return;
		}
		// Its road: each fleet's, while it sailed in it - where the fleet stood as it joined, then its moves.
		var road = new List<(long Hour, int Province)>();
		foreach ((int fleet, long from, long to) in windows)
		{
			var fleetRoad = r.Road(fleet);
			int at = At(fleetRoad, from);
			if (at > 0 && (road.Count == 0 || road[^1].Province != at))
			{
				road.Add((from, at));
			}
			road.AddRange(fleetRoad.Where(step => step.Hour > from && step.Hour < to));
		}
		var lines = new List<CLine>();
		int Place(long hour) => At(road, hour);
		List<CWikiRun> Line(long hour, int place, List<CWikiRun> sentence) => Join(Plain(Time(hour) + ", "), Province(r, place), Plain(": "), sentence);
		for (int i = 0; i < windows.Count; i++)
		{
			long hour = windows[i].From;
			lines.Add(new CLine(hour, 0, Line(hour, Place(hour), i == 0 && r.AtStart(hour)
				? r.BeganLate
					? w.Runs("WIKI_DIARY_SHIP_AT_START_LATE", "in service with the $FLEET$ as the chronicle began.", ("FLEET", Unit(r, windows[i].Unit)))
					: w.Runs("WIKI_DIARY_SHIP_AT_START", "in service with the $FLEET$ as the game began.", ("FLEET", Unit(r, windows[i].Unit)))
				: i == 0 ? w.Runs("WIKI_DIARY_SHIP_COMMISSIONED", "commissioned into the $FLEET$.", ("FLEET", Unit(r, windows[i].Unit)))
				: w.Runs("WIKI_DIARY_SHIP_JOINED", "joined the $FLEET$.", ("FLEET", Unit(r, windows[i].Unit))))));
		}
		for (int i = 1; i < road.Count; i++)
		{
			if (road[i].Province != road[i - 1].Province)
			{
				lines.Add(new CLine(road[i].Hour, 5, new(), road[i].Province, road[i - 1].Province));
			}
		}
		Battles(r, lines, windows, Place, Line, end);
		// Its end: sunk, or gone from the game another way - with its fleet, by an event - never called a sinking.
		EUnitRemoval ending = lost >= 0 ? r.ShipEnd(lost) : EUnitRemoval.Unknown;
		if (lost >= 0)
		{
			int battle = sunk[lost, CWikiRecord.C(sunk, "battle")];
			string why = CWikiUnitPage.Why(w, ending);
			lines.Add(new CLine(end, 9, Line(end, Place(end), ending != EUnitRemoval.Sunk
				? Plain(ending == EUnitRemoval.Unknown || why.Length == 0 ? w.Text("WIKI_DIARY_SHIP_GONE", "left service.") : char.ToLowerInvariant(why[0]) + why[1..] + ".")
				: battle != 0 && r.IsEngagement(battle)
				? w.Runs("WIKI_DIARY_SUNK_IN", "sunk in the $BATTLE$.", ("BATTLE", Battle(r, r.BattleOf(battle))))
				: Plain(w.Text("WIKI_DIARY_SUNK", "sunk.")))));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_LOG", "Log"));
		AddPatrols(r, section, road, 0, end, ending, windows);
		Fold(r, section, lines, road, windows[0].From, end, fleet: true, air: false, Line, new());
		section.Explain(w.Text("WIKI_NOTE_SHIP_LOG",
			"Each line a row of the record, at the hour it was told and where its fleet then stood; a day's moves are one line, and days with nothing told one."));
		page.Sections.Add(section);
	}

	/// <summary>"14:00": the hour of the day a row was told at.</summary>
	private static string Time(long hour) => $"{hour % CGameState.HoursPerDay:00}:00";


	/// <summary>Where a road had a unit at an hour: its last step by then, else its first; 0 for an empty road.</summary>
	private static int At(List<(long Hour, int Province)> road, long hour)
	{
		int low = 0, high = road.Count;
		while (low < high)
		{
			int middle = (low + high) >>> 1;
			if (road[middle].Hour <= hour)
			{
				low = middle + 1;
			}
			else
			{
				high = middle;
			}
		}
		return low > 0 ? road[low - 1].Province : road.Count > 0 ? road[0].Province : 0;
	}

	/// <summary>
	/// The fights of units over windows of hours, a line each at the hour its part ended - attacked or defended, against
	/// whom, in which battle, and the engagement's end: "attacked the Italian positions in the First Battle of Pinerolo;
	/// thrown back." A part that ended before the engagement did, the unit not gone then, "left the fighting".
	/// </summary>
	private static void Battles(CWikiRecord r, List<CLine> lines, IEnumerable<(int Unit, long From, long To)> windows, Func<long, int> place,
		Func<long, int, List<CWikiRun>, List<CWikiRun>> line, long goneAt)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable units = r.T("battle_unit");
		foreach ((int unit, long from, long to) in windows)
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "unit"), unit, from, to))
			{
				int engagement = units[row, CWikiRecord.C(units, "battle")];
				int side = r.UnitSide(units, row);
				if (!r.IsEngagement(engagement) || side is not (1 or 2))
				{
					continue;
				}
				var e = r.Eng(engagement);
				long hour = units.Hours[row];
				int battle = r.BattleOf(engagement);
				int camp = r.Camp(engagement, side);
				string adjective = r.CampCountries(battle, 3 - camp).Select(r.Adjective).FirstOrDefault(a => a.Length > 0) ?? w.Text("WIKI_DIARY_ENEMY", "enemy");
				var link = Battle(r, battle);
				bool early = hour < e.End || e.Ongoing;
				List<CWikiRun> said;
				if (early)
				{
					if (hour == goneAt)
					{
						continue;
					}
					said = w.Runs("WIKI_DIARY_LEFT_FIGHT", "left the fighting in the $BATTLE$.", ("BATTLE", link));
				}
				else
				{
					int outcome = e.Winner == 0 ? 0 : e.Winner == side ? 1 : 2;
					(string key, string english) = (e.Kind, side, outcome) switch
					{
						(ECombatKind.Land, 1, 1) => ("WIKI_DIARY_ATTACKED_WON", "attacked the $ADJ$ positions in the $BATTLE$; broke through."),
						(ECombatKind.Land, 1, 2) => ("WIKI_DIARY_ATTACKED_LOST", "attacked the $ADJ$ positions in the $BATTLE$; thrown back."),
						(ECombatKind.Land, 1, _) => ("WIKI_DIARY_ATTACKED", "attacked the $ADJ$ positions in the $BATTLE$."),
						(ECombatKind.Land, _, 1) => ("WIKI_DIARY_HELD", "held against the $ADJ$ attack in the $BATTLE$."),
						(ECombatKind.Land, _, 2) => ("WIKI_DIARY_DRIVEN_BACK", "driven back by the $ADJ$ attack in the $BATTLE$."),
						(ECombatKind.Land, _, _) => ("WIKI_DIARY_DEFENDED", "defended against the $ADJ$ attack in the $BATTLE$."),
						(ECombatKind.Naval, _, 1) => ("WIKI_DIARY_NAVAL_WON", "fought the $ADJ$ fleet in the $BATTLE$; won the engagement."),
						(ECombatKind.Naval, _, 2) => ("WIKI_DIARY_NAVAL_LOST", "fought the $ADJ$ fleet in the $BATTLE$; lost the engagement."),
						(ECombatKind.Naval, _, _) => ("WIKI_DIARY_NAVAL", "fought the $ADJ$ fleet in the $BATTLE$."),
						(ECombatKind.Air, _, 1) => ("WIKI_DIARY_AIR_WON", "fought $ADJ$ aircraft in the $BATTLE$; won the engagement."),
						(ECombatKind.Air, _, 2) => ("WIKI_DIARY_AIR_LOST", "fought $ADJ$ aircraft in the $BATTLE$; lost the engagement."),
						(ECombatKind.Air, _, _) => ("WIKI_DIARY_AIR", "fought $ADJ$ aircraft in the $BATTLE$."),
						(ECombatKind.LandBombing, 1, _) => ("WIKI_DIARY_STRUCK_TROOPS", "struck $ADJ$ troops in the $BATTLE$."),
						(ECombatKind.NavalBombing, 1, _) => ("WIKI_DIARY_STRUCK_SHIPPING", "struck $ADJ$ shipping in the $BATTLE$."),
						(ECombatKind.GroundBombing, 1, _) => ("WIKI_DIARY_STRUCK_GROUND", "struck $ADJ$ ground targets in the $BATTLE$."),
						_ => ("WIKI_DIARY_UNDER_AIR_ATTACK", "came under $ADJ$ air attack in the $BATTLE$."),
					};
					said = w.Runs(key, english, ("ADJ", Plain(adjective)), ("BATTLE", link));
				}
				lines.Add(new CLine(hour, 2, line(hour, place(hour), said)));
			}
		}
	}

	/// <summary>An air unit's or a fleet's orders as each was given - a fleet's moves aside, which its moves tell.</summary>
	private static void Missions(CWikiRecord r, List<CLine> lines, int id, Func<long, int> place, Func<long, int, List<CWikiRun>, List<CWikiRun>> line)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable missions = r.T("unit_mission");
		bool fleet = r.UnitKind(id) == EUnitKind.Navy;
		foreach (int row in missions.Where(CWikiRecord.C(missions, "unit"), id))
		{
			var order = (EUnitOrder)missions[row, CWikiRecord.C(missions, "order")];
			int province = missions[row, CWikiRecord.C(missions, "province")];
			long hour = missions.Hours[row];
			if (fleet && order is EUnitOrder.Move or EUnitOrder.JoinFleet)
			{
				continue;
			}
			List<CWikiRun> said = order == EUnitOrder.None ? Plain(w.Text("WIKI_DIARY_ORDERS_ENDED", "orders ended."))
				: order is EUnitOrder.Rebase or EUnitOrder.RebaseAir or EUnitOrder.RebaseCarrier && province > 0
					? w.Runs("WIKI_DIARY_REBASE", "ordered to change base to $PLACE$.", ("PLACE", Province(r, province)))
				: province > 0 ? w.Runs("WIKI_DIARY_ORDERS_AT", "new orders: $ORDER$, $PLACE$.", ("ORDER", Plain(CWikiUnitPage.OrderName(w, order).ToLowerInvariant())), ("PLACE", Province(r, province)))
				: Plain(w.Text("WIKI_DIARY_ORDERS", "new orders: $ORDER$.", ("ORDER", CWikiUnitPage.OrderName(w, order).ToLowerInvariant())));
			// A fleet's or a wing's order is for a province; its line is told where the unit stood as it was given.
			lines.Add(new CLine(hour, 1, line(hour, place(hour), said)));
		}
	}

	/// <summary>Its passages: boarding and getting off a fleet or an air unit; for a carrier, those it took aboard and put off.</summary>
	private static void Carried(CWikiRecord r, List<CLine> lines, int id, EUnitKind kind, Func<long, int, List<CWikiRun>, List<CWikiRun>> line)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable carried = r.T("unit_carried");
		bool carrier = kind is EUnitKind.Navy or EUnitKind.Air;
		foreach (int row in carried.Where(CWikiRecord.C(carried, carrier ? "carrier" : "unit"), id))
		{
			long hour = carried.Hours[row];
			int other = carried[row, CWikiRecord.C(carried, carrier ? "unit" : "carrier")];
			int province = carried[row, CWikiRecord.C(carried, "province")];
			bool boarded = carried[row, CWikiRecord.C(carried, "boarded")] == 1, landing = carried[row, CWikiRecord.C(carried, "landing")] == 1;
			bool byAir = (carrier ? kind : r.UnitKind(other)) == EUnitKind.Air;
			(string key, string english) = (carrier, boarded, landing, byAir) switch
			{
				(false, true, _, _) => ("WIKI_DIARY_BOARDED", "boarded the $OTHER$."),
				(false, false, true, true) => ("WIKI_DIARY_DROPPED", "dropped onto enemy ground from the $OTHER$."),
				(false, false, true, false) => ("WIKI_DIARY_LANDED", "landed on enemy ground from the $OTHER$."),
				(false, false, false, _) => ("WIKI_DIARY_GOT_OFF", "got off the $OTHER$."),
				(true, true, _, _) => ("WIKI_DIARY_TOOK_ABOARD", "took the $OTHER$ aboard."),
				(true, false, true, true) => ("WIKI_DIARY_DROPPED_UNIT", "dropped the $OTHER$ onto enemy ground."),
				(true, false, true, false) => ("WIKI_DIARY_LANDED_UNIT", "landed the $OTHER$ on enemy ground."),
				_ => ("WIKI_DIARY_PUT_OFF", "put the $OTHER$ off."),
			};
			lines.Add(new CLine(hour, 4, line(hour, province, w.Runs(key, english, ("OTHER", Unit(r, other))))));
		}
	}

	/// <summary>Its commanders, each change a line: "Henrici took command.", "Command passed from A to B.", "A gave up command."</summary>
	private static void Leaders(CWikiRecord r, List<CLine> lines, int id, Func<long, int> place, Func<long, int, List<CWikiRun>, List<CWikiRun>> line)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable leaders = r.T("unit_leader");
		foreach (int row in leaders.Where(CWikiRecord.C(leaders, "unit"), id))
		{
			long hour = leaders.Hours[row];
			int from = leaders[row, CWikiRecord.C(leaders, "from")], to = leaders[row, CWikiRecord.C(leaders, "to")];
			List<CWikiRun> said = from != 0 && to != 0
				? w.Runs("WIKI_DIARY_COMMAND_PASSED", "command passed from $FROM$ to $TO$.", ("FROM", Leader(r, from)), ("TO", Leader(r, to)))
				: to != 0 ? w.Runs("WIKI_DIARY_TOOK_COMMAND", "$LEADER$ took command.", ("LEADER", Leader(r, to)))
				: from != 0 ? w.Runs("WIKI_DIARY_GAVE_UP_COMMAND", "$LEADER$ gave up command.", ("LEADER", Leader(r, from)))
				: new();
			if (said.Count > 0)
			{
				lines.Add(new CLine(hour, 3, line(hour, place(hour), said)));
			}
		}
	}

	/// <summary>The diary's last line: how its service ended, as its page's fate says it.</summary>
	private static List<CWikiRun> Ending(CWikiRecord r, int id, EUnitRemoval reason, long at)
	{
		CWikiWords w = r.Words;
		if (reason == EUnitRemoval.Merged && r.MergedInto(id, at) is int into and not 0)
		{
			return w.Runs("WIKI_DIARY_MERGED_INTO", "merged into the $UNIT$.", ("UNIT", Unit(r, into)));
		}
		string why = CWikiUnitPage.Why(w, reason);
		why = why.Length > 0 ? char.ToLowerInvariant(why[0]) + why[1..] : why;
		if (CWikiCategories.IsLoss(reason) && CWikiLineage.Pocket(r, id) is (int pocket, int row))
		{
			return w.Runs("WIKI_DIARY_END_IN_POCKET", "$WHY$ in the $POCKET$.", ("WHY", Plain(why)),
				("POCKET", new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket, pocket.ToString(CultureInfo.InvariantCulture))) }));
		}
		return Plain(why + ".");
	}

	/// <summary>
	/// The lines folded by month: a day's moves with nothing between them one line, "moved to Vercelli." from where the
	/// first began; the days with nothing told, two or more, one line - "18–30 September: at Vercelli." - where it stood
	/// all through them; each month a fold of its timeline, the last open.
	/// </summary>
	private static void Fold(CWikiRecord r, CWikiSection section, List<CLine> lines, List<(long Hour, int Province)> road, long from, long goneAt,
		bool fleet, bool air, Func<long, int, List<CWikiRun>, List<CWikiRun>> line, Dictionary<int, long> men)
	{
		CWikiWords w = r.Words;
		var sorted = lines.OrderBy(l => l.Hour).ThenBy(l => l.Order).ToList();
		var merged = new List<CLine>();
		long Day(long hour) => hour / CGameState.HoursPerDay;
		for (int i = 0; i < sorted.Count; i++)
		{
			CLine l = sorted[i];
			if (l.MovedTo == 0)
			{
				merged.Add(l);
				continue;
			}
			int start = l.MovedFrom, end = l.MovedTo;
			while (i + 1 < sorted.Count && sorted[i + 1].MovedTo != 0 && Day(sorted[i + 1].Hour) == Day(l.Hour))
			{
				end = sorted[++i].MovedTo;
			}
			if (end == start)
			{
				continue;
			}
			merged.Add(new CLine(l.Hour, l.Order, line(l.Hour, start, w.Runs(fleet ? "WIKI_DIARY_SAILED" : "WIKI_DIARY_MOVED", fleet ? "sailed to $PLACE$." : "moved to $PLACE$.",
				("PLACE", Province(r, end))))));
		}
		// The days told, and the spells between them with nothing told.
		long first = Day(from), last = Day(goneAt >= 0 ? goneAt : r.Now);
		var days = merged.Select(l => Day(l.Hour)).Distinct().OrderBy(d => d).ToList();
		var entries = new List<(long Day, int Month, CWikiEntry Entry)>();
		foreach (CLine l in merged)
		{
			entries.Add((Day(l.Hour), CWikiRecord.MonthOf(l.Hour), new CWikiEntry(CWikiWords.DayMonth(w, l.Hour), l.Runs)));
		}
		long previous = first - 1;
		var quiet = new List<(int From, int To, int Province)>();
		foreach (long day in days.Append(last + 1))
		{
			// A spell, split at a month's end: "18–30 September: at Vercelli.", where it stood through it - a wing's flights,
			// told as no move, may have taken it elsewhere, and a spell it was not in one place is not told.
			long a = previous + 1, b = day - 1;
			previous = day;
			int stood = At(road, a * CGameState.HoursPerDay);
			bool Still(long from, long to) => road.All(step => step.Hour < from * CGameState.HoursPerDay || step.Hour >= (to + 1) * CGameState.HoursPerDay || step.Province == stood);
			if (b - a + 1 < 2 || stood <= 0)
			{
				continue;
			}
			// The months it covers whole are one fold of their own; what it holds of a month begun or ended in it, that month's.
			long MonthStart(long d)
			{
				CDate date = CDate.FromDayNumber((int)d);
				return new CDate(date.Year, date.Month, 1).DayNumber;
			}
			long MonthEnd(long d) => CDate.FromDayNumber((int)MonthStart(d)).AddMonths(1).DayNumber - 1;
			long wholeFrom = MonthStart(a) == a ? a : MonthEnd(a) + 1, wholeTo = MonthEnd(b) == b ? b : MonthStart(b) - 1;
			void Part(long from, long to)
			{
				if (to - from + 1 >= 2 && Still(from, to))
				{
					CDate df = CDate.FromDayNumber((int)from), dt = CDate.FromDayNumber((int)to);
					entries.Add((from, CWikiRecord.MonthOf(from * CGameState.HoursPerDay), new CWikiEntry($"{df.Day}–{dt.Day} {w.Month(df.Month)}",
						w.Runs("WIKI_DIARY_QUIET", "at $PLACE$.", ("PLACE", Province(r, stood))))));
				}
			}
			if (wholeFrom > wholeTo)
			{
				// Within one month, or across the turn of two: a part each.
				Part(a, Math.Min(b, MonthEnd(a)));
				if (MonthEnd(a) < b)
				{
					Part(MonthEnd(a) + 1, b);
				}
				continue;
			}
			if (a < wholeFrom)
			{
				Part(a, wholeFrom - 1);
			}
			if (Still(wholeFrom, wholeTo))
			{
				quiet.Add((CWikiRecord.MonthOf(wholeFrom * CGameState.HoursPerDay), CWikiRecord.MonthOf(wholeTo * CGameState.HoursPerDay), stood));
			}
			if (wholeTo < b)
			{
				Part(wholeTo + 1, b);
			}
		}
		var folds = new List<(int Month, CWikiFold Fold)>();
		var months = entries.GroupBy(e => e.Month).OrderBy(g => g.Key).ToList();
		foreach (var month in months)
		{
			var timeline = new CWikiTimeline { Cap = MonthCap };
			foreach (var e in month.OrderBy(e => e.Day))
			{
				timeline.Entries.Add(e.Entry);
			}
			var fold = new CWikiFold
			{
				Label = CWikiWords.MonthYear(w, CWikiRecord.MonthStart(month.Key)),
				Count = men.TryGetValue(month.Key, out long m)
					? w.Text("WIKI_DIARY_MEN_ON_FIRST", "$N$ on the 1st", ("N", w.Counted(m, "WIKI_N_MEN", "man", "men")))
					: w.Counted(timeline.Entries.Count, "WIKI_N_ENTRIES", "entry", "entries"),
			};
			fold.Blocks.Add(new CWikiBlock { Timeline = timeline });
			folds.Add((month.Key, fold));
		}
		// A run of whole months with nothing told: one fold, its one line where the unit stood through them.
		foreach ((int fromMonth, int toMonth, int place) in quiet)
		{
			string label = fromMonth == toMonth ? CWikiWords.MonthYear(w, CWikiRecord.MonthStart(fromMonth))
				: w.Text("WIKI_DIARY_MONTHS", "$FROM$ – $TO$", ("FROM", CWikiWords.MonthYear(w, CWikiRecord.MonthStart(fromMonth))), ("TO", CWikiWords.MonthYear(w, CWikiRecord.MonthStart(toMonth))));
			var timeline = new CWikiTimeline();
			long lastDay = CDate.FromDayNumber((int)(CWikiRecord.MonthStart(toMonth) / CGameState.HoursPerDay)).AddMonths(1).DayNumber - 1;
			timeline.Entries.Add(new CWikiEntry(w.Span(CWikiRecord.MonthStart(fromMonth), lastDay * CGameState.HoursPerDay),
				w.Runs("WIKI_DIARY_QUIET", "at $PLACE$.", ("PLACE", Province(r, place)))));
			var fold = new CWikiFold { Label = label, Count = w.Text("WIKI_DIARY_NOTHING_TOLD", "nothing told") };
			fold.Blocks.Add(new CWikiBlock { Timeline = timeline });
			folds.Add((fromMonth, fold));
		}
		folds = folds.OrderBy(f => f.Month).ToList();
		for (int i = 0; i < folds.Count; i++)
		{
			CWikiFold f = folds[i].Fold;
			var shown = new CWikiFold { Label = f.Label, Count = f.Count, Open = folds.Count <= 2 || i == folds.Count - 1 };
			shown.Blocks.AddRange(f.Blocks);
			section.Blocks.Add(new CWikiBlock { Fold = shown });
		}
	}

	/// <summary>
	/// A fleet's or a ship's patrols, numbered: each from leaving a port - a land province - for the sea to entering one,
	/// with the port it left and the one it came back to, its days as a battle's are counted (both ends), and the battles
	/// fought on it; one it did not come back from ends as it was lost, merged or still at sea. A table, and a sentence of
	/// how many and the longest.
	/// </summary>
	private static void AddPatrols(CWikiRecord r, CWikiSection section, List<(long Hour, int Province)> road, int fleet, long goneAt, EUnitRemoval reason,
		IEnumerable<(int Unit, long From, long To)> windows)
	{
		CWikiWords w = r.Words;
		bool Sea(int province) => province > 0 && province < r.State.Provinces.Count && r.State.Province(province).IsSea;
		var patrols = new List<(long Out, int From, long Back, int To)>();
		long? outAt = null;
		int fromPort = 0;
		for (int i = 0; i < road.Count; i++)
		{
			bool sea = Sea(road[i].Province);
			if (sea && outAt is null)
			{
				outAt = road[i].Hour;
				fromPort = i > 0 ? road[i - 1].Province : 0;
			}
			else if (!sea && outAt is long o)
			{
				patrols.Add((o, fromPort, road[i].Hour, road[i].Province));
				outAt = null;
			}
		}
		if (outAt is long open)
		{
			patrols.Add((open, fromPort, goneAt, 0));
		}
		if (patrols.Count == 0)
		{
			return;
		}
		CPlaythroughTable units = r.T("battle_unit");
		var fought = new List<(long Hour, int Battle)>();
		// An engagement goes in the patrol it began in: its row is written as it is settled, after the window of a ship it sank.
		foreach ((int unit, long from, long to) in windows)
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "unit"), unit, from))
			{
				int engagement = units[row, CWikiRecord.C(units, "battle")];
				if (r.IsEngagement(engagement) && r.Eng(engagement).Start < to)
				{
					fought.Add((r.Eng(engagement).Start, r.BattleOf(engagement)));
				}
			}
		}
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_NUMBER", "No."), true), (w.Text("WIKI_COL_DEPARTED", "Departed"), false), (w.Text("WIKI_COL_FROM", "From"), false),
			(w.Text("WIKI_COL_RETURNED", "Returned"), false), (w.Text("WIKI_COL_TO", "To"), false), (w.Text("WIKI_COL_DAYS", "Days"), true), (w.Text("WIKI_COL_BATTLES", "Battles"), true) });
		long now = r.Now;
		for (int i = 0; i < patrols.Count; i++)
		{
			(long o, int from, long back, int to) = patrols[i];
			long until = back >= 0 ? back : now;
			int battles = fought.Where(f => f.Hour >= o && f.Hour <= until).Select(f => f.Battle).Distinct().Count();
			long days = CWikiRecord.Days(o, until);
			// Not back: still at sea, or lost - sunk, merged into another fleet at sea, or as its fate says - with the day.
			List<CWikiRun> where = to > 0 ? Province(r, to)
				: back < 0 ? Plain(w.Text("WIKI_PATROL_AT_SEA", "At sea"))
				: reason == EUnitRemoval.Sunk ? Plain(w.Text("WIKI_SUNK_CELL", "Sunk $DATE$", ("DATE", w.ShortDate(back))))
				: reason == EUnitRemoval.Merged && fleet != 0 && r.MergedInto(fleet, back) is int into and not 0
					? Join(Plain(w.Text("WIKI_PATROL_MERGED", "Merged $DATE$ into", ("DATE", w.ShortDate(back))) + " "), Unit(r, into))
				: Plain(CWikiUnitPage.Why(w, reason) + " " + w.ShortDate(back));
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Plain(CWikiWords.Figure(i + 1)), Plain(CWikiUnitPage.Begun(r, o)), from > 0 ? Province(r, from) : Plain("–"),
				Plain(to > 0 ? w.ShortDate(back) : "–"), where, Plain(CWikiWords.Figure(days)), Plain(battles > 0 ? CWikiWords.Figure(battles) : "–"),
			}, false));
			table.Keys.Add(new IComparable[] { i + 1, o, from > 0 ? r.Province(from) : "", back < 0 ? long.MaxValue : back, to > 0 ? r.Province(to) : "", days, battles });
		}
		var longest = patrols.Select((p, i) => (p, i, Days: CWikiRecord.Days(p.Out, p.Back >= 0 ? p.Back : now))).OrderByDescending(x => x.Days).ThenBy(x => x.i).First();
		bool goneFrom = goneAt >= 0;
		string lead = w.Text(goneFrom ? "WIKI_PATROLS_LEAD_WAS" : "WIKI_PATROLS_LEAD", goneFrom ? "It put to sea $N$." : "It has put to sea $N$.", ("N", w.Times(patrols.Count)));
		if (patrols.Count > 1)
		{
			lead += " " + w.Text("WIKI_PATROLS_LONGEST", "The longest patrol, the $NTH$, lasted $DAYS$, $SPAN$.",
				("NTH", w.Ordinal(longest.i + 1).ToLowerInvariant()), ("DAYS", w.Counted(longest.Days, "WIKI_N_DAYS", "day", "days")),
				("SPAN", longest.p.Back >= 0 ? CWikiSiegePage.FromTo(w, longest.p.Out, longest.p.Back)
					: w.Text("WIKI_FROM_TO_TODAY", "from $FROM$ to today", ("FROM", w.Date(longest.p.Out)))));
		}
		section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_SUB_PATROLS", "Patrols") });
		section.Text(Plain(lead));
		section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_PATROLS",
			"A patrol: from leaving a port for the sea to entering a port, as the record sees the fleet once an hour. Days are counted as a battle's, both ends included. Battles: those its fleet fought in on it.") });
		section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_SUB_MOVEMENTS", "Day by day") });
	}
}
