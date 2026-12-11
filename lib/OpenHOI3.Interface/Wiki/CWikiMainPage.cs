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

	public static CWikiPage Build(CWikiRecord r, string player) => Build(r, player, null);

	public static CWikiPage Build(CWikiRecord r, string player, CWikiAccess? access)
	{
		bool restricted = access is { FullAccess: false };
		CWikiWords w = r.Words;
		CPlaythroughTable ended = r.T("battle_ended"), created = r.T("unit_created"), units = r.T("battle_unit"), wars = r.T("war_started"),
			warsEnded = r.T("war_ended"), annexed = r.T("annexed"), pockets = r.T("pocket_started");
		var battles = restricted ? r.AllBattles().Where(access!.IsBattleVisible).ToList() : r.AllBattles().ToList();
		var leaders = new Dictionary<int, int>();
		int endedBattleCol = CWikiRecord.C(ended, "battle");
		int attLeaderCol = CWikiRecord.C(ended, "attacker_leader");
		int defLeaderCol = CWikiRecord.C(ended, "defender_leader");
		for (int row = 0; row < ended.Count; row++)
		{
			if (restricted)
			{
				int eng = ended[row, endedBattleCol];
				if (!r.IsEngagement(eng) || access!.BattleAccess(r.BattleOf(eng)) != EWikiBattleAccess.Full)
				{
					continue;
				}
			}
			foreach (int col in new[] { attLeaderCol, defLeaderCol })
			{
				int l = ended[row, col];
				if (l != 0 && (!restricted || access!.IsLeaderVisible(l)))
				{
					leaders[l] = leaders.GetValueOrDefault(l) + 1;
				}
			}
		}
		var unitBattles = new Dictionary<int, int>();
		int buUnitCol = CWikiRecord.C(units, "unit");
		int buBattleCol = CWikiRecord.C(units, "battle");
		for (int row = 0; row < units.Count; row++)
		{
			int u = units[row, buUnitCol];
			if (restricted)
			{
				int eng = units[row, buBattleCol];
				if (!access!.IsUnitKnown(u) || !r.IsEngagement(eng) || access.BattleAccess(r.BattleOf(eng)) != EWikiBattleAccess.Full)
				{
					continue;
				}
			}
			unitBattles[u] = unitBattles.GetValueOrDefault(u) + 1;
		}
		int unitCount;
		if (!restricted)
		{
			unitCount = created.Count;
		}
		else
		{
			unitCount = 0;
			int crUnitCol = CWikiRecord.C(created, "unit");
			for (int row = 0; row < created.Count; row++)
			{
				if (access!.IsUnitKnown(created[row, crUnitCol]))
				{
					unitCount++;
				}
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
		page.Lead.AddRange(w.Runs("WIKI_MAIN_LEAD", "$W$ · $B$ · $L$ · $U$ · $C$",
			("W", Plain(w.Counted(CWikiAsOf.Wars(r), "WIKI_N_WARS", "war", "wars", none: true))), ("B", Plain(w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles", none: true))),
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
		var finished = battles.Where(r.BattleOver).ToList();
		var fullFinished = restricted ? finished.Where(b => access!.BattleAccess(b) == EWikiBattleAccess.Full).ToList() : finished;
		int featured = fullFinished.Where(b => r.Eng(b).Kind == ECombatKind.Land).OrderByDescending(r.LandMenLost).FirstOrDefault();
		if (featured != 0 && r.EngagementsOf(featured).Count < FeaturedEngagements && r.LandMenLost(featured) < FeaturedMen)
		{
			featured = 0;
		}
		if (featured != 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_FEATURED", "From today's featured battle")) { Featured = true };
			var list = r.EngagementsOf(featured);
			int victor = r.Victor(featured);
			List<string> one = r.CampCountries(featured, 1), other = r.CampCountries(featured, 2);
			// The victory as the battle's own page words its result: the winning camp as the page names it - its countries'
			// adjectives each once, its faction's, or their names where both camps' are alike - and its grade.
			(CWikiCamp a, CWikiCamp b) = CWikiCampName.OfBattle(r, featured);
			string result = victor == 0 ? "" : CWikiBattleGrade.Phrase(r, featured, victor == 1 ? a : b);
			section.Text(w.Runs(one.Count > 1 || other.Count > 1 ? "WIKI_MAIN_FEATURED_SIDES_SINCE" : "WIKI_MAIN_FEATURED_TEXT_SINCE",
				one.Count > 1 || other.Count > 1
					? "The $NAME$, fought $DATES$ between $A$ on one side and $B$ on the other, was the bloodiest battle since $START$: $MEN$ men were lost in $N$$VICTOR$."
					: "The $NAME$, fought $DATES$ between $A$ and $B$, was the bloodiest battle since $START$: $MEN$ men were lost in $N$$VICTOR$.",
				("START", Plain(w.Date(r.Began))),
				("NAME", Battle(r, featured)), ("DATES", Plain(w.Span(r.Eng(list[0]).Start, list.Max(e => r.Eng(e).End)))),
				("A", List(w, one.Take(3).Select(t => Prose(r, t)))), ("B", List(w, other.Take(3).Select(t => Prose(r, t)))),
				("MEN", Plain(CWikiWords.Figure(r.LandMenLost(featured)))), ("N", Plain(w.Counted(list.Count, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))),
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
		var visiblePocketRows = Enumerable.Range(0, pockets.Count)
			.Where(row => !restricted || access!.IsPocketVisible(pockets[row, CWikiRecord.C(pockets, "pocket")])).ToList();
		if (visiblePocketRows.Count > 0)
		{
			int men = CWikiRecord.C(pockets, "men");
			int big = visiblePocketRows.OrderByDescending(row => pockets[row, men]).First();
			if (featured == 0 || pockets[big, CWikiRecord.C(pockets, "province")] != r.Eng(featured).Province)
			{
				Know(pockets[big, men], Second(visiblePocketRows.Select(row => (long)pockets[row, men])),
					Join(Plain(w.Text("WIKI_DYK_POCKET", "… that the largest encirclement, the ")),
						new List<CWikiRun> { new(CWikiPocketPage.Name(r, big), new CWikiAddress(EWikiKind.Pocket, pockets[big, CWikiRecord.C(pockets, "pocket")].ToString())) },
						Plain(w.Text("WIKI_DYK_POCKET_2", ", trapped $N$ men?", ("N", CWikiWords.Figure(pockets[big, men]))))));
			}
		}
		if (fullFinished.Count > 0)
		{
			long Days(int b) => r.BattleDays(b);
			int longest = fullFinished.OrderByDescending(Days).First();
			if (longest != featured)
			{
				Know(Days(longest), Second(fullFinished.Select(Days)), Join(Plain(w.Text("WIKI_DYK_LONGEST", "… that the ")), Battle(r, longest),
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
			Know(top.Value, Second(unitBattles.Values.Select(v => (long)v)), Join(Plain("… " + that + " "), Unit(r, top.Key),
				Plain(w.Text("WIKI_DYK_UNIT", " fought in $N$, more than any other unit?", ("N", w.Counted(top.Value, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))))));
		}
		var marched = restricted
			? r.DivisionKm().Where(p => access!.IsUnitKnown(p.Key) && access.HasFullCountryAccess(access.UnitOwner(p.Key))).ToDictionary(p => p.Key, p => p.Value)
			: r.DivisionKm();
		if (marched.Count > 0)
		{
			static long Km(double km) => (long)Math.Round(km / 100) * 100;
			var top = marched.OrderByDescending(p => p.Value).First();
			Know(Km(top.Value), Second(marched.Values.Select(Km)), Join(Plain("… " + that + " "), Unit(r, top.Key),
				Plain(w.Text("WIKI_DYK_MARCH_SINCE", " has moved some $KM$ km since $START$, further than any other division?", ("KM", CWikiWords.Figure(Km(top.Value))), ("START", w.Date(r.Began))))));
		}
		CPlaythroughTable raids = r.T("convoy_raid");
		if (raids.Count > 0)
		{
			var raiders = Enumerable.Range(0, raids.Count)
				.Where(row =>
				{
					if (!restricted) return true;
					int u = raids[row, CWikiRecord.C(raids, "unit")];
					if (!access!.IsUnitKnown(u)) return false;
					string raiderTag = r.Text(raids[row, CWikiRecord.C(raids, "raider")]);
					string convoyTag = r.Text(raids[row, CWikiRecord.C(raids, "convoy")]);
					return access.HasFullCountryAccess(raiderTag) || access.HasFullCountryAccess(convoyTag) || raids.Hours[row] <= access.KnownUpToHour(raiderTag);
				})
				.GroupBy(row => raids[row, CWikiRecord.C(raids, "unit")])
				.Select(g => (Unit: g.Key, Sunk: (long)g.Sum(row => raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
					+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")]))).OrderByDescending(x => x.Sunk).ToList();
			if (raiders.Count > 0)
			{
				var raider = raiders[0];
				Know(raider.Sunk, Second(raiders.Select(x => x.Sunk)), Join(Plain("… " + that + " "), Unit(r, raider.Unit),
					Plain(w.Text("WIKI_DYK_RAIDER", " sank $N$, escorts and transports, more than any other raider?", ("N", w.Counted(raider.Sunk, "WIKI_N_CONVOY_SHIPS", "convoy ship", "convoy ships"))))));
			}
		}
		// The stories' hooks first, drawn afresh each time the page is made (section 4b).
		know.Items.InsertRange(0, restricted ? FilteredStoryHooks(r, access!, StoryHooks) : Stories.CWikiStoryBoxes.Hooks(r, StoryHooks));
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
			if (!CWikiAsOf.WarBegun(r, war))
			{
				continue;
			}
			int begun = wars.Where(CWikiRecord.C(wars, "war"), war).FirstOrDefault(-1), over = warsEnded.Where(CWikiRecord.C(warsEnded, "war"), war).FirstOrDefault(-1);
			string from = begun >= 0 ? CWikiRecord.DateOf(wars.Hours[begun]).Year.ToString() : "", to = over >= 0 ? CWikiRecord.DateOf(warsEnded.Hours[over]).Year.ToString() : "";
			// One the record found over has no year it ended.
			bool unseen = over >= 0 && !CWikiRecord.EndSeen(warsEnded, over);
			string years = unseen ? (begun >= 0 ? w.Text("WIKI_SPAN_END_UNRECORDED_SHORT", "$FROM$ – not recorded", ("FROM", from))
					: warsEnded.Hours[over] <= r.Began ? w.Text("WIKI_BEFORE_RECORD", "before the record began") : w.Text("WIKI_UNTIL_UNRECORDED", "until a date not recorded"))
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
		foreach (int b in finished.Where(b => r.Eng(b).Kind == ECombatKind.Land && Ended(b) >= since)
			.OrderByDescending(b => restricted ? CWikiBattlesPage.DisplayedCost(r, b, r.LandMenLost(b), access).SortKey : r.LandMenLost(b)).Take(6))
		{
			int victor = r.Victor(b);
			news.Add((Ended(b), victor != 0
				? w.Runs("WIKI_NEWS_BATTLE_WON", "$ADJ$ forces won the $B$.", ("ADJ", Plain(r.Adjective(r.CampCountries(b, victor).FirstOrDefault() ?? ""))), ("B", Battle(r, b)))
				: w.Runs("WIKI_NEWS_BATTLE", "The $B$ ended without a victor.", ("B", Battle(r, b)))));
		}
		for (int row = wars.Count - 1; row >= 0 && wars.Hours[row] >= since; row--)
		{
			news.Add((wars.Hours[row], w.Runs("WIKI_NEWS_WAR", "The $WAR$ broke out.", ("WAR", War(r, wars[row, CWikiRecord.C(wars, "war")])))));
		}
		for (int row = annexed.Count - 1; row >= 0 && annexed.Hours[row] >= since; row--)
		{
			news.Add((annexed.Hours[row], Capitalised(w.Runs("WIKI_NEWS_ANNEXED", "$C$ was annexed by $BY$.", ("C", Prose(r, r.Text(annexed[row, CWikiRecord.C(annexed, "country")]))),
				("BY", Prose(r, r.Text(annexed[row, CWikiRecord.C(annexed, "by")])))))));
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
		CWikiSection? developing = restricted ? FilteredDeveloping(r, access!) : Stories.CWikiStoryBoxes.Developing(r);
		if (developing is not null)
		{
			right.Add(developing);
		}

		// On this day, in the years before: the battles on land begun on this day that cost 500 men or more.
		var today = r.Today;
		var onThisDay = battles.Where(b =>
			{
				if (restricted && access!.BattleAccess(b) != EWikiBattleAccess.Full)
				{
					return false;
				}
				var d = CWikiRecord.DateOf(r.Eng(b).Start);
				return d.Month == today.Month && d.Day == today.Day && d.Year < today.Year && r.Eng(b).Kind == ECombatKind.Land && r.LandMenLost(b) >= OnThisDayMen;
			})
			.OrderByDescending(b => CWikiRecord.DateOf(r.Eng(b).Start).Year).ThenByDescending(r.LandMenLost).Take(5).ToList();
		if (onThisDay.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_ON_THIS_DAY", "On this day"));
			var timeline = new CWikiTimeline();
			timeline.Entries.AddRange(onThisDay.Select(b => new CWikiEntry(CWikiRecord.DateOf(r.Eng(b).Start).Year.ToString(),
				w.Runs("WIKI_MAIN_ON_DAY", "The $B$ began.", ("B", Battle(r, b)))) { WhenLink = CWikiAddress.OfYear(CWikiRecord.DateOf(r.Eng(b).Start).Year) }));
			section.Blocks.Add(new CWikiBlock { Timeline = timeline });
			right.Add(section);
		}

		// The great powers by industry, then the way to every country and the player's.
		var table = new CWikiTable { Fit = true };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_ALLIANCE", "Alliance"), false), (w.Text("WIKI_COL_IC", "IC"), true) });
		if (!r.Past)
		{
			CPlaythroughTable countryMonths = r.T("country_month");
			(long Key, string Text) PowerIc(OpenHOI3.Sim.Countries.CCountry c)
			{
				string tag = c.Tag.Value;
				if (!restricted || access!.HasFullCountryAccess(tag))
				{
					return (c.TotalIc, CWikiWords.Figure(c.TotalIc));
				}
				long? est = access.EstimatedFigure(tag, c.TotalIc, 101);
				if (est is long v)
				{
					return (v, "~" + CWikiWords.Figure(v));
				}
				long horizon = access.KnownUpToHour(tag);
				if (horizon >= 0)
				{
					int code = r.Record.Texts.Find(tag);
					if (code != 0)
					{
						int last = countryMonths.Where(CWikiRecord.C(countryMonths, "country"), code, 0, horizon + 1).LastOrDefault(-1);
						if (last >= 0)
						{
							long ic = countryMonths[last, CWikiRecord.C(countryMonths, "ic")];
							return (ic, CWikiWords.Figure(ic));
						}
					}
				}
				return (-1L, "?");
			}
			var powerRows = r.State.Countries
				.Where(c => OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, c.Tag) > 0)
				.Select(c =>
				{
					(long key, string text) = PowerIc(c);
					return (Country: c, Key: key, Text: text);
				})
				.OrderByDescending(x => x.Key)
				.ThenBy(x => r.Country(x.Country.Tag.Value))
				.Take(8);
			foreach (var x in powerRows)
			{
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Country(r, x.Country.Tag.Value), x.Country.Faction.Length > 0 ? Plain(w.Game(x.Country.Faction)) : new() { new CWikiRun("–", Muted: true) }, Plain(x.Text),
				}, false));
			}
		}
		string? counted = r.Past ? PastPowers(r, table) : null;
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

		if (restricted && CWikiDiscoveriesPage.MainPageBox(r, access!) is { } intelBox)
		{
			if (right.Count > 0)
			{
				right.Insert(0, intelBox);
			}
			else
			{
				left.Insert(0, intelBox);
			}
		}

		// Two columns, as an encyclopedia's front page: the featured battle, did-you-know and the wars on the left; the
		// news, this day and the powers on the right.
		page.Sections.AddRange(left);
		page.Sections.AddRange(right);
		page.SplitAt = left.Count;
		return page;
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

	private static List<List<CWikiRun>> FilteredStoryHooks(CWikiRecord r, CWikiAccess access, int most)
	{
		CWikiWords w = r.Words;
		Random? draw = r.Rotation;
		var pools = r.Stories.All
			.Select(p => p.Stories.Where(s => s.Hook.Count > 0 && access.IsStoryVisible(s)).Select(s => s.Hook).ToList())
			.Where(p => p.Count > 0)
			.ToList();
		if (draw is not null)
		{
			pools = pools.OrderBy(_ => draw.Next()).ToList();
		}
		var hooks = new List<List<CWikiRun>>();
		foreach (var pool in pools.Take(most))
		{
			var hook = draw is not null ? pool[draw.Next(pool.Count)] : pool[^1];
			hooks.Add(Join(Plain(w.Text("WIKI_DYK_THAT_LEAD", "… that ")), hook, Plain("?")));
		}
		return hooks;
	}

	private static CWikiSection? FilteredDeveloping(CWikiRecord r, CWikiAccess access)
	{
		CWikiWords w = r.Words;
		string[] first = { "pockets", "sieges" };
		var open = r.Stories.All
			.OrderBy(p => Array.IndexOf(first, p.Pattern.Key) is int i && i >= 0 ? i : first.Length)
			.SelectMany(p => p.Stories
				.Where(s => s.Open && s.Developing is not null && access.IsStoryVisible(s))
				.OrderByDescending(s => s.Weight)
				.Take(Stories.CWikiStoryBoxes.DevelopingOfOne))
			.ToList();
		if (open.Count == 0)
		{
			return null;
		}
		var section = new CWikiSection(w.Text("WIKI_MAIN_DEVELOPING", "Developing stories"));
		var list = new CWikiList();
		list.Items.AddRange(open.Take(Stories.CWikiStoryBoxes.DevelopingMost).Select(s => s.Developing!));
		section.Blocks.Add(new CWikiBlock { List = list });
		return section;
	}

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
