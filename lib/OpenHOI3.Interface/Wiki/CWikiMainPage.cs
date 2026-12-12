using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The main page, <c>wiki://main</c> (<c>docs/mechanics/wiki.md</c>, section 4), as an encyclopedia's front page: a
/// welcome with the count of its articles, a featured battle, what is in the news, what happened on this day in the
/// years before, a few things the reader may not know; and in its boxes the wars and the great powers.
/// </summary>
public static class CWikiMainPage
{
	/// <summary>How far back the news reaches: two months.</summary>
	private const long NewsHours = 60 * CGameState.HoursPerDay;

	/// <summary>A battle worth featuring: fought over two engagements or more, or with a thousand men lost or more.</summary>
	private const int FeaturedEngagements = 2;

	private const long FeaturedMen = 1000;

	/// <summary>A battle on this day in an earlier year: on land, with 500 men lost or more.</summary>
	private const long OnThisDayMen = 500;

	/// <summary>At most this many things the reader may not know, each with a figure above <see cref="DidYouKnowLeast"/>.</summary>
	private const int DidYouKnowMost = 5;

	private const long DidYouKnowLeast = 2;

	/// <summary>
	/// The main page of <paramref name="r"/>, every item on it as <paramref name="sight"/> tells it: as the record stands,
	/// or - under the Wiki's fog of war - each as of the day its own page is seen at, and none the reader may not know yet
	/// (<c>wiki.md</c>, section 10, <i>The main page</i>).
	/// </summary>
	public static CWikiPage Build(CWikiRecord r, string player, CWikiMainSight sight)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable ended = r.T("battle_ended"), created = r.T("unit_created"), units = r.T("battle_unit"), wars = r.T("war_started"),
			warsEnded = r.T("war_ended"), annexed = r.T("annexed"), pockets = r.T("pocket_started");
		var battles = r.AllBattles().ToList();
		bool restricted = sight.Restricted;
		// Restricted, a commander's engagements and a unit's battles are those its own page holds: the rows by its day.
		var leaderHours = new Dictionary<int, long>();
		long LeaderHour(int l) => leaderHours.TryGetValue(l, out long h) ? h : leaderHours[l] = sight.Hour(CWikiMainSight.Leader(l));
		var leaders = new Dictionary<int, int>();
		for (int row = 0; row < ended.Count; row++)
		{
			foreach (string column in new[] { "attacker_leader", "defender_leader" })
			{
				int l = ended[row, CWikiRecord.C(ended, column)];
				if (l != 0 && (!restricted || ended.Hours[row] <= LeaderHour(l)))
				{
					leaders[l] = leaders.GetValueOrDefault(l) + 1;
				}
			}
		}
		var unitBattles = new Dictionary<int, int>();
		for (int row = 0; row < units.Count; row++)
		{
			int u = units[row, CWikiRecord.C(units, "unit")];
			if (!restricted || units.Hours[row] <= sight.UnitHour(u))
			{
				unitBattles[u] = unitBattles.GetValueOrDefault(u) + 1;
			}
		}

