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
/// years before, a few things the reader may not know; and in its box the wars and the great powers.
/// </summary>
public static class CWikiMainPage
{
	public static CWikiPage Build(CWikiRecord r, string player)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable ended = r.T("battle_ended"), created = r.T("unit_created"), units = r.T("battle_unit"), wars = r.T("war_started"),
			annexed = r.T("annexed"), pockets = r.T("pocket_started");
		var battles = r.AllBattles().ToList();
		var leaders = new Dictionary<int, int>();
		for (int row = 0; row < ended.Count; row++)
		{
			foreach (string column in new[] { "attacker_leader", "defender_leader" })
			{
				int l = ended[row, CWikiRecord.C(ended, column)];
				if (l != 0)
				{
					leaders[l] = leaders.GetValueOrDefault(l) + 1;
				}
			}
		}
		var unitBattles = new Dictionary<int, int>();
		for (int row = 0; row < units.Count; row++)
		{
			int u = units[row, CWikiRecord.C(units, "unit")];
			unitBattles[u] = unitBattles.GetValueOrDefault(u) + 1;
		}

		var page = new CWikiPage(CWikiAddress.Main, w.Text("WIKI_MAIN_TITLE", "Welcome to the Wiki"))
		{
			Kind = w.Text("WIKI_KIND_MAIN", "Main page"),
			From = Plain(w.Text("WIKI_MAIN_FROM", "the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
		};
		int countries = CWikiCountriesPage.Of(r).Count;
		page.Lead.AddRange(w.Runs("WIKI_MAIN_LEAD", "The encyclopedia of this playthrough, written as it is played: $W$, $B$, $L$, $U$ and $C$, from $START$ to $DATE$.$PLAYER$",
			("W", Plain(w.Counted(r.State.Wars.Count, "WIKI_N_WARS", "war", "wars", none: true))), ("B", Plain(w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles", none: true))),
			("L", Plain(w.Counted(leaders.Count, "WIKI_N_COMMANDERS", "commander", "commanders", none: true))),
			("U", Plain(w.Counted(created.Count, "WIKI_N_UNITS", "unit", "units", none: true))), ("C", Plain(w.Counted(countries, "WIKI_N_COUNTRIES", "country", "countries", none: true))),
			("START", Plain(w.Date(r.Began))), ("DATE", Plain(w.Date(r.State.Date))), ("PLAYER", player.Length > 0 ? Join(Plain(w.Text("WIKI_MAIN_YOU_PLAY", " You play ")), Country(r, player), Plain(".")) : new())));

		// The featured battle: the bloodiest on land.
		// Battles still being fought have no end to tell: the featured battle, the news and the longest are of those over.
		var finished = battles.Where(r.BattleOver).ToList();
		int featured = finished.Where(b => r.Eng(b).Kind == ECombatKind.Land).OrderByDescending(r.LandMenLost).FirstOrDefault();
		if (featured != 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_FEATURED", "From today's featured battle"));
			var list = r.EngagementsOf(featured);
			int victor = r.Victor(featured);
			List<string> one = r.CampCountries(featured, 1), other = r.CampCountries(featured, 2);
			string winner = victor == 0 ? "" : r.Adjective(r.CampCountries(featured, victor).FirstOrDefault() ?? "");
			section.Text(w.Runs(one.Count > 1 || other.Count > 1 ? "WIKI_MAIN_FEATURED_SIDES" : "WIKI_MAIN_FEATURED_TEXT",
				one.Count > 1 || other.Count > 1
					? "The $NAME$, fought $DATES$ between $A$ on one side and $B$ on the other, was the bloodiest battle of the playthrough: $MEN$ men were lost in $N$ engagements$VICTOR$. "
					: "The $NAME$, fought $DATES$ between $A$ and $B$, was the bloodiest battle of the playthrough: $MEN$ men were lost in $N$ engagements$VICTOR$. ",
				("NAME", Battle(r, featured)), ("DATES", Plain(w.Span(r.Eng(list[0]).Start, list.Max(e => r.Eng(e).End)))),
				("A", List(w, one.Take(3).Select(t => Prose(r, t)))), ("B", List(w, other.Take(3).Select(t => Prose(r, t)))),
				("MEN", Plain(CWikiWords.Figure(r.LandMenLost(featured)))), ("N", Plain(w.Counted(list.Count, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))),
				("VICTOR", Plain(victor == 0 ? "" : w.Text("WIKI_MAIN_WON_BY", ", and it ended in $A$ $ADJ$ victory", ("A", w.A(winner)), ("ADJ", winner))))));
			page.Sections.Add(section);
		}

		// In the news: the latest great battles, wars and annexations.
		var news = new List<(long Hour, List<CWikiRun> Runs)>();
		// The bloodiest land battles of the last two months, not every air raid of the last day.
		long Ended(int b) => r.EngagementsOf(b).Max(e => r.Eng(e).End);
		foreach (int b in finished.Where(b => r.Eng(b).Kind == ECombatKind.Land && Ended(b) >= r.State.TotalHours - 60 * 24)
			.OrderByDescending(r.LandMenLost).Take(6))
		{
			long end = r.EngagementsOf(b).Max(e => r.Eng(e).End);
			int victor = r.Victor(b);
			news.Add((end, victor != 0
				? w.Runs("WIKI_NEWS_BATTLE_WON", "$ADJ$ forces won the $B$ ($DATE$).", ("ADJ", Plain(r.Adjective(r.CampCountries(b, victor).FirstOrDefault() ?? ""))), ("B", Battle(r, b)),
					("DATE", Plain(CWikiWords.DayMonth(w, end))))
				: w.Runs("WIKI_NEWS_BATTLE", "The $B$ ended without a victor ($DATE$).", ("B", Battle(r, b)), ("DATE", Plain(CWikiWords.DayMonth(w, end))))));
		}
		for (int row = wars.Count - 1; row >= 0 && row >= wars.Count - 3; row--)
		{
			int war = wars[row, CWikiRecord.C(wars, "war")];
			news.Add((wars.Hours[row], w.Runs("WIKI_NEWS_WAR", "The $WAR$ broke out ($DATE$).", ("WAR", War(r, war)), ("DATE", Plain(w.Date(wars.Hours[row]))))));
		}
		for (int row = annexed.Count - 1; row >= 0 && row >= annexed.Count - 3; row--)
		{
			news.Add((annexed.Hours[row], w.Runs("WIKI_NEWS_ANNEXED", "$C$ was annexed by $BY$ ($DATE$).", ("C", Prose(r, r.Text(annexed[row, CWikiRecord.C(annexed, "country")]))),
				("BY", Prose(r, r.Text(annexed[row, CWikiRecord.C(annexed, "by")]))), ("DATE", Plain(w.Date(annexed.Hours[row]))))));
		}
		if (news.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_NEWS", "In the news"));
			foreach (var item in news.OrderByDescending(n => n.Hour).Take(8))
			{
				section.Text(Join(Plain("• "), item.Runs));
			}
			page.Sections.Add(section);
		}

		// On this day, in the years before.
		var today = r.State.Date;
		var onThisDay = battles.Where(b => { var d = CWikiRecord.DateOf(r.Eng(b).Start); return d.Month == today.Month && d.Day == today.Day && d.Year < today.Year; })
			.OrderByDescending(r.LandMenLost).Take(5).ToList();
		if (onThisDay.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_MAIN_ON_THIS_DAY", "On this day"));
			foreach (int b in onThisDay)
			{
				section.Text(w.Runs("WIKI_MAIN_ON_DAY", "$YEAR$ – The $B$ began.", ("YEAR", Plain(CWikiRecord.DateOf(r.Eng(b).Start).Year.ToString())), ("B", Battle(r, b))));
			}
			page.Sections.Add(section);
		}

		// Did you know: the largest pocket, the longest battle, the commander and the unit in most battles.
		var know = new CWikiSection(w.Text("WIKI_MAIN_DID_YOU_KNOW", "Did you know…"));
		if (pockets.Count > 0)
		{
			int big = Enumerable.Range(0, pockets.Count).OrderByDescending(row => pockets[row, CWikiRecord.C(pockets, "men")]).First();
			know.Text(Join(Plain(w.Text("WIKI_DYK_POCKET", "• … that the largest encirclement, the ")),
				new List<CWikiRun> { new(CWikiPocketPage.Name(r, big), new CWikiAddress(EWikiKind.Pocket, pockets[big, CWikiRecord.C(pockets, "pocket")].ToString())) },
				Plain(w.Text("WIKI_DYK_POCKET_2", ", trapped $N$ men?", ("N", CWikiWords.Figure(pockets[big, CWikiRecord.C(pockets, "men")]))))));
		}
		if (battles.Count > 0)
		{
			long Days(int b) => (r.EngagementsOf(b).Max(e => r.Eng(e).End) - r.Eng(b).Start) / 24;
			int longest = (finished.Count > 0 ? finished : battles).OrderByDescending(Days).First();
			know.Text(Join(Plain(w.Text("WIKI_DYK_LONGEST", "• … that the ")), Battle(r, longest),
				Plain(w.Text("WIKI_DYK_LONGEST_2", " lasted $N$, the longest of the playthrough?", ("N", w.Counted(Math.Max(1, Days(longest)), "WIKI_N_DAYS", "day", "days"))))));
		}
		if (leaders.Count > 0)
		{
			var top = leaders.OrderByDescending(p => p.Value).First();
			know.Text(Join(Plain("• … " + w.Text("WIKI_DYK_THAT", "that") + " "), Leader(r, top.Key),
				Plain(w.Text("WIKI_DYK_LEADER", " led in $N$, more than any other commander?", ("N", w.Counted(top.Value, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))))));
		}
		if (unitBattles.Count > 0)
		{
			var top = unitBattles.OrderByDescending(p => p.Value).First();
			know.Text(Join(Plain("• … " + w.Text("WIKI_DYK_THAT", "that") + " "), Unit(r, top.Key),
				Plain(w.Text("WIKI_DYK_UNIT", " fought in $N$, more than any other unit?", ("N", w.Counted(top.Value, "WIKI_N_ENGAGEMENTS", "engagement", "engagements"))))));
		}
		var marched = r.DivisionKm();
		if (marched.Count > 0)
		{
			var top = marched.OrderByDescending(p => p.Value).First();
			know.Text(Join(Plain("• … " + w.Text("WIKI_DYK_THAT", "that") + " "), Unit(r, top.Key),
				Plain(w.Text("WIKI_DYK_MARCH", " moved some $KM$ km over the playthrough, further than any other division?", ("KM", CWikiWords.Figure((long)Math.Round(top.Value / 100) * 100))))));
		}
		CPlaythroughTable raids = r.T("convoy_raid");
		if (raids.Count > 0)
		{
			var raider = Enumerable.Range(0, raids.Count).GroupBy(row => raids[row, CWikiRecord.C(raids, "unit")])
				.Select(g => (Unit: g.Key, Sunk: g.Sum(row => raids[row, CWikiRecord.C(raids, "escorts_before")] - raids[row, CWikiRecord.C(raids, "escorts_after")]
					+ raids[row, CWikiRecord.C(raids, "transports_before")] - raids[row, CWikiRecord.C(raids, "transports_after")]))).OrderByDescending(x => x.Sunk).First();
			if (raider.Sunk > 0)
			{
				know.Text(Join(Plain("• … " + w.Text("WIKI_DYK_THAT", "that") + " "), Unit(r, raider.Unit),
					Plain(w.Text("WIKI_DYK_RAIDER", " sank $N$ from convoys, more than any other raider?", ("N", w.Counted(raider.Sunk, "WIKI_N_SHIPS", "ship", "ships"))))));
			}
		}
		if (know.Blocks.Count > 0)
		{
			page.Sections.Add(know);
		}

		// The wars and the great powers, sections of their own; the countries' list; the player's country.
		var warsSection = new CWikiSection(w.Text("WIKI_MAIN_WARS", "Wars"));
		for (int war = r.State.Wars.Count; war >= 1; war--)
		{
			warsSection.Text(War(r, war));
		}
		var powers = new CWikiSection(w.Text("WIKI_MAIN_POWERS", "Great powers"));
		foreach (var c in r.State.Countries.Where(c => OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, c.Tag) > 0)
			.OrderByDescending(c => c.TotalIc).Take(8))
		{
			powers.Text(Join(Country(r, c.Tag.Value), Plain(" – " + w.Text("WIKI_N_IC", "$N$ IC", ("N", c.TotalIc.ToString())))));
		}
		powers.Text(Join(Plain(w.Text("WIKI_MAIN_SEE", "See ")), new List<CWikiRun> { new(w.Text("WIKI_MAIN_ALL_COUNTRIES_LOWER", "every country"), new CWikiAddress(EWikiKind.Countries, "")) },
			player.Length > 0 ? Join(Plain(w.Text("WIKI_MAIN_OR_YOURS", ", or your own: ")), Country(r, player)) : new(), Plain(".")));

		// Two columns, as an encyclopedia's front page: the featured battle and did-you-know on the left, the news, this day,
		// the wars and the powers on the right.
		string Heading(CWikiSection x) => x.Heading;
		var left = page.Sections.Where(x => Heading(x) == w.Text("WIKI_MAIN_FEATURED", "From today's featured battle") || Heading(x) == w.Text("WIKI_MAIN_DID_YOU_KNOW", "Did you know…")).ToList();
		var right = page.Sections.Except(left).ToList();
		left.Add(warsSection);
		right.Add(powers);
		page.Sections.Clear();
		page.Sections.AddRange(left);
		page.Sections.AddRange(right);
		page.SplitAt = left.Count;
		return page;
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
		foreach (var group in groups)
		{
			string name = group.Key.Length > 0 ? w.Game(group.Key) : w.Text("WIKI_MOD_UNGROUPED", "Other");
			box.Text(Join(new List<CWikiRun> { new(name, new CWikiAddress(EWikiKind.Pages, group.Key)) },
				Plain(" – " + w.Counted(group.Items.Count, "WIKI_N_PAGES", "page", "pages"))));
		}
		box.Text(new List<CWikiRun> { new(w.Text("WIKI_MOD_ALL_PAGES", "All the mods' pages"), new CWikiAddress(EWikiKind.Pages, "")) });
		page.Sections.Add(box);
	}
}
