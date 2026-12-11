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
/// A day of the playthrough (<c>wiki.md</c>, section 4, *Day*), as an encyclopedia's date pages are written: its
/// neighbours and its year under the title; a lead of what it saw; its events by the hour - wars, surrenders and
/// annexations, campaigns opened, encirclements, events fired, commanders; the battles begun and ended on it; the
/// provinces that changed hands, by who took them from whom; the units lost. Every figure a count of the record's rows
/// of that day, from its first hour to its last. A day outside the record has no page.
/// </summary>
public static class CWikiDayPage
{
	/// <summary>The most rows of a table in the body, as the Wiki's tables are capped.</summary>
	private const int Cap = 15;

	/// <summary>A day's address by its day number: <c>wiki://day/1941-06-22</c>.</summary>
	public static CWikiAddress AddressOf(int dayNumber)
	{
		CDate d = CDate.FromDayNumber(dayNumber);
		return new CWikiAddress(EWikiKind.Day, string.Create(CultureInfo.InvariantCulture, $"{d.Year:0000}-{d.Month:00}-{d.Day:00}"));
	}

	/// <summary>A day's number from its address's id, <c>1941-06-22</c>; null where it is no date.</summary>
	public static int? DayOf(string id)
	{
		string[] parts = id.Split('-');
		if (parts.Length != 3 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int year)
			|| !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int month)
			|| !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int day) || month is < 1 or > 12 || day < 1)
		{
			return null;
		}
		var date = new CDate(year, month, day);
		// No 31 June: a day past its month's end would be read as the next month's.
		return CDate.FromDayNumber(date.DayNumber) == date ? date.DayNumber : null;
	}

	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		const long H = CGameState.HoursPerDay;
		int first = (int)(r.Began / H), last = r.Today.DayNumber;
		if (DayOf(id) is not int day || day < first || day > last)
		{
			return null;
		}
		long from = day * H, to = from + H - 1;
		bool In(long hour) => hour >= from && hour <= to;
		CDate date = CDate.FromDayNumber(day);
		bool today = day == last;
		var page = new CWikiPage(AddressOf(day), w.Date(date))
		{
			Kind = w.Text("WIKI_KIND_DAY", "Day"),		};
		// Its neighbours and its year, as an encyclopedia's date page has them under its title.
		var near = new List<CWikiRun>();
		if (day > first)
		{
			near.Add(new CWikiRun("← " + w.Date(CDate.FromDayNumber(day - 1)), AddressOf(day - 1)));
			near.Add(CWikiRun.Plain(" · "));
		}
		near.Add(new CWikiRun(date.Year.ToString(CultureInfo.InvariantCulture), CWikiAddress.OfYear(date.Year)));
		if (day < last)
		{
			near.Add(CWikiRun.Plain(" · "));
			near.Add(new CWikiRun(w.Date(CDate.FromDayNumber(day + 1)) + " →", AddressOf(day + 1)));
		}
		page.Hatnotes.Add(near);

		var entries = new List<(long Hour, List<CWikiRun> Runs)>();
		IEnumerable<int> Rows(CPlaythroughTable t)
		{
			for (int row = t.FirstAtOrAfter(from); row < t.Count && t.Hours[row] <= to; row++)
			{
				yield return row;
			}
		}

		// Wars, sides, surrenders, annexations.
		CPlaythroughTable started = r.T("war_started"), ended = r.T("war_ended"), sides = r.T("war_side"), surrender = r.T("surrender"), annexed = r.T("annexed");
		int warsBegun = 0, warsEnded = 0;
		var opened = new HashSet<int>();
		foreach (int row in Rows(started))
		{
			warsBegun++;
			int war = started[row, CWikiRecord.C(started, "war")];
			opened.Add(war);
			entries.Add((started.Hours[row], Strong(w.Runs("WIKI_YEAR_WAR_BEGAN", "The $WAR$ broke out: $A$ went to war with $B$.",
				("WAR", War(r, war)), ("A", Prose(r, r.Text(started[row, CWikiRecord.C(started, "attacker")]))), ("B", Prose(r, r.Text(started[row, CWikiRecord.C(started, "defender")])))))));
		}
		// The countries that joined a war, those of one side in one hour together; the countries of a war broken out that day
		// joined as it began, which the war's own line tells.
		// A country that joined a war again on the same side the same day - it left and came back within hours - joined it once.
		var joinedWar = new HashSet<(int War, string Tag, bool Attacking)>();
		bool Again(int row) => !joinedWar.Add((sides[row, CWikiRecord.C(sides, "war")], r.Text(sides[row, CWikiRecord.C(sides, "country")]), sides[row, CWikiRecord.C(sides, "attacking")] == 1));
		foreach (var group in Rows(sides).Where(row => sides[row, CWikiRecord.C(sides, "joined")] == 1 && !opened.Contains(sides[row, CWikiRecord.C(sides, "war")])).Where(row => !Again(row))
			.ToList().GroupBy(row => (Hour: sides.Hours[row], War: sides[row, CWikiRecord.C(sides, "war")], Attacking: sides[row, CWikiRecord.C(sides, "attacking")] == 1)))
		{
			var joiners = group.Select(row => r.Text(sides[row, CWikiRecord.C(sides, "country")])).ToList();
			var countries = joiners.Select(t => Prose(r, t)).ToList();
			// The side as it stood then (CWikiWarSide): its leader's faction, else who began the war on it while it was still in
			// it, else the first of it still in it then.
			var lead = CWikiWarSide.At(r, group.Key.War, group.Key.Attacking ? 1 : 2, group.Key.Hour, joiners);
			entries.Add((group.Key.Hour, Capitalised(lead.Leader.Length > 0
				? w.Runs("WIKI_DAY_JOINED_WAR_ON", "$C$ joined the $WAR$ on $SIDE$.", ("C", Some(w, countries)), ("WAR", War(r, group.Key.War)), ("SIDE", CWikiWarSide.Possessive(r, lead)))
				: w.Runs("WIKI_DAY_JOINED_WAR", "$C$ joined the $WAR$.", ("C", Some(w, countries)), ("WAR", War(r, group.Key.War))))));
		}
		foreach (int row in Rows(surrender))
		{
			entries.Add((surrender.Hours[row], Strong(Capitalised(w.Runs("WIKI_DAY_SURRENDERED", "$C$ surrendered to $BY$.",
				("C", Prose(r, r.Text(surrender[row, CWikiRecord.C(surrender, "country")]))), ("BY", Prose(r, r.Text(surrender[row, CWikiRecord.C(surrender, "to")]))))))));
		}
		// An annexation a war goal's sentence tells is not told again, as on the war's page.
		var goals = CWikiPacts.Goals(r);
		foreach (int row in Rows(annexed))
		{
			string country = r.Text(annexed[row, CWikiRecord.C(annexed, "country")]);
			if (CWikiPacts.AnnexedByGoal(goals, country, annexed.Hours[row]))
			{
				continue;
			}
			entries.Add((annexed.Hours[row], Strong(Capitalised(w.Runs("WIKI_NEWS_ANNEXED", "$C$ was annexed by $BY$.",
				("C", Prose(r, country)), ("BY", Prose(r, r.Text(annexed[row, CWikiRecord.C(annexed, "by")]))))))));
		}
		// Pacts made and ended, war goals enforced, governments gone into exile or home - within an hour before the war's
		// end, which the goal that annexed or exiled a country brought about.
		entries.AddRange(CWikiPacts.Happenings(r, from, to, year: false));
		// A war the record found over ended on no day of its own (CWikiRecord.EndSeen).
		foreach (int row in Rows(ended).Where(row => CWikiRecord.EndSeen(ended, row)))
		{
			warsEnded++;
			entries.Add((ended.Hours[row], Strong(w.Runs("WIKI_YEAR_WAR_ENDED", "The $WAR$ ended.", ("WAR", War(r, ended[row, CWikiRecord.C(ended, "war")]))))));
		}

		// Campaigns opened, encirclements formed and ended.
		for (int war = 1; war <= r.State.Wars.Count; war++)
		{
			foreach (CWikiCampaign c in r.AllCampaigns(war).Where(c => In(c.Engagements[0].Start) && (!restricted || access!.IsCampaignVisible(c.Id))))
			{
				int firstBattle = restricted ? c.Battles.FirstOrDefault(access!.IsBattleVisible, c.Battles[0]) : c.Battles[0];
				entries.Add((c.Engagements[0].Start, w.Runs("WIKI_YEAR_CAMPAIGN", "The $CAMPAIGN$ opened with the $BATTLE$.",
					("CAMPAIGN", CWikiBattlesPage.CampaignLink(r, c)), ("BATTLE", Battle(r, firstBattle)))));
			}
		}
		CPlaythroughTable pockets = r.T("pocket_started"), pocketEnds = r.T("pocket_ended");
		int formed = 0;
		for (int row = 0; row < pockets.Count; row++)
		{
			long at = pockets[row, CWikiRecord.C(pockets, "formed")];
			int pocketId = pockets[row, CWikiRecord.C(pockets, "pocket")];
			if (!In(at) || (restricted && !access!.IsPocketVisible(pocketId)))
			{
				continue;
			}
			formed++;
			entries.Add((at, Capitalised(w.Runs("WIKI_DAY_POCKET", "$N$ of $C$ were encircled in the $POCKET$.",
				("N", Plain(w.Counted(pockets[row, CWikiRecord.C(pockets, "men")], "WIKI_N_MEN", "man", "men"))), ("C", Prose(r, r.Text(pockets[row, CWikiRecord.C(pockets, "country")]))),
				("POCKET", new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket, pocketId.ToString(CultureInfo.InvariantCulture))) })))));
		}
		foreach (int row in Rows(pocketEnds))
		{
			int pocket = pocketEnds[row, CWikiRecord.C(pocketEnds, "pocket")];
			if (restricted && !access!.IsPocketVisible(pocket))
			{
				continue;
			}
			int start = pockets.Where(CWikiRecord.C(pockets, "pocket"), pocket).FirstOrDefault(-1);
			if (start < 0)
			{
				continue;
			}
			entries.Add((pocketEnds.Hours[row], Capitalised(w.Runs("WIKI_DAY_POCKET_ENDED", "The $POCKET$ came to an end: $FATE$.",
				("POCKET", new List<CWikiRun> { new(CWikiPocketPage.Name(r, start), new CWikiAddress(EWikiKind.Pocket, pocket.ToString(CultureInfo.InvariantCulture))) }),
				("FATE", Plain(CWikiPocketPage.Fate(w, pocketEnds[row, CWikiRecord.C(pocketEnds, "outcome")])))))));
		}

		// Events that fired, with pages of their own; a country's firings of one event that day one entry.
		CPlaythroughTable events = r.T("event");
		int fired = 0;
		foreach (var group in Rows(events).Where(row => CWikiEventPage.HasPage(r, events[row, CWikiRecord.C(events, "event")]))
			.GroupBy(row => events[row, CWikiRecord.C(events, "event")]))
		{
			var thatDay = r.EventFirings().TryGetValue(group.Key, out var all)
				? all.Where(f => In(f.Hour) && (!restricted || access!.IsEventFiringVisible(f))).ToList()
				: new List<CWikiEventFiring>();
			if (restricted && thatDay.Count == 0)
			{
				continue;
			}
			fired++;
			var who = (restricted ? thatDay.Select(f => f.Country) : group.Select(row => r.Text(events[row, CWikiRecord.C(events, "country")])))
				.Where(t => t.Length > 0).Distinct().Select(t => Prose(r, t)).ToList();
			// Its title as that day's firings word it, where they agree; as its page names it otherwise.
			var named = r.EventOf(group.Key) is { } declared && thatDay.Count > 0
				? new List<CWikiRun> { new(CWikiEventPage.Title(r, declared, thatDay), CWikiEventPage.Address(group.Key)) }
				: CWikiEventPage.Link(r, group.Key);
			long eventHour = thatDay.Count > 0 ? thatDay[0].Hour : events.Hours[group.First()];
			entries.Add((eventHour, who.Count == 0
				? w.Runs("WIKI_DAY_EVENT", "The event $E$ fired.", ("E", named))
				: w.Runs("WIKI_DAY_EVENT_FOR", "The event $E$ fired for $C$.", ("E", named), ("C", List(w, who)))));
		}

		// Decisions taken, with pages of their own; the countries that took one that day one entry.
		CPlaythroughTable decisions = r.T("decision");
		foreach (var group in Rows(decisions)
			.Where(row => !restricted || (r.Text(decisions[row, CWikiRecord.C(decisions, "country")]) is var dTag && dTag.Length > 0
				&& (access!.HasFullCountryAccess(dTag) || decisions.Hours[row] <= access.KnownUpToHour(dTag))))
			.GroupBy(row => r.Text(decisions[row, CWikiRecord.C(decisions, "decision")]))
			.Where(g => CWikiDecisionPage.HasPage(r, g.Key)))
		{
			var who = group.Select(row => r.Text(decisions[row, CWikiRecord.C(decisions, "country")])).Where(t => t.Length > 0).Distinct().Select(t => Prose(r, t)).ToList();
			List<CWikiRun> named = Join(Plain("“"), CWikiDecisionPage.Link(r, group.Key), Plain("”"));
			entries.Add((decisions.Hours[group.First()], who.Count == 0
				? w.Runs("WIKI_DAY_DECISION", "The decision $D$ was taken.", ("D", named))
				: Capitalised(w.Runs("WIKI_DAY_DECISION_BY", "$C$ took the decision $D$.", ("C", List(w, who)), ("D", named)))));
		}

		// Commanders who entered or left service; promotions are the year's page's.
		bool LeaderRowVisible(int leaderId, long hour)
		{
			if (!restricted)
			{
				return true;
			}
			if (!access!.IsLeaderVisible(leaderId))
			{
				return false;
			}
			string owner = CWikiAsOf.LeaderCountry(r, leaderId);
			return owner.Length == 0 || access.HasFullCountryAccess(owner) || hour <= access.KnownUpToHour(owner);
		}
		CPlaythroughTable rank = r.T("leader_rank"), left = r.T("leader_left");
		var entered = Rows(rank).Where(row => rank[row, CWikiRecord.C(rank, "from")] == 0 && !r.AtStart(rank.Hours[row])
			&& LeaderRowVisible(rank[row, CWikiRecord.C(rank, "leader")], rank.Hours[row])).ToList();
		if (entered.Count > 0)
		{
			entries.Add((rank.Hours[entered[0]], w.Runs("WIKI_DAY_ENTERED", "Entered service: $WHO$.",
				("WHO", Some(w, entered.Select(row => Leader(r, rank[row, CWikiRecord.C(rank, "leader")])))))));
		}
		var gone = Rows(left).Where(row => LeaderRowVisible(left[row, CWikiRecord.C(left, "leader")], left.Hours[row])).ToList();
		if (gone.Count > 0)
		{
			entries.Add((left.Hours[gone[0]], w.Runs("WIKI_YEAR_LEFT", "Left service: $WHO$.", ("WHO", Some(w, gone.Select(row => Leader(r, left[row, CWikiRecord.C(left, "leader")])))))));
		}

		// The battles begun and ended: those whose first engagement began that day, and those whose last ended on it.
		var begun = r.AllBattles().Where(b => In(r.Eng(b).Start) && (!restricted || access!.IsBattleVisible(b))).ToList();
		var over = r.AllBattles().Where(b => r.BattleOver(b) && In(r.BattleEnd(b)) && (!restricted || access!.IsBattleVisible(b))).ToList();
		long menLost = CWikiRecord.Men(begun.Where(b => !restricted || access!.BattleAccess(b) != EWikiBattleAccess.PublicSummary).Sum(r.LandStrengthLost));

		// The provinces that changed hands, by who took them from whom.
		CPlaythroughTable control = r.T("province_controller");
		var hands = Rows(control).GroupBy(row => (To: r.Text(control[row, CWikiRecord.C(control, "to")]), From: r.Text(control[row, CWikiRecord.C(control, "from")])))
			.Select(g => (g.Key.To, g.Key.From, Provinces: g.Select(row => control[row, CWikiRecord.C(control, "province")]).Distinct().ToList()))
			.OrderByDescending(x => x.Provinces.Count).ThenBy(x => x.To, StringComparer.Ordinal).ThenBy(x => x.From, StringComparer.Ordinal).ToList();
		int changed = Rows(control).Select(row => control[row, CWikiRecord.C(control, "province")]).Distinct().Count();

		// The divisions, wings and fleets lost, by the memorial's rule: not those an event removed or a rising's dispersing,
		// nor the AI's units of nothing.
		CPlaythroughTable removed = r.T("unit_removed");
		var lost = Rows(removed).Where(row => CWikiFallen.Lost((EUnitRemoval)removed[row, CWikiRecord.C(removed, "reason")])
			&& r.HeldAny(removed[row, CWikiRecord.C(removed, "unit")])
			&& (!restricted || (access!.IsUnitKnown(removed[row, CWikiRecord.C(removed, "unit")])
				&& (r.Text(removed[row, CWikiRecord.C(removed, "owner")]) is var owner && (owner.Length == 0 || access.HasFullCountryAccess(owner) || removed.Hours[row] <= access.KnownUpToHour(owner)))))).ToList();

		// The lead: the day among the playthrough's, then what it saw - each clause only where it says something.
		page.Lead.AddRange(Plain(today
			? w.Text("WIKI_DAY_LEAD_TODAY", "$DATE$ is the day the playthrough has reached.", ("DATE", w.Date(date)))
			: day == first
				? w.Text("WIKI_DAY_LEAD_FIRST", "$DATE$ was the first day of the playthrough.", ("DATE", w.Date(date)))
				: w.Text("WIKI_DAY_LEAD", "$DATE$ was the $NTH$ day of the playthrough.", ("DATE", w.Date(date)), ("NTH", w.Ordinal(day - first + 1).ToLowerInvariant()))));
		var clauses = new List<string>();
		if (warsBegun > 0)
		{
			clauses.Add(w.Text("WIKI_YEAR_WARS_BEGUN", "the outbreak of $N$", ("N", w.Counted(warsBegun, "WIKI_N_WARS", "war", "wars"))));
		}
		if (warsEnded > 0)
		{
			clauses.Add(w.Text("WIKI_YEAR_WARS_ENDED", "the end of $N$", ("N", w.Counted(warsEnded, "WIKI_N_WARS", "war", "wars"))));
		}
		if (begun.Count > 0)
		{
			clauses.Add(w.Text("WIKI_YEAR_BATTLES", "$N$ begun", ("N", w.Counted(begun.Count, "WIKI_N_BATTLES", "battle", "battles"))));
		}
		if (over.Count > 0)
		{
			// The battles its table lists as ended, which the lead once left unsaid.
			clauses.Add(w.Text("WIKI_DAY_BATTLES_ENDED", "$N$ ended", ("N", w.Counted(over.Count, "WIKI_N_BATTLES", "battle", "battles"))));
		}
		if (changed > 0)
		{
			clauses.Add(w.Text("WIKI_DAY_CHANGED", "$N$ change hands", ("N", w.Counted(changed, "WIKI_N_PROVINCES", "province", "provinces"))));
		}
		if (formed > 0)
		{
			clauses.Add(w.Text("WIKI_YEAR_POCKETS", "$N$ formed", ("N", w.Counted(formed, "WIKI_N_POCKETS", "encirclement", "encirclements"))));
		}
		if (lost.Count > 0)
		{
			clauses.Add(w.Text("WIKI_DAY_UNITS_LOST", "$N$ lost", ("N", w.Counted(lost.Count, "WIKI_N_UNITS", "unit", "units"))));
		}
		if (clauses.Count > 0)
		{
			page.Lead.Add(CWikiRun.Plain(" " + CWikiWords.Capital(w.Text(today ? "WIKI_DAY_SAW_TODAY" : "WIKI_YEAR_SAW", today ? "So far it has seen $WHAT$." : "It saw $WHAT$.",
				("WHAT", w.And(clauses))))));
		}
		else if (entries.Count == 0 && over.Count == 0)
		{
			page.Lead.Add(CWikiRun.Plain(" " + w.Text(today ? "WIKI_DAY_QUIET_TODAY" : "WIKI_DAY_QUIET", today ? "Nothing the record keeps has happened on it yet." : "Nothing the record keeps happened on it.")));
		}

		AddEvents(r, page, entries);
		AddBattles(r, page, begun, over, menLost, access);
		AddHands(r, page, hands, changed, today);
		AddLost(r, page, lost, removed);
		return page;
	}

	/// <summary>The day's events in a timeline, by the hour.</summary>
	private static void AddEvents(CWikiRecord r, CWikiPage page, List<(long Hour, List<CWikiRun> Runs)> entries)
	{
		CWikiWords w = r.Words;
		const long H = CGameState.HoursPerDay;
		// Events, by the hour.
		if (entries.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_YEAR_SECTION_EVENTS", "Events"));
			var timeline = new CWikiTimeline();
			timeline.Entries.AddRange(entries.OrderBy(e => e.Hour).Select(e => new CWikiEntry(string.Create(CultureInfo.InvariantCulture, $"{e.Hour % H:00}:00"), e.Runs)));
			section.Blocks.Add(new CWikiBlock { Timeline = timeline });
			page.Sections.Add(section);
		}
	}

	/// <summary>The battles begun on the day and those ended on it, each a table.</summary>
	private static void AddBattles(CWikiRecord r, CWikiPage page, List<int> begun, List<int> over, long menLost, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		bool SummaryOnly(int b) => access is { FullAccess: false } && access.BattleAccess(b) == EWikiBattleAccess.PublicSummary;
		// Battles: begun, the bloodiest first, and ended.
		if (begun.Count + over.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			if (begun.Count > 0)
			{
				var table = new CWikiTable { Cap = Cap };
				table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_KIND", "Kind"), false), (w.Text("WIKI_COL_ATTACKER", "Attacker"), false),
					(w.Text("WIKI_COL_DEFENDER", "Defender"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
				foreach (int b in begun.OrderByDescending(r.LandMenLost).ThenBy(b => b))
				{
					table.Rows.Add((new List<List<CWikiRun>> { Battle(r, b), Plain(CWikiWords.Capital(CWikiWarPage.KindName(w, r.Eng(b).Kind))),
						CWikiWarPage.FlagCell(r, r.CampCountries(b, 1).FirstOrDefault() ?? ""), CWikiWarPage.FlagCell(r, r.CampCountries(b, 2).FirstOrDefault() ?? ""),
						Plain(r.BattleDates(b)), Plain(!SummaryOnly(b) && r.LandMenLost(b) > 0 && !r.LossesOpen(b) ? CWikiWords.Figure(r.LandMenLost(b)) : "–") }, false));
				}
				section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_DAY_BEGUN", "Begun ($N$)", ("N", CWikiWords.Figure(begun.Count))), Table = table,
					Hint = menLost > 0 ? w.Text("WIKI_NOTE_DAY_BEGUN", "Men lost: on land, in all the battle's engagements to date; a point of a brigade's strength is a hundred men.") : null });
			}
			if (over.Count > 0)
			{
				var table = new CWikiTable { Cap = Cap };
				table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_VICTOR", "Victor"), false),
					(w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
				foreach (int b in over.OrderByDescending(r.LandMenLost).ThenBy(b => b))
				{
					int victor = r.Victor(b);
					table.Rows.Add((new List<List<CWikiRun>> { Battle(r, b), Plain(r.BattleDates(b)),
						victor == 0 ? Plain(w.Text("WIKI_INCONCLUSIVE", "Inconclusive")) : CWikiWarPage.FlagCell(r, r.CampCountries(b, victor).FirstOrDefault() ?? ""),
						Plain(!SummaryOnly(b) && r.LandMenLost(b) > 0 && !r.LossesOpen(b) ? CWikiWords.Figure(r.LandMenLost(b)) : "–") }, false));
				}
				section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_DAY_ENDED", "Ended ($N$)", ("N", CWikiWords.Figure(over.Count))), Table = table });
			}
			page.Sections.Add(section);
		}
	}

	/// <summary>The provinces that changed hands on the day, by who took them from whom.</summary>
	private static void AddHands(CWikiRecord r, CWikiPage page, List<(string To, string From, List<int> Provinces)> hands, int changed, bool today)
	{
		CWikiWords w = r.Words;
		// The provinces that changed hands: a row a taker and a giver, its provinces, the most valuable named.
		if (hands.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DAY_SECTION_HANDS", "Changes of hands"));
			var table = new CWikiTable { Cap = Cap };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_TAKEN_BY", "Taken by"), false), (w.Text("WIKI_COL_FROM", "From"), false),
				(w.Text("WIKI_COL_PROVINCES", "Provinces"), true), (w.Text("WIKI_COL_FOREMOST", "Foremost"), false) });
			foreach ((string taker, string giver, List<int> provinces) in hands)
			{
				int best = provinces.OrderByDescending(p => p < r.State.Provinces.Count ? r.State.Province(p).Points : 0).ThenBy(p => p).First();
				table.Rows.Add((new List<List<CWikiRun>> { CWikiWarPage.FlagCell(r, taker), CWikiWarPage.FlagCell(r, giver), Plain(CWikiWords.Figure(provinces.Count)), Province(r, best) }, false));
			}
			// Mid-sentence today's count is not capitalised, and one province has changed hands, not have.
			string counted = w.Counted(changed, "WIKI_N_PROVINCES", "province", "provinces");
			section.Text(today
				? w.Runs(changed == 1 ? "WIKI_DAY_HANDS_TODAY_ONE" : "WIKI_DAY_HANDS_TODAY", changed == 1 ? "So far today $N$ has changed hands." : "So far today $N$ have changed hands.",
					("N", Plain(counted)))
				: w.Runs("WIKI_DAY_HANDS", "$N$ changed hands that day.", ("N", Plain(CWikiWords.Capital(counted)))));
			section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_DAY_HANDS",
				"Each change of control, by the country that took the province and the one that held it; a province taken twice that day counts in both rows. Foremost: its province of most victory points.") });
			page.Sections.Add(section);
		}
	}

	/// <summary>The divisions, wings and fleets lost on the day.</summary>
	private static void AddLost(CWikiRecord r, CWikiPage page, List<int> lost, CPlaythroughTable removed)
	{
		CWikiWords w = r.Words;
		// The units lost, divisions first.
		if (lost.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DAY_SECTION_LOST", "Units lost"));
			var table = new CWikiTable { Cap = Cap };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_UNIT", "Unit"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_PLACE", "Place"), false),
				(w.Text("WIKI_COL_FATE", "Fate"), false) });
			foreach (int row in lost.OrderBy(row => r.IsDivision(removed[row, CWikiRecord.C(removed, "unit")]) ? 0 : 1).ThenBy(row => row))
			{
				table.Rows.Add((new List<List<CWikiRun>> { Unit(r, removed[row, CWikiRecord.C(removed, "unit")]), CWikiWarPage.FlagCell(r, r.Text(removed[row, CWikiRecord.C(removed, "owner")])),
					Province(r, removed[row, CWikiRecord.C(removed, "province")]),
					Plain(CWikiWords.Capital(CWikiOobPage.GoneWords(w, (EUnitRemoval)removed[row, CWikiRecord.C(removed, "reason")]))) }, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table, Hint = w.Text("WIKI_NOTE_DAY_LOST",
				"Losses as the memorial counts them: not units merged, disbanded or removed by an event, nor a rising's units as it ends.") });
			page.Sections.Add(section);
		}
	}

	/// <summary>The names a list gives before "and so many others".</summary>
	private const int Named = 4;

	/// <summary>Names in a list, the first four and then how many others: "A, B, C, D and 12 others".</summary>
	private static List<CWikiRun> Some(CWikiWords w, IEnumerable<List<CWikiRun>> all)
	{
		var names = all.ToList();
		if (names.Count <= Named + 1)
		{
			return List(w, names);
		}
		var shown = names.Take(Named).ToList();
		shown.Add(Plain(w.Counted(names.Count - Named, "WIKI_N_OTHERS", "other", "others")));
		return List(w, shown);
	}
}