		var page = new CWikiPage(CWikiAddress.Main, w.Text("WIKI_MAIN_TITLE", "Welcome to the Wiki"))
		{
			Kind = w.Text("WIKI_KIND_MAIN", "Main page"),
			From = w.Runs("WIKI_MAIN_FROM", "The encyclopedia of $YOUR$ playthrough.",
				("YOUR", new List<CWikiRun> { new(w.Text("WIKI_MAIN_YOUR", "your")) { Italic = true } })),
			LeadCentred = true,
			TitleCentred = true,
		};
		// The lead: two centred lines, the record's counts and then today with the country played - none in a game watched.
		int countries = CWikiCountriesPage.Of(r).Count;
		// Restricted, what the reader may open: the wars, battles and units each held by the day its page is seen at.
		int warCount = restricted ? Enumerable.Range(1, r.State.Wars.Count).Count(war => CWikiAsOf.WarBegun(r, war) && sight.Knows(CWikiMainSight.War(war)))
			: CWikiAsOf.Wars(r);
		int battleCount = restricted ? battles.Count(b => sight.Knows(CWikiMainSight.Battle(b))) : battles.Count;
		int unitCount = created.Count;
		if (restricted)
		{
			int unitColumn = CWikiRecord.C(created, "unit");
			unitCount = Enumerable.Range(0, created.Count).Count(row => created.Hours[row] <= sight.UnitHour(created[row, unitColumn]));
		}
		page.Lead.AddRange(w.Runs("WIKI_MAIN_LEAD", "$W$ · $B$ · $L$ · $U$ · $C$",
			("W", Plain(w.Counted(warCount, "WIKI_N_WARS", "war", "wars", none: true))), ("B", Plain(w.Counted(battleCount, "WIKI_N_BATTLES", "battle", "battles", none: true))),
			("L", Plain(w.Counted(leaders.Count, "WIKI_N_COMMANDERS_IN_BATTLE", "commander who led in battle", "commanders who led in battle", none: true))),
			("U", Plain(w.Counted(unitCount, "WIKI_N_UNITS", "unit", "units", none: true))), ("C", Plain(w.Counted(countries, "WIKI_N_COUNTRIES", "country", "countries", none: true)))));
		page.Lead.AddRange(Plain("\n" + w.Date(r.Today)));
		if (player.Length > 0)
		{
			page.Lead.AddRange(w.Runs("WIKI_MAIN_PLAYER", " · Player: $COUNTRY$", ("COUNTRY", Country(r, player))));
		}
		// A record begun at a load - the rule to collect statistics turned on for a save without one - knows nothing before it.
		if (r.BeganLate)
		{
			page.Lead.AddRange(Plain("\n" + w.Text("WIKI_MAIN_BEGINS_LATE", "This chronicle begins on $DATE$; what happened in the game before it is not recorded.",
				("DATE", w.Date(r.Began)))));
		}

		var left = new List<CWikiSection>();
		var right = new List<CWikiSection>();

		// The featured battle: the bloodiest on land, if it was more than a skirmish. Battles still being fought have no
		// end to tell: the featured battle, the news and the longest are of those over.
		// Restricted, those over by the day each is seen at: a battle over then is over now, its engagements and losses the
		// same (CWikiRecord.BattleOverAt), so it is ranked by its figures as they stand and told from the record of its day.
		var finished = restricted ? battles.Where(b => r.BattleOverAt(b) <= sight.Hour(CWikiMainSight.Battle(b))).ToList() : battles.Where(r.BattleOver).ToList();
		CWikiRecord Of(int battle) => sight.At(CWikiMainSight.Battle(battle));
		int featured = finished.Where(b => r.Eng(b).Kind == ECombatKind.Land).OrderByDescending(r.LandMenLost).FirstOrDefault();
		if (featured != 0 && r.EngagementsOf(featured).Count < FeaturedEngagements && r.LandMenLost(featured) < FeaturedMen)
		{
			featured = 0;
		}
		if (featured != 0)
		{
			CWikiRecord fr = Of(featured);
			var section = new CWikiSection(w.Text("WIKI_MAIN_FEATURED", "From today's featured battle")) { Featured = true };
			var list = fr.EngagementsOf(featured);
			int victor = fr.Victor(featured);
			List<string> one = fr.CampCountries(featured, 1), other = fr.CampCountries(featured, 2);
			// The victory as the battle's own page words its result: the winning camp as the page names it - its countries'
			// adjectives each once, its faction's, or their names where both camps' are alike - and its grade.
			(CWikiCamp a, CWikiCamp b) = CWikiCampName.OfBattle(fr, featured);
			string result = victor == 0 ? "" : CWikiBattleGrade.Phrase(fr, featured, victor == 1 ? a : b);
			section.Text(w.Runs(one.Count > 1 || other.Count > 1 ? "WIKI_MAIN_FEATURED_SIDES_SINCE" : "WIKI_MAIN_FEATURED_TEXT_SINCE",
				one.Count > 1 || other.Count > 1
					? "The $NAME$, fought $DATES$ between $A$ on one side and $B$ on the other, was the bloodiest battle since $START$: $MEN$ men were lost in $N$$VICTOR$."
					: "The $NAME$, fought $DATES$ between $A$ and $B$, was the bloodiest battle since $START$: $MEN$ men were lost in $N$$VICTOR$.",
				("START", Plain(w.Date(r.Began))),
				("NAME", Battle(fr, featured)), ("DATES", Plain(w.Span(fr.Eng(list[0]).Start, list.Max(e => fr.Eng(e).End)))),
				("A", List(w, one.Take(3).Select(t => Prose(fr, t)))), ("B", List(w, other.Take(3).Select(t => Prose(fr, t)))),
				("MEN", Plain(CWikiWords.Figure(fr.LandMenLost(featured)))), ("N", Plain(w.Counted(list.Count, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))),
				("VICTOR", Plain(victor == 0 ? "" : w.Text("WIKI_MAIN_ENDED_IN", ", and it ended in $A$ $RESULT$", ("A", w.A(result)), ("RESULT", result))))));
			section.Text(new List<CWikiRun> { new(w.Text("WIKI_MAIN_FULL_ARTICLE", "Full article…"), new CWikiAddress(EWikiKind.Battle, featured.ToString())) });
			left.Add(section);
		}

