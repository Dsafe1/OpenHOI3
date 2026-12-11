using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A year of the playthrough, <c>wiki://year/1940</c> (<c>docs/mechanics/wiki.md</c>, section 4), as an encyclopedia's
/// "1940": a lead summing it, then its months, each a fold holding a timeline by day - wars begun and ended, annexations,
/// alliances joined, campaigns opened, its bloodiest battles and largest encirclements, firsts in technology, commanders
/// promoted and gone - and its categories; the years either side under its title.
/// </summary>
public static class CWikiYearPage
{
	/// <summary>The bloodiest battles of a year told in its months, those begun in it.</summary>
	private const int Bloodiest = 10;

	/// <summary>The largest encirclements of a year told in its months, those formed in it.</summary>
	private const int Largest = 5;

	/// <summary>Months that open as the page shows: every one for a year of this many entries or fewer, else none.</summary>
	private const int AllOpenUpTo = 80;

	/// <summary>The names a day's entry gives before "and N others".</summary>
	private const int Named = 4;

	/// <summary>The first and last years of the playthrough: the record's first day's, and today's.</summary>
	public static (int First, int Last) Years(CWikiRecord r) => (CWikiRecord.DateOf(r.Began).Year, r.Today.Year);

	/// <summary>Every year of the playthrough, each a link to its page: "1936 · 1937 · 1938".</summary>
	public static List<CWikiRun> YearLinks(CWikiRecord r)
	{
		(int first, int last) = Years(r);
		var runs = new List<CWikiRun>();
		for (int year = first; year <= last; year++)
		{
			if (runs.Count > 0)
			{
				runs.Add(CWikiRun.Plain(" · "));
			}
			runs.Add(new CWikiRun(year.ToString(CultureInfo.InvariantCulture), CWikiAddress.OfYear(year)));
		}
		return runs;
	}

