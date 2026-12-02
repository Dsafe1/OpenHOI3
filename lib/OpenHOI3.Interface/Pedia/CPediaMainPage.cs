using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// The main page, <c>ohp://main</c> (<c>docs/mechanics/pedia.md</c>, section 4), as an encyclopedia's front page: a
/// welcome with the count of its articles, a featured battle, what is in the news, what happened on this day in the
/// years before, a few things the reader may not know; and in its box the wars and the great powers.
/// </summary>
public static class CPediaMainPage
{
	public static CPediaPage Build(CPediaRecord r, string player)
	{
		CPediaWords w = r.Words;
		CPlaythroughTable ended = r.T("battle_ended"), created = r.T("unit_created"), units = r.T("battle_unit"), wars = r.T("war_started"),
			annexed = r.T("annexed"), pockets = r.T("pocket_started");
		var battles = r.AllBattles().ToList();
		var leaders = new Dictionary<int, int>();
		for (int row = 0; row < ended.Count; row++)
		{
			foreach (string column in new[] { "attacker_leader", "defender_leader" })
			{
				int l = ended[row, CPediaRecord.C(ended, column)];
				if (l != 0)
				{
					leaders[l] = leaders.GetValueOrDefault(l) + 1;
				}
			}
		}
		var unitBattles = new Dictionary<int, int>();
		for (int row = 0; row < units.Count; row++)
		{
			int u = units[row, CPediaRecord.C(units, "unit")];
			unitBattles[u] = unitBattles.GetValueOrDefault(u) + 1;
		}

		var page = new CPediaPage(CPediaAddress.Main, w.Text("OHP_MAIN_TITLE", "Welcome to OpenHOI3Pedia"))
		{
			Kind = w.Text("OHP_KIND_MAIN", "Main page"),
			From = Plain(w.Text("OHP_MAIN_FROM", "the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
		};
		int countries = CPediaCountriesPage.Of(r).Count;
		page.Lead.AddRange(w.Runs("OHP_MAIN_LEAD", "The encyclopedia of this playthrough, written as it is played: $W$, $B$, $L$, $U$ and $C$, from $START$ to $DATE$.$PLAYER$",
			("W", Plain(w.Counted(r.State.Wars.Count, "OHP_N_WARS", "war", "wars", none: true))), ("B", Plain(w.Counted(battles.Count, "OHP_N_BATTLES", "battle", "battles", none: true))),
			("L", Plain(w.Counted(leaders.Count, "OHP_N_COMMANDERS", "commander", "commanders", none: true))),
			("U", Plain(w.Counted(created.Count, "OHP_N_UNITS", "unit", "units", none: true))), ("C", Plain(w.Counted(countries, "OHP_N_COUNTRIES", "country", "countries", none: true))),
			("START", Plain(w.Date(r.Began))), ("DATE", Plain(w.Date(r.State.Date))), ("PLAYER", player.Length > 0 ? Join(Plain(w.Text("OHP_MAIN_YOU_PLAY", " You play ")), Country(r, player), Plain(".")) : new())));

		// The featured battle: the bloodiest on land.
		int featured = battles.Where(b => r.Eng(b).Kind == ECombatKind.Land).OrderByDescending(r.LandMenLost).FirstOrDefault();
		if (featured != 0)
		{
			var section = new CPediaSection(w.Text("OHP_MAIN_FEATURED", "From today's featured battle"));
			var list = r.EngagementsOf(featured);
			int victor = r.Victor(featured);
			List<string> one = r.CampCountries(featured, 1), other = r.CampCountries(featured, 2);
			string winner = victor == 0 ? "" : r.Adjective(r.CampCountries(featured, victor).FirstOrDefault() ?? "");
			section.Text(w.Runs(one.Count > 1 || other.Count > 1 ? "OHP_MAIN_FEATURED_SIDES" : "OHP_MAIN_FEATURED_TEXT",
				one.Count > 1 || other.Count > 1
					? "The $NAME$, fought $DATES$ between $A$ on one side and $B$ on the other, was the bloodiest battle of the playthrough: $MEN$ men were lost in $N$ engagements$VICTOR$. "
					: "The $NAME$, fought $DATES$ between $A$ and $B$, was the bloodiest battle of the playthrough: $MEN$ men were lost in $N$ engagements$VICTOR$. ",
				("NAME", Battle(r, featured)), ("DATES", Plain(w.Span(r.Eng(list[0]).Start, list.Max(e => r.Eng(e).End)))),
				("A", List(w, one.Take(3).Select(t => Prose(r, t)))), ("B", List(w, other.Take(3).Select(t => Prose(r, t)))),
				("MEN", Plain(CPediaWords.Figure(r.LandMenLost(featured)))), ("N", Plain(w.Count(list.Count))),
				("VICTOR", Plain(victor == 0 ? "" : w.Text("OHP_MAIN_WON_BY", ", and it ended in $A$ $ADJ$ victory", ("A", w.A(winner)), ("ADJ", winner))))));
			page.Sections.Add(section);
		}

		// In the news: the latest great battles, wars and annexations.
		var news = new List<(long Hour, List<CPediaRun> Runs)>();
		// The bloodiest land battles of the last two months, not every air raid of the last day.
		long Ended(int b) => r.EngagementsOf(b).Max(e => r.Eng(e).End);
		foreach (int b in battles.Where(b => r.Eng(b).Kind == ECombatKind.Land && Ended(b) >= r.State.TotalHours - 60 * 24)
			.OrderByDescending(r.LandMenLost).Take(6))
		{
			long end = r.EngagementsOf(b).Max(e => r.Eng(e).End);
			int victor = r.Victor(b);
			news.Add((end, victor != 0
				? w.Runs("OHP_NEWS_BATTLE_WON", "$ADJ$ forces won the $B$ ($DATE$).", ("ADJ", Plain(r.Adjective(r.CampCountries(b, victor).FirstOrDefault() ?? ""))), ("B", Battle(r, b)),
					("DATE", Plain(CPediaWords.DayMonth(w, end))))
				: w.Runs("OHP_NEWS_BATTLE", "The $B$ ended without a victor ($DATE$).", ("B", Battle(r, b)), ("DATE", Plain(CPediaWords.DayMonth(w, end))))));
		}
		for (int row = wars.Count - 1; row >= 0 && row >= wars.Count - 3; row--)
		{
			int war = wars[row, CPediaRecord.C(wars, "war")];
			news.Add((wars.Hours[row], w.Runs("OHP_NEWS_WAR", "The $WAR$ broke out ($DATE$).", ("WAR", War(r, war)), ("DATE", Plain(w.Date(wars.Hours[row]))))));
		}
		for (int row = annexed.Count - 1; row >= 0 && row >= annexed.Count - 3; row--)
		{
			news.Add((annexed.Hours[row], w.Runs("OHP_NEWS_ANNEXED", "$C$ was annexed by $BY$ ($DATE$).", ("C", Prose(r, r.Text(annexed[row, CPediaRecord.C(annexed, "country")]))),
				("BY", Prose(r, r.Text(annexed[row, CPediaRecord.C(annexed, "by")]))), ("DATE", Plain(w.Date(annexed.Hours[row]))))));
		}
		if (news.Count > 0)
		{
			var section = new CPediaSection(w.Text("OHP_MAIN_NEWS", "In the news"));
			foreach (var item in news.OrderByDescending(n => n.Hour).Take(8))
			{
				section.Text(Join(Plain("• "), item.Runs));
			}
			page.Sections.Add(section);
		}

		// On this day, in the years before.
		var today = r.State.Date;
		var onThisDay = battles.Where(b => { var d = CPediaRecord.DateOf(r.Eng(b).Start); return d.Month == today.Month && d.Day == today.Day && d.Year < today.Year; })
			.OrderByDescending(r.LandMenLost).Take(5).ToList();
		if (onThisDay.Count > 0)
		{
			var section = new CPediaSection(w.Text("OHP_MAIN_ON_THIS_DAY", "On this day"));
			foreach (int b in onThisDay)
			{
				section.Text(w.Runs("OHP_MAIN_ON_DAY", "$YEAR$ – The $B$ began.", ("YEAR", Plain(CPediaRecord.DateOf(r.Eng(b).Start).Year.ToString())), ("B", Battle(r, b))));
			}
			page.Sections.Add(section);
		}

		// Did you know: the largest pocket, the longest battle, the commander and the unit in most battles.
		var know = new CPediaSection(w.Text("OHP_MAIN_DID_YOU_KNOW", "Did you know…"));
		if (pockets.Count > 0)
		{
			int big = Enumerable.Range(0, pockets.Count).OrderByDescending(row => pockets[row, CPediaRecord.C(pockets, "men")]).First();
			know.Text(Join(Plain(w.Text("OHP_DYK_POCKET", "• … that the largest encirclement, the ")),
				new List<CPediaRun> { new(CPediaPocketPage.Name(r, big), new CPediaAddress(EPediaKind.Pocket, pockets[big, CPediaRecord.C(pockets, "pocket")].ToString())) },
				Plain(w.Text("OHP_DYK_POCKET_2", ", trapped $N$ men?", ("N", CPediaWords.Figure(pockets[big, CPediaRecord.C(pockets, "men")]))))));
		}
		if (battles.Count > 0)
		{
			long Days(int b) => (r.EngagementsOf(b).Max(e => r.Eng(e).End) - r.Eng(b).Start) / 24;
			int longest = battles.OrderByDescending(Days).First();
			know.Text(Join(Plain(w.Text("OHP_DYK_LONGEST", "• … that the ")), Battle(r, longest),
				Plain(w.Text("OHP_DYK_LONGEST_2", " lasted $N$ days, the longest of the playthrough?", ("N", Days(longest).ToString())))));
		}
		if (leaders.Count > 0)
		{
			var top = leaders.OrderByDescending(p => p.Value).First();
			know.Text(Join(Plain("• … " + w.Text("OHP_DYK_THAT", "that") + " "), Leader(r, top.Key),
				Plain(w.Text("OHP_DYK_LEADER", " led in $N$ engagements, more than any other commander?", ("N", top.Value.ToString())))));
		}
		if (unitBattles.Count > 0)
		{
			var top = unitBattles.OrderByDescending(p => p.Value).First();
			know.Text(Join(Plain("• … " + w.Text("OHP_DYK_THAT", "that") + " "), Unit(r, top.Key),
				Plain(w.Text("OHP_DYK_UNIT", " fought in $N$ engagements, more than any other unit?", ("N", top.Value.ToString())))));
		}
		var marched = r.DivisionKm();
		if (marched.Count > 0)
		{
			var top = marched.OrderByDescending(p => p.Value).First();
			know.Text(Join(Plain("• … " + w.Text("OHP_DYK_THAT", "that") + " "), Unit(r, top.Key),
				Plain(w.Text("OHP_DYK_MARCH", " moved some $KM$ km over the playthrough, further than any other division?", ("KM", CPediaWords.Figure((long)Math.Round(top.Value / 100) * 100))))));
		}
		CPlaythroughTable raids = r.T("convoy_raid");
		if (raids.Count > 0)
		{
			var raider = Enumerable.Range(0, raids.Count).GroupBy(row => raids[row, CPediaRecord.C(raids, "unit")])
				.Select(g => (Unit: g.Key, Sunk: g.Sum(row => raids[row, CPediaRecord.C(raids, "escorts_before")] - raids[row, CPediaRecord.C(raids, "escorts_after")]
					+ raids[row, CPediaRecord.C(raids, "transports_before")] - raids[row, CPediaRecord.C(raids, "transports_after")]))).OrderByDescending(x => x.Sunk).First();
			if (raider.Sunk > 0)
			{
				know.Text(Join(Plain("• … " + w.Text("OHP_DYK_THAT", "that") + " "), Unit(r, raider.Unit),
					Plain(w.Text("OHP_DYK_RAIDER", " sank $N$ from convoys, more than any other raider?", ("N", w.Counted(raider.Sunk, "OHP_N_SHIPS", "ship", "ships"))))));
			}
		}
		if (know.Blocks.Count > 0)
		{
			page.Sections.Add(know);
		}

		// The wars and the great powers, sections of their own; the countries' list; the player's country.
		var warsSection = new CPediaSection(w.Text("OHP_MAIN_WARS", "Wars"));
		for (int war = r.State.Wars.Count; war >= 1; war--)
		{
			warsSection.Text(War(r, war));
		}
		var powers = new CPediaSection(w.Text("OHP_MAIN_POWERS", "Great powers"));
		foreach (var c in r.State.Countries.Where(c => OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(r.State, c.Tag) > 0)
			.OrderByDescending(c => c.TotalIc).Take(8))
		{
			powers.Text(Join(Country(r, c.Tag.Value), Plain(" – " + w.Text("OHP_N_IC", "$N$ IC", ("N", c.TotalIc.ToString())))));
		}
		powers.Text(Join(Plain(w.Text("OHP_MAIN_SEE", "See ")), new List<CPediaRun> { new(w.Text("OHP_MAIN_ALL_COUNTRIES_LOWER", "every country"), new CPediaAddress(EPediaKind.Countries, "")) },
			player.Length > 0 ? Join(Plain(w.Text("OHP_MAIN_OR_YOURS", ", or your own: ")), Country(r, player)) : new(), Plain(".")));

		// Two columns, as an encyclopedia's front page: the featured battle and did-you-know on the left, the news, this day,
		// the wars and the powers on the right.
		string Heading(CPediaSection x) => x.Heading;
		var left = page.Sections.Where(x => Heading(x) == w.Text("OHP_MAIN_FEATURED", "From today's featured battle") || Heading(x) == w.Text("OHP_MAIN_DID_YOU_KNOW", "Did you know…")).ToList();
		var right = page.Sections.Except(left).ToList();
		left.Add(warsSection);
		right.Add(powers);
		page.Sections.Clear();
		page.Sections.AddRange(left);
		page.Sections.AddRange(right);
		page.SplitAt = left.Count;
		return page;
	}
}