		// Did you know: the largest pocket, the longest battle, the commander and the unit in most battles, the division
		// that marched furthest, the deadliest raider - each only where its figure says something and no other shares it,
		// and none of the featured battle or its place again.
		var know = new CWikiList();
		void Know(long figure, long second, List<CWikiRun> runs)
		{
			if (figure > DidYouKnowLeast && figure != second && know.Items.Count < DidYouKnowMost)
			{
				know.Items.Add(runs);
			}
		}
		static long Second(IEnumerable<long> figures) => figures.OrderByDescending(f => f).Skip(1).DefaultIfEmpty(-1).First();
		string that = w.Text("WIKI_DYK_THAT", "that");
		int pocketColumn = CWikiRecord.C(pockets, "pocket");
		// Restricted, the rows each held by its pocket's day.
		var pocketRows = Enumerable.Range(0, pockets.Count)
			.Where(row => !restricted || pockets.Hours[row] <= sight.Hour(CWikiMainSight.Pocket(pockets[row, pocketColumn]))).ToList();
		if (pocketRows.Count > 0)
		{
			int men = CWikiRecord.C(pockets, "men");
			int big = pocketRows.OrderByDescending(row => pockets[row, men]).First();
			if (featured == 0 || pockets[big, CWikiRecord.C(pockets, "province")] != r.Eng(featured).Province)
			{
				int pocket = pockets[big, pocketColumn];
				CWikiRecord pr = sight.At(CWikiMainSight.Pocket(pocket));
				Know(pockets[big, men], Second(pocketRows.Select(row => (long)pockets[row, men])),
					Join(Plain(w.Text("WIKI_DYK_POCKET", "… that the largest encirclement, the ")),
						new List<CWikiRun> { new(CWikiPocketPage.Name(pr, ReferenceEquals(pr, r) ? big : SameRow(r, pr, big, pocket)), new CWikiAddress(EWikiKind.Pocket, pocket.ToString())) },
						Plain(w.Text("WIKI_DYK_POCKET_2", ", trapped $N$ men?", ("N", CWikiWords.Figure(pockets[big, men]))))));
			}
		}
		if (finished.Count > 0)
		{
			long Days(int b) => r.BattleDays(b);
			int longest = finished.OrderByDescending(Days).First();
			if (longest != featured)
			{
				Know(Days(longest), Second(finished.Select(Days)), Join(Plain(w.Text("WIKI_DYK_LONGEST", "… that the ")), Battle(Of(longest), longest),
					Plain(w.Text("WIKI_DYK_LONGEST_SINCE", " lasted $N$, the longest since $START$?", ("N", w.Counted(Days(longest), "WIKI_N_DAYS", "day", "days")), ("START", w.Date(r.Began))))));
			}
		}
		if (leaders.Count > 0)
		{
			var top = leaders.OrderByDescending(p => p.Value).First();
			Know(top.Value, Second(leaders.Values.Select(v => (long)v)), Join(Plain("… " + that + " "), Leader(r, top.Key),
				Plain(w.Text("WIKI_DYK_LEADER", " led in $N$, more than any other commander?", ("N", w.Counted(top.Value, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))))));
		}
		if (unitBattles.Count > 0)
		{
			var top = unitBattles.OrderByDescending(p => p.Value).First();
			Know(top.Value, Second(unitBattles.Values.Select(v => (long)v)), Join(Plain("… " + that + " "), Unit(sight.At(sight.UnitDay(top.Key)), top.Key),
				Plain(w.Text("WIKI_DYK_UNIT", " fought in $N$, more than any other unit?", ("N", w.Counted(top.Value, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))))));
		}
		// Restricted, each division's road as its own page holds it, by its day.
		var marched = restricted ? r.DivisionKm(sight.UnitHour) : r.DivisionKm();
		if (marched.Count > 0)
		{
			static long Km(double km) => (long)Math.Round(km / 100) * 100;
			var top = marched.OrderByDescending(p => p.Value).First();
			Know(Km(top.Value), Second(marched.Values.Select(Km)), Join(Plain("… " + that + " "), Unit(sight.At(sight.UnitDay(top.Key)), top.Key),
				Plain(w.Text("WIKI_DYK_MARCH_SINCE", " has moved some $KM$ km since $START$, further than any other division?", ("KM", CWikiWords.Figure(Km(top.Value))), ("START", w.Date(r.Began))))));
		}
		CPlaythroughTable raids = r.T("convoy_raid");
		var raidRows = Enumerable.Range(0, raids.Count)
			.Where(row => !restricted || raids.Hours[row] <= sight.UnitHour(raids[row, CWikiRecord.C(raids, "unit")])).ToList();
		if (raidRows.Count > 0)
		{
			var raiders = raidRows.GroupBy(row => raids[row, CWikiRecord.C(raids, "unit")])
				.Select(g => (Unit: g.Key, Sunk: (long)g.Sum(row => raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
					+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")]))).OrderByDescending(x => x.Sunk).ToList();
			var raider = raiders[0];
			Know(raider.Sunk, Second(raiders.Select(x => x.Sunk)), Join(Plain("… " + that + " "), Unit(sight.At(sight.UnitDay(raider.Unit)), raider.Unit),
				Plain(w.Text("WIKI_DYK_RAIDER", " sank $N$, escorts and transports, more than any other raider?", ("N", w.Counted(raider.Sunk, "WIKI_N_CONVOY_SHIPS", "convoy ship", "convoy ships"))))));
		}
		// The stories' hooks first, drawn afresh each time the page is made (section 4b).
		know.Items.InsertRange(0, Stories.CWikiStoryBoxes.Hooks(r, StoryHooks, sight));
		if (know.Items.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_DID_YOU_KNOW", "Did you know…")) { Featured = true };
			section.Blocks.Add(new CWikiBlock { List = know });
			section.Text(Stories.CWikiStoryBoxes.More(w));
			left.Add(section);
		}

		// The wars, the latest first, each with its years.
		var warList = new CWikiTable { Fit = true };
		warList.Columns.AddRange(new[] { ("", false), ("", false) });
		for (int war = r.State.Wars.Count; war >= 1; war--)
		{
			if (!CWikiAsOf.WarBegun(r, war) || !sight.Knows(CWikiMainSight.War(war)))
			{
				continue;
			}
			// Its years as the record of the day it is seen at holds them.
			CWikiRecord wr = sight.At(CWikiMainSight.War(war));
			CPlaythroughTable begins = wr.T("war_started"), ends = wr.T("war_ended");
			int begun = begins.Where(CWikiRecord.C(begins, "war"), war).FirstOrDefault(-1), over = ends.Where(CWikiRecord.C(ends, "war"), war).FirstOrDefault(-1);
			string from = begun >= 0 ? CWikiRecord.DateOf(begins.Hours[begun]).Year.ToString() : "", to = over >= 0 ? CWikiRecord.DateOf(ends.Hours[over]).Year.ToString() : "";
			// One the record found over has no year it ended.
			bool unseen = over >= 0 && !CWikiRecord.EndSeen(ends, over);
			string years = unseen ? (begun >= 0 ? w.Text("WIKI_SPAN_END_UNRECORDED_SHORT", "$FROM$ – not recorded", ("FROM", from))
					: ends.Hours[over] <= wr.Began ? w.Text("WIKI_BEFORE_RECORD", "before the record began") : w.Text("WIKI_UNTIL_UNRECORDED", "until a date not recorded"))
				: (begun >= 0, over >= 0) switch
			{
				(true, false) => w.Text("WIKI_OPEN_SPAN", "$FROM$ – present", ("FROM", from)),
				(true, true) => from == to ? from : $"{from} – {to}",
				(false, false) => w.Text("WIKI_SINCE_START", "since the start"),
				(false, true) => w.Text("WIKI_UNTIL_YEAR", "until $YEAR$", ("YEAR", to)),
			};
			warList.Rows.Add((new List<List<CWikiRun>> { War(r, war), new() { new CWikiRun(years, Muted: true) } }, false));
		}
		if (warList.Rows.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_WARS", "Wars"));
			section.Blocks.Add(new CWikiBlock { Table = warList });
			left.Add(section);
		}

		// In the news: the bloodiest land battles of the last two months, not every air raid of the last day; the wars
		// broken out and the countries annexed in the same two months.
		var news = new List<(long Hour, List<CWikiRun> Runs)>();
		long since = r.Now - NewsHours;
		long Ended(int b) => r.EngagementsOf(b).Max(e => r.Eng(e).End);
		foreach (int b in finished.Where(b => r.Eng(b).Kind == ECombatKind.Land && Ended(b) >= since).OrderByDescending(r.LandMenLost).Take(6))
		{
			CWikiRecord br = Of(b);
			int victor = br.Victor(b);
			news.Add((Ended(b), victor != 0
				? w.Runs("WIKI_NEWS_BATTLE_WON", "$ADJ$ forces won the $B$.", ("ADJ", Plain(br.Adjective(br.CampCountries(b, victor).FirstOrDefault() ?? ""))), ("B", Battle(br, b)))
				: w.Runs("WIKI_NEWS_BATTLE", "The $B$ ended without a victor.", ("B", Battle(br, b)))));
		}
		for (int row = wars.Count - 1; row >= 0 && wars.Hours[row] >= since; row--)
		{
			int war = wars[row, CWikiRecord.C(wars, "war")];
			if (!restricted || wars.Hours[row] <= sight.Hour(CWikiMainSight.War(war)))
			{
				news.Add((wars.Hours[row], w.Runs("WIKI_NEWS_WAR", "The $WAR$ broke out.", ("WAR", War(r, war)))));
			}
		}
		for (int row = annexed.Count - 1; row >= 0 && annexed.Hours[row] >= since; row--)
		{
			string country = r.Text(annexed[row, CWikiRecord.C(annexed, "country")]), by = r.Text(annexed[row, CWikiRecord.C(annexed, "by")]);
			// Restricted, by the day of the two countries: live where the reader's side is either.
			if (!restricted || annexed.Hours[row] <= sight.Hour(sight.PartiesDay(new[] { country, by })))
			{
				news.Add((annexed.Hours[row], Capitalised(w.Runs("WIKI_NEWS_ANNEXED", "$C$ was annexed by $BY$.", ("C", Prose(r, country)), ("BY", Prose(r, by))))));
			}
		}
		var inTheNews = new CWikiSection(w.Text("WIKI_MAIN_NEWS", "In the news"));
		if (news.Count > 0)
		{
			var timeline = new CWikiTimeline();
			timeline.Entries.AddRange(news.OrderByDescending(n => n.Hour).Take(8).Select(n => new CWikiEntry(DayMon(w, n.Hour), n.Runs)));
			inTheNews.Blocks.Add(new CWikiBlock { Timeline = timeline });
		}
		else
		{
			inTheNews.Text(Plain(w.Text("WIKI_MAIN_NO_NEWS", "Nothing of note in the last two months.")));
		}
		right.Add(inTheNews);
		if (Stories.CWikiStoryBoxes.Developing(r, Stories.CWikiStoryBoxes.DevelopingMost, sight) is { } developing)
		{
			right.Add(developing);
		}

		// On this day, in the years before: the battles on land begun on this day that cost 500 men or more.
		var today = r.Today;
		// Restricted, each by its day: what one still being fought then had cost by then, from the record of the day.
		long Lost(int b) => restricted && r.BattleOverAt(b) > sight.Hour(CWikiMainSight.Battle(b)) ? Of(b).LandMenLost(b) : r.LandMenLost(b);
		var onThisDay = battles.Where(b =>
			{
				var d = CWikiRecord.DateOf(r.Eng(b).Start);
				return d.Month == today.Month && d.Day == today.Day && d.Year < today.Year && r.Eng(b).Kind == ECombatKind.Land
					&& sight.Knows(CWikiMainSight.Battle(b)) && Lost(b) >= OnThisDayMen;
			})
			.OrderByDescending(b => CWikiRecord.DateOf(r.Eng(b).Start).Year).ThenByDescending(Lost).Take(5).ToList();
		if (onThisDay.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_ON_THIS_DAY", "On this day"));
			var timeline = new CWikiTimeline();
			timeline.Entries.AddRange(onThisDay.Select(b => new CWikiEntry(CWikiRecord.DateOf(r.Eng(b).Start).Year.ToString(),
				w.Runs("WIKI_MAIN_ON_DAY", "The $B$ began.", ("B", Battle(Of(b), b)))) { WhenLink = CWikiAddress.OfYear(CWikiRecord.DateOf(r.Eng(b).Start).Year) }));
			section.Blocks.Add(new CWikiBlock { Timeline = timeline });
			right.Add(section);
		}

		// The great powers by industry, then the way to every country and the player's.
		var table = new CWikiTable { Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_ALLIANCE", "Alliance"), false), (w.Text("WIKI_COL_IC", "IC"), true) });
		if (restricted)
		{
			table.Columns.Add((w.Text("WIKI_COL_COUNTED", "Counted"), false));
			KnownPowers(r, sight, table);
		}
		foreach (var c in r.Past || restricted ? Enumerable.Empty<OpenHOI3.Sim.Countries.CCountry>() : r.State.Countries.Where(c => OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, c.Tag) > 0)
			.OrderByDescending(c => c.TotalIc).Take(8))
		{
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Country(r, c.Tag.Value), c.Faction.Length > 0 ? Plain(w.Game(c.Faction)) : new() { new CWikiRun("–", Muted: true) }, Plain(CWikiWords.Figure(c.TotalIc)),
			}, false));
		}
		string? counted = r.Past && !restricted ? PastPowers(r, table) : null;
		// A past day before any month was counted has no powers to rank: the links alone, under a heading that says so.
		var powers = new CWikiSection(table.Rows.Count > 0 ? w.Text("WIKI_MAIN_POWERS", "Great powers") : w.Text("WIKI_MAIN_COUNTRIES_LISTS", "Countries and lists"));
		if (counted is not null)
		{
			powers.Blocks.Add(new CWikiBlock { Note = counted });
		}
		if (table.Rows.Count > 0)
		{
			powers.Blocks.Add(new CWikiBlock { Table = table });
		}
		var every = new List<CWikiRun> { new(w.Text("WIKI_MAIN_ALL_COUNTRIES", "Every country"), new CWikiAddress(EWikiKind.Countries, "")) };
		powers.Text(player.Length > 0
			? Join(every, Plain(" · "), new List<CWikiRun> { new(w.Text("WIKI_MAIN_YOUR_COUNTRY", "Your country"), new CWikiAddress(EWikiKind.Country, player)) })
			: every);
		// The list articles and the years, a line at the box's foot.
		powers.Text(Join(new List<CWikiRun> { new(w.Text("WIKI_MAIN_LISTS", "Lists of records"), new CWikiAddress(EWikiKind.Lists, "")) },
			Plain(w.Text("WIKI_MAIN_YEARS", " · Years: ")), CWikiYearPage.YearLinks(r)));
		right.Add(powers);