	public static CWikiPage? Build(CWikiCategories categories, string id, CWikiAccess? access = null)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		bool restricted = access is { FullAccess: false };
		(int first, int last) = Years(r);
		if (!int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out int year) || year < first || year > last)
		{
			return null;
		}
		bool now = year == last;
		string label = year.ToString(CultureInfo.InvariantCulture);
		bool In(long hour) => hour >= 0 && CWikiRecord.DateOf(hour).Year == year;
		var page = new CWikiPage(CWikiAddress.OfYear(year), label)
		{
			Kind = w.Text("WIKI_KIND_YEAR", "Year"),		};
		// The years either side, as an encyclopedia's year has them under its title.
		var near = new List<CWikiRun>();
		if (year > first)
		{
			near.Add(new CWikiRun("← " + (year - 1).ToString(CultureInfo.InvariantCulture), CWikiAddress.OfYear(year - 1)));
		}
		if (year < last)
		{
			if (near.Count > 0)
			{
				near.Add(CWikiRun.Plain(" · "));
			}
			near.Add(new CWikiRun((year + 1).ToString(CultureInfo.InvariantCulture) + " →", CWikiAddress.OfYear(year + 1)));
		}
		if (near.Count > 0)
		{
			page.Hatnotes.Add(near);
		}
		page.Hatnotes.Add(w.Runs("WIKI_YEAR_RECORDS_HATNOTE", "For the year's leading commanders, units and countries, see $LINK$.",
			("LINK", new List<CWikiRun> { new(CWikiRecordsPage.YearTitle(w, year), CWikiRecordsPage.Address(label)) })));

		const int Standing = 0, Fighting = 1, Science = 2, Service = 3;
		var entries = new List<(long Hour, int Order, List<CWikiRun> Runs)>();
		static long Day(long hour) => hour / CGameState.HoursPerDay;

		CPlaythroughTable started = r.T("war_started"), endedWars = r.T("war_ended"), annexed = r.T("annexed"), faction = r.T("faction");
		int warsBegun = 0, warsEnded = 0, annexations = 0;
		for (int row = 0; row < started.Count; row++)
		{
			if (In(started.Hours[row]))
			{
				warsBegun++;
				string a = r.Text(started[row, CWikiRecord.C(started, "attacker")]), d = r.Text(started[row, CWikiRecord.C(started, "defender")]);
				entries.Add((started.Hours[row], Standing, Strong(w.Runs("WIKI_YEAR_WAR_BEGAN", "The $WAR$ broke out: $A$ went to war with $B$.",
					("WAR", War(r, started[row, CWikiRecord.C(started, "war")])), ("A", Prose(r, a)), ("B", Prose(r, d))))));
			}
		}
		// Alliances, non-aggression pacts and guarantees made and ended, war goals enforced, governments in exile - within an
		// hour before the war's end, which the goal that annexed or exiled a country brought about.
		var yearStart = new CDate(year, 1, 1).DayNumber * (long)CGameState.HoursPerDay;
		foreach (var (hour, runs) in CWikiPacts.Happenings(r, yearStart, new CDate(year + 1, 1, 1).DayNumber * (long)CGameState.HoursPerDay - 1, year: true))
		{
			entries.Add((hour, Standing, runs));
		}
		for (int row = 0; row < endedWars.Count; row++)
		{
			// A war the record found over ended on no day of its own (CWikiRecord.EndSeen).
			if (In(endedWars.Hours[row]) && CWikiRecord.EndSeen(endedWars, row))
			{
				warsEnded++;
				entries.Add((endedWars.Hours[row], Standing, Strong(w.Runs("WIKI_YEAR_WAR_ENDED", "The $WAR$ ended.", ("WAR", War(r, endedWars[row, CWikiRecord.C(endedWars, "war")]))))));
			}
		}
		// An annexation a war goal's sentence tells is counted, and not told again, as on the war's page.
		var goals = CWikiPacts.Goals(r);
		for (int row = 0; row < annexed.Count; row++)
		{
			if (In(annexed.Hours[row]))
			{
				annexations++;
				string country = r.Text(annexed[row, CWikiRecord.C(annexed, "country")]);
				if (!CWikiPacts.AnnexedByGoal(goals, country, annexed.Hours[row]))
				{
					entries.Add((annexed.Hours[row], Standing, Strong(Capitalised(w.Runs("WIKI_NEWS_ANNEXED", "$C$ was annexed by $BY$.",
						("C", Prose(r, country)), ("BY", Prose(r, r.Text(annexed[row, CWikiRecord.C(annexed, "by")]))))))));
				}
			}
		}
		for (int row = 0; row < faction.Count; row++)
		{
			string to = r.Text(faction[row, CWikiRecord.C(faction, "to")]);
			// A country's alliance as the record began is no joining: the rows of the record's first day are its start.
			if (In(faction.Hours[row]) && to.Length > 0 && !r.AtStart(faction.Hours[row]))
			{
				entries.Add((faction.Hours[row], Standing, Capitalised(w.Runs("WIKI_YEAR_JOINED", "$C$ joined the $F$.",
					("C", Prose(r, r.Text(faction[row, CWikiRecord.C(faction, "country")]))), ("F", Plain(w.Game(to)))))));
			}
		}

		// The campaigns opened, each with its first battle.
		for (int war = 1; war <= r.State.Wars.Count; war++)
		{
			foreach (CWikiCampaign c in r.AllCampaigns(war).Where(c => In(c.Engagements[0].Start) && (!restricted || access!.IsCampaignVisible(c.Id))))
			{
				int firstBattle = restricted ? c.Battles.FirstOrDefault(access!.IsBattleVisible, c.Battles[0]) : c.Battles[0];
				entries.Add((c.Engagements[0].Start, Fighting, w.Runs("WIKI_YEAR_CAMPAIGN", "The $CAMPAIGN$ opened with the $BATTLE$.",
					("CAMPAIGN", CWikiBattlesPage.CampaignLink(r, c)), ("BATTLE", Battle(r, firstBattle)))));
			}
		}

		// The year's battles: those begun in it. Its bloodiest on land are told at their first day.
		var battles = r.AllBattles().Where(b => In(r.Eng(b).Start) && (!restricted || access!.IsBattleVisible(b))).ToList();
		var land = battles.Where(b => r.Eng(b).Kind == ECombatKind.Land).ToList();
		long menLost = CWikiRecord.Men(land.Where(b => !restricted || access!.BattleAccess(b) != EWikiBattleAccess.PublicSummary).Sum(r.LandStrengthLost));
		var bloodiest = land.Where(b => r.LandMenLost(b) > 0 && (!restricted || access!.BattleAccess(b) != EWikiBattleAccess.PublicSummary)).OrderByDescending(r.LandMenLost).ThenBy(b => b).Take(Bloodiest).ToList();
		foreach (int b in bloodiest)
		{
			entries.Add((r.Eng(b).Start, Fighting, w.Runs(r.BattleOver(b) ? "WIKI_YEAR_BATTLE" : "WIKI_YEAR_BATTLE_GOING",
				r.BattleOver(b) ? "The $B$ began; it cost $N$." : "The $B$ began; it has cost $N$ so far.",
				("B", Battle(r, b)), ("N", Plain(w.Counted(r.LandMenLost(b), "WIKI_N_MEN", "man", "men"))))));
		}

		// The largest encirclements formed in it.
		CPlaythroughTable pockets = r.T("pocket_started");
		var formed = Enumerable.Range(0, pockets.Count).Where(row => In(pockets[row, CWikiRecord.C(pockets, "formed")])
			&& (!restricted || access!.IsPocketVisible(pockets[row, CWikiRecord.C(pockets, "pocket")]))).ToList();
		foreach (int row in formed.OrderByDescending(row => pockets[row, CWikiRecord.C(pockets, "men")]).ThenBy(row => row).Take(Largest))
		{
			var pocket = new CWikiAddress(EWikiKind.Pocket, pockets[row, CWikiRecord.C(pockets, "pocket")].ToString(CultureInfo.InvariantCulture));
			entries.Add((pockets[row, CWikiRecord.C(pockets, "formed")], Fighting, Capitalised(w.Runs("WIKI_YEAR_POCKET", "$N$ of $C$ were encircled in the $POCKET$.",
				("N", Plain(w.Counted(pockets[row, CWikiRecord.C(pockets, "men")], "WIKI_N_MEN", "man", "men"))), ("C", Prose(r, r.Text(pockets[row, CWikiRecord.C(pockets, "country")]))),
				("POCKET", new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), pocket) })))));
		}

		// Firsts in technology: a level no country held at the start or had reached before (CWikiFirsts), of what the research
		// screen shows; a country's firsts of a day one entry.
		var firsts = new List<(long Hour, string Tag, string Said)>();
		foreach (CWikiFirsts.CFirst made in CWikiFirsts.All(r).Where(f => In(f.Hour) && CWikiCountryPage.Shown(r, f.Technology)
			&& (!restricted || access!.HasFullCountryAccess(f.Tag) || f.Hour <= access.KnownUpToHour(f.Tag))))
		{
			var declared = r.State.Technologies[made.Technology];
			firsts.Add((made.Hour, made.Tag, w.Game(declared.Name) + (declared.MaxLevel == 1 ? "" : " " + made.Level)));
		}
		foreach (var day in firsts.GroupBy(f => (Day(f.Hour), f.Tag)))
		{
			var said = day.Select(f => f.Said).Distinct().ToList();
			entries.Add((day.First().Hour, Science, Capitalised(w.Runs("WIKI_YEAR_FIRST_TECH", "$C$ was the first in the world to research $TECH$.",
				("C", Prose(r, day.Key.Tag)), ("TECH", Plain(w.And(said)))))));
		}

		// Commanders promoted and gone, a day's one entry each.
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
		string RankName(int leader, int number) => r.State.Leaders.TryGetValue(leader, out var l)
			? w.Game((l.Type switch { ELeaderType.Sea => "SEA_RANK", ELeaderType.Air => "AIR_RANK", _ => "LAND_RANK" }) + number) : "";
		// Not the ranks the game's first week sets, as its first days shape the forces: those are no promotions.
		long settled = r.Began + 7 * CGameState.HoursPerDay;
		var promoted = Enumerable.Range(0, rank.Count).Where(row => In(rank.Hours[row]) && rank.Hours[row] >= settled && rank[row, CWikiRecord.C(rank, "from")] > 0
			&& rank[row, CWikiRecord.C(rank, "to")] > rank[row, CWikiRecord.C(rank, "from")]
			&& LeaderRowVisible(rank[row, CWikiRecord.C(rank, "leader")], rank.Hours[row])).ToList();
		foreach (var day in promoted.GroupBy(row => Day(rank.Hours[row])))
		{
			var who = day.Select(row => (Leader: rank[row, CWikiRecord.C(rank, "leader")], To: rank[row, CWikiRecord.C(rank, "to")]))
				.Select(x => Join(Leader(r, x.Leader), Plain(w.Text("WIKI_YEAR_TO_RANK", " (to $RANK$)", ("RANK", RankName(x.Leader, x.To)))))).ToList();
			entries.Add((rank.Hours[day.First()], Service, w.Runs("WIKI_YEAR_PROMOTED", "Promoted: $WHO$.", ("WHO", Some(w, who)))));
		}
		var gone = Enumerable.Range(0, left.Count).Where(row => In(left.Hours[row])
			&& LeaderRowVisible(left[row, CWikiRecord.C(left, "leader")], left.Hours[row])).ToList();
		foreach (var day in gone.GroupBy(row => Day(left.Hours[row])))
		{
			var who = day.Select(row => Leader(r, left[row, CWikiRecord.C(left, "leader")])).ToList();
			entries.Add((left.Hours[day.First()], Service, w.Runs("WIKI_YEAR_LEFT", "Left service: $WHO$.", ("WHO", Some(w, who)))));
		}

		// The lead: what kind of year, then its sum - each clause only where it says something.
		page.Lead.AddRange(Plain(now
			? w.Text("WIKI_YEAR_LEAD_NOW", "$YEAR$ is the year the playthrough has reached, as of $DATE$.", ("YEAR", label), ("DATE", w.Date(r.Today)))
			: year == first
				? r.BeganLate
					? w.Text("WIKI_YEAR_LEAD_FIRST_LATE", "$YEAR$ was the first year of the chronicle, which began on $DATE$.", ("YEAR", label), ("DATE", w.Date(r.Began)))
					: w.Text("WIKI_YEAR_LEAD_FIRST", "$YEAR$ was the first year of the playthrough, which began on $DATE$.", ("YEAR", label), ("DATE", w.Date(r.Began)))
				: r.BeganLate
					? w.Text("WIKI_YEAR_LEAD_LATE", "$YEAR$ was the $NTH$ year of the chronicle.", ("YEAR", label), ("NTH", w.Ordinal(year - first + 1).ToLowerInvariant()))
					: w.Text("WIKI_YEAR_LEAD", "$YEAR$ was the $NTH$ year of the playthrough.", ("YEAR", label), ("NTH", w.Ordinal(year - first + 1).ToLowerInvariant()))));
		var clauses = new List<string>();
		// Noun phrases, which "It saw" and "So far it has seen" both take.
		if (warsBegun > 0)
		{
			clauses.Add(w.Text("WIKI_YEAR_WARS_BEGUN", "the outbreak of $N$", ("N", w.Counted(warsBegun, "WIKI_N_WARS", "war", "wars"))));
		}
		if (warsEnded > 0)
		{
			clauses.Add(w.Text("WIKI_YEAR_WARS_ENDED", "the end of $N$", ("N", w.Counted(warsEnded, "WIKI_N_WARS", "war", "wars"))));
		}
		if (battles.Count > 0)
		{
			// The cost in brackets: in a list, "costing 274,179 men on land and seven encirclements formed" read as if the
			// battles had cost the encirclements.
			clauses.Add(menLost > 0
				? w.Text("WIKI_YEAR_BATTLES_MEN", "$N$ begun ($M$ lost on land)",
					("N", w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles")), ("M", w.Counted(menLost, "WIKI_N_MEN", "man", "men")))
				: w.Text("WIKI_YEAR_BATTLES", "$N$ begun", ("N", w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles"))));
		}
		if (annexations > 0)
		{
			clauses.Add(w.Text("WIKI_YEAR_ANNEXED", "$N$ annexed", ("N", w.Counted(annexations, "WIKI_N_COUNTRIES", "country", "countries"))));
		}
		if (formed.Count > 0)
		{
			clauses.Add(w.Text("WIKI_YEAR_POCKETS", "$N$ formed", ("N", w.Counted(formed.Count, "WIKI_N_POCKETS", "encirclement", "encirclements"))));
		}
		if (clauses.Count > 0)
		{
			page.Lead.Add(CWikiRun.Plain(" " + CWikiWords.Capital(w.Text(now ? "WIKI_YEAR_SAW_NOW" : "WIKI_YEAR_SAW", now ? "So far it has seen $WHAT$." : "It saw $WHAT$.",
				("WHAT", w.And(clauses))))));
		}
		if (bloodiest.Count > 0)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			page.Lead.AddRange(w.Runs("WIKI_YEAR_BLOODIEST", "Its bloodiest battle was the $B$.", ("B", Battle(r, bloodiest[0]))));
		}

		// By month: a fold a month, a timeline by day.
		if (entries.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_YEAR_SECTION_EVENTS", "Events"));
			var ordered = entries.OrderBy(e => Day(e.Hour)).ThenBy(e => e.Order).ThenBy(e => e.Hour).ToList();
			foreach (var month in ordered.GroupBy(e => CWikiRecord.DateOf(e.Hour).Month))
			{
				var timeline = new CWikiTimeline();
				timeline.Entries.AddRange(month.Select(e => new CWikiEntry(CWikiWords.DayMonth(w, e.Hour), e.Runs)
					{ WhenLink = CWikiDayPage.AddressOf((int)(e.Hour / CGameState.HoursPerDay)) }));
				var fold = new CWikiFold
				{
					Label = w.Month(month.Key),
					Count = w.Counted(timeline.Entries.Count, "WIKI_N_ENTRIES", "entry", "entries"),
					Open = ordered.Count <= AllOpenUpTo,
				};
				fold.Blocks.Add(new CWikiBlock { Timeline = timeline });
				section.Blocks.Add(new CWikiBlock { Fold = fold });
			}
			page.Sections.Add(section);
		}

		// Its categories: the year's battles, wars, annexations, losses - those with a member.
		var see = new CWikiList();
		foreach (string key in new[] { "battles-", "wars-", "annexed-", "lost-", "sunk-", "left-", "events-", "decisions-" }.Select(k => k + label))
		{
			int count = categories.Members(key, access).Count;
			if (count > 0)
			{
				see.Items.Add(new List<CWikiRun> { new(categories.Title(key)!, new CWikiAddress(EWikiKind.Category, key)),
					new(" (" + CWikiWords.Figure(count) + ")", Muted: true) });
			}
		}
		if (see.Items.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_SECTION_SEE_ALSO", "See also"));
			section.Blocks.Add(new CWikiBlock { List = see });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>Names in a list, the first few and then how many others: "A, B, C, D and 12 others".</summary>
	private static List<CWikiRun> Some(CWikiWords w, List<List<CWikiRun>> names)
	{
		if (names.Count <= Named + 1)
		{
			return List(w, names);
		}
		var shown = names.Take(Named).ToList();
		shown.Add(Plain(w.Counted(names.Count - Named, "WIKI_N_OTHERS", "other", "others")));
		return List(w, shown);
	}
}