		// Two columns, as an encyclopedia's front page: the featured battle, did-you-know and the wars on the left; the
		// news, this day and the powers on the right.
		page.Sections.AddRange(left);
		page.Sections.AddRange(right);
		page.SplitAt = left.Count;
		return page;
	}

	/// <summary>
	/// The row of <paramref name="past"/>'s <c>pocket_started</c> that is <paramref name="row"/> of <paramref name="r"/>'s: of
	/// the pocket's rows, the same one - the past record's are the first of them, in the same order.
	/// </summary>
	private static int SameRow(CWikiRecord r, CWikiRecord past, int row, int pocket)
	{
		CPlaythroughTable mine = r.T("pocket_started"), theirs = past.T("pocket_started");
		int at = mine.Where(CWikiRecord.C(mine, "pocket"), pocket).IndexOf(row);
		var rows = theirs.Where(CWikiRecord.C(theirs, "pocket"), pocket);
		return rows[Math.Clamp(at, 0, rows.Count - 1)];
	}

	/// <summary>
	/// The great powers under the Wiki's fog of war: each country holding land - as of a past page, each counted in the
	/// record's last month by then - with its industry and its alliance as its own page tells them at the day it is seen
	/// at: live, the game's figure today (a past page's, its month's); else its last month counted by that day, dated, and
	/// none where no month was. The eight greatest so told; the column <c>Counted</c> says the day of each figure.
	/// </summary>
	private static void KnownPowers(CWikiRecord r, CWikiMainSight sight, CWikiTable table)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable months = r.T("country_month");
		var now = new List<(string Tag, long Ic)>();
		long month = -1;
		if (r.Past)
		{
			if (months.Count == 0)
			{
				return;
			}
			month = months.Hours[months.Count - 1];
			for (int row = months.FirstAtOrAfter(month); row < months.Count; row++)
			{
				now.Add((r.Text(months[row, CWikiRecord.C(months, "country")]), months[row, CWikiRecord.C(months, "ic")]));
			}
		}
		else
		{
			now.AddRange(r.State.Countries.Where(c => OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, c.Tag) > 0).Select(c => (c.Tag.Value, (long)c.TotalIc)));
		}
		var rows = new List<(string Tag, long Ic, string Alliance, string Counted)>();
		foreach ((string tag, long ic) in now)
		{
			var country = r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag));
			int day = sight.Day(CWikiMainSight.Country(tag));
			if (day == 0)
			{
				string alliance = country is null ? "" : r.Past ? CWikiAsOf.Faction(r, country) : country.Faction;
				rows.Add((tag, ic, alliance, r.Past ? w.Date(month) : w.Text("WIKI_MAIN_COUNTED_TODAY", "today")));
				continue;
			}
			CWikiRecord past = sight.At(day);
			CPlaythroughTable theirs = past.T("country_month");
			int code = past.Record.Texts.Find(tag);
			int last = code == 0 ? -1 : theirs.Where(CWikiRecord.C(theirs, "country"), code).LastOrDefault(-1);
			if (last < 0)
			{
				continue;
			}
			rows.Add((tag, theirs[last, CWikiRecord.C(theirs, "ic")], country is null ? "" : CWikiAsOf.Faction(past, country), w.Date(theirs.Hours[last])));
		}
		foreach (var row in rows.OrderByDescending(x => x.Ic).Take(8))
		{
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Country(r, row.Tag), row.Alliance.Length > 0 ? Plain(w.Game(row.Alliance)) : new() { new CWikiRun("–", Muted: true) }, Plain(CWikiWords.Figure(row.Ic)),
				new() { new CWikiRun(row.Counted, Muted: true) },
			}, false));
		}
	}

	/// <summary>A day and a month as the news's narrow column says them: "31 Dec".</summary>
	private static string DayMon(CWikiWords w, long hour)
	{
		var d = CWikiRecord.DateOf(hour);
		return w.Text("WIKI_DAY_MON", "$DAY$ $MON$", ("DAY", d.Day.ToString()), ("MON", w.ShortMonth(d.Month)));
	}

	/// <summary>
	/// The mods' pages on the main page: a box in its right column, each tab or category of theirs a link to its pages, and
	/// one to them all - nothing where the mods add none.
	/// </summary>
	public static void AddModBox(CWikiRecord r, CWikiPage page, OpenHOI3.Content.Windows.IModPages? pages, OpenHOI3.Content.Windows.IModWiki? wiki)
	{
		CWikiWords w = r.Words;
		var groups = CWikiModPages.Groups(w, pages, wiki);
		if (groups.Count == 0)
		{
			return;
		}
		var box = new CWikiSection(w.Text("WIKI_MAIN_MOD_BOX", "From the mods"));
		var list = new CWikiList();
		foreach (var group in groups)
		{
			string name = group.Key.Length > 0 ? w.Game(group.Key) : w.Text("WIKI_MOD_UNGROUPED", "Other");
			list.Items.Add(new List<CWikiRun> { new(name, new CWikiAddress(EWikiKind.Pages, group.Key)),
				new(" " + w.Counted(group.Items.Count, "WIKI_N_PAGES", "page", "pages"), Muted: true) });
		}
		box.Blocks.Add(new CWikiBlock { List = list });
		box.Text(new List<CWikiRun> { new(w.Text("WIKI_MOD_ALL_PAGES", "All the mods' pages"), new CWikiAddress(EWikiKind.Pages, "")) });
		page.Sections.Add(box);
	}

	/// <summary>How many of "Did you know"'s items are the stories' hooks, before the records of the playthrough.</summary>
	private const int StoryHooks = 3;

	/// <summary>
	/// The great powers as of a past day: by the industry of the record's last month counted by then, each with its
	/// alliance then, and the note naming the month, returned - nothing of the day itself is read. None before any month
	/// was counted.
	/// </summary>
	private static string? PastPowers(CWikiRecord r, CWikiTable table)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable months = r.T("country_month");
		if (months.Count == 0)
		{
			return null;
		}
		long last = months.Hours[months.Count - 1];
		var rows = new List<(string Tag, int Ic)>();
		for (int row = months.FirstAtOrAfter(last); row < months.Count; row++)
		{
			rows.Add((r.Text(months[row, CWikiRecord.C(months, "country")]), months[row, CWikiRecord.C(months, "ic")]));
		}
		foreach ((string tag, int ic) in rows.OrderByDescending(x => x.Ic).Take(8))
		{
			string alliance = r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag)) is { } c ? CWikiAsOf.Faction(r, c) : "";
			table.Rows.Add((new List<List<CWikiRun>>
			{
				Country(r, tag), alliance.Length > 0 ? Plain(w.Game(alliance)) : new() { new CWikiRun("–", Muted: true) }, Plain(CWikiWords.Figure(ic)),
			}, false));
		}
		return w.Text("WIKI_MAIN_POWERS_MONTH", "Industrial capacity on $DATE$, the record's last month counted by then.", ("DATE", w.Date(last)));
	}
}
