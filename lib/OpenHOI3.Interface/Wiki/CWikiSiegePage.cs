using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A siege, <c>wiki://siege/&lt;pocket&gt;</c> (<c>docs/mechanics/wiki.md</c>, section 4, <i>Siege</i>): a province of
/// victory points named by an encirclement - its province of most victory points as it formed - held inside it for
/// <see cref="SiegeDays"/> days or more: from the day the pocket formed to the day the place changed hands, or the
/// pocket ended, or today. Not a battle: a battle of its kind is fought there, a "Siege of X" of the game's
/// engagements (section 2); this is the place's time cut off.
/// </summary>
public static class CWikiSiegePage
{
	/// <summary>The days a place must be held inside a pocket to be a siege, both ends counted, as a battle's days are.</summary>
	public const int SiegeDays = 30;

	/// <summary>
	/// A siege: its pocket, the place, who held it and who cut it off, the war, when the pocket formed, when the siege
	/// ended (-1 still), whether it ended in the place's fall - to whom, in which battle - else the pocket's end.
	/// </summary>
	public sealed record CSiege(int Pocket, int Province, string Holder, string Encircler, int War, long Formed, long End, bool Fell, string FellTo,
		int Battle, int Outcome, long Days);

	/// <summary>
	/// Every siege the record holds, in the order the pockets formed: worked out once for a reading of the record at an
	/// hour, and shared - the sieges' and encirclements' stories, a province's history and the lists ask it of the same
	/// record. Not to be changed by those who ask.
	/// </summary>
	public static List<CSiege> Sieges(CWikiRecord r)
	{
		long now = r.Now;
		if (r.SiegesFound is { } kept && kept.Hour == now)
		{
			return kept.Sieges;
		}
		List<CSiege> sieges = Find(r);
		r.SiegesFound = (now, sieges);
		return sieges;
	}

	private static List<CSiege> Find(CWikiRecord r)
	{
		CPlaythroughTable started = r.T("pocket_started"), ended = r.T("pocket_ended"), wars = r.T("war_ended");
		var sieges = new List<CSiege>();
		long now = r.Now;
		for (int row = 0; row < started.Count; row++)
		{
			int province = started[row, CWikiRecord.C(started, "province")];
			if (province <= 0 || province >= r.State.Provinces.Count || r.State.Province(province).Points <= 0)
			{
				continue;
			}
			int pocket = started[row, CWikiRecord.C(started, "pocket")];
			long formed = started[row, CWikiRecord.C(started, "formed")];
			int e = ended.Where(CWikiRecord.C(ended, "pocket"), pocket).FirstOrDefault(-1);
			long pocketEnd = e >= 0 ? ended.Hours[e] : -1;
			int outcome = e >= 0 ? ended[e, CWikiRecord.C(ended, "outcome")] : -1;
			int war = started[row, CWikiRecord.C(started, "war")];
			// A pocket that ended as its war did, within a day: neither relieved nor broken, as its own page tells it.
			int over = war == 0 || e < 0 ? -1 : wars.Where(CWikiRecord.C(wars, "war"), war).FirstOrDefault(-1);
			if (over >= 0 && Math.Abs(wars.Hours[over] - pocketEnd) <= CGameState.HoursPerDay)
			{
				outcome = CWikiPocketPage.WithTheWar;
			}
			// The place's first change of hands after the pocket formed, where it came before the pocket's end.
			var fall = r.ControlOf(province).FirstOrDefault(c => c.Hour > formed && (pocketEnd < 0 || c.Hour <= pocketEnd));
			bool fell = fall.To is { Length: > 0 };
			long end = fell ? fall.Hour : pocketEnd;
			long days = CWikiRecord.Days(formed, end >= 0 ? end : now);
			if (days < SiegeDays)
			{
				continue;
			}
			int battle = 0;
			if (fell)
			{
				foreach (int b in r.AllBattles().Where(b => r.Eng(b).Province == province))
				{
					if (r.EngagementsOf(b).Any(n => !r.Eng(n).Ongoing && r.Eng(n).End == fall.Hour))
					{
						battle = b;
						break;
					}
				}
			}
			sieges.Add(new CSiege(pocket, province, r.Text(started[row, CWikiRecord.C(started, "country")]), r.Text(started[row, CWikiRecord.C(started, "encircler")]),
				war, formed, end, fell, fell ? fall.To : "", battle, outcome, days));
		}
		return sieges;
	}

	/// <summary>An encirclement's hatnote to the siege of the place it is named after: "For the siege of the city, see Siege of X."</summary>
	public static void Hatnote(CWikiRecord r, CWikiPage page, int pocket)
	{
		var sieges = Sieges(r);
		if (sieges.FirstOrDefault(s => s.Pocket == pocket) is { } siege)
		{
			page.Hatnotes.Add(r.Words.Runs("WIKI_HATNOTE_POCKET_SIEGE", "For the siege of $PLACE$, see $SIEGE$.", ("PLACE", Plain(r.Province(siege.Province))),
				("SIEGE", new List<CWikiRun> { new(Title(r, siege, sieges), Address(siege)) })));
		}
	}

	public static CWikiAddress Address(CSiege s) => new(EWikiKind.Siege, s.Pocket.ToString(CultureInfo.InvariantCulture));

	/// <summary>Its years, "1941", "1941–43", or "1942–" for one going on.</summary>
	public static string Years(CSiege s)
	{
		int from = CWikiRecord.DateOf(s.Formed).Year;
		if (s.End < 0)
		{
			return $"{from}–";
		}
		int to = CWikiRecord.DateOf(s.End).Year;
		return from == to ? from.ToString(CultureInfo.InvariantCulture) : $"{from}–{to % 100:00}";
	}

	/// <summary>
	/// Its title, "Siege of Leningrad", with its years where another siege of the place, or a battle of the game's called a
	/// siege of it, shares the name: "Siege of Leningrad (1941–43)".
	/// </summary>
	public static string Title(CWikiRecord r, CSiege s, IReadOnlyList<CSiege>? all = null)
	{
		string plain = r.Words.Text("WIKI_SIEGE_OF", "Siege of $PLACE$", ("PLACE", r.Province(s.Province)));
		bool shared = (all ?? Sieges(r)).Count(x => x.Province == s.Province) > 1
			|| r.AllBattles().Any(b => r.Eng(b).Province == s.Province && r.BattleName(b).EndsWith(plain, StringComparison.Ordinal));
		return shared ? $"{plain} ({Years(s)})" : plain;
	}

	public static CWikiPage? Build(CWikiRecord r, int pocket)
	{
		var sieges = Sieges(r);
		CSiege? s = sieges.FirstOrDefault(x => x.Pocket == pocket);
		if (s is null)
		{
			return null;
		}
		CWikiWords w = r.Words;
		string title = Title(r, s, sieges), place = r.Province(s.Province);
		bool still = s.End < 0;
		long until = still ? r.Now : s.End;
		CPlaythroughTable started = r.T("pocket_started");
		int row = started.Where(CWikiRecord.C(started, "pocket"), pocket).FirstOrDefault(-1);
		var pocketLink = new List<CWikiRun> { new(CWikiPocketPage.Name(r, row), new CWikiAddress(EWikiKind.Pocket, pocket.ToString(CultureInfo.InvariantCulture))) };
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Siege, pocket.ToString(CultureInfo.InvariantCulture)), title)
		{
			Kind = w.Text("WIKI_KIND_SIEGE", "Siege"),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.Today)))),
			InfoboxTitle = title,
			MapProvince = s.Province,
		};
		page.Hatnotes.Add(w.Runs("WIKI_HATNOTE_SIEGE_POCKET", "For the encirclement as a whole, see the $POCKET$.", ("POCKET", pocketLink)));
		if (s.War > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PART_OF", "Part of"), Value = War(r, s.War) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(still ? w.OpenSpan(s.Formed) : w.Span(s.Formed, s.End)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LOCATION", "Location"), Value = Province(r, s.Province) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RESULT", "Result"), Value = Result(r, s) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DURATION", "Duration"), Value = Plain(w.Counted(s.Days, "WIKI_N_DAYS", "day", "days")) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ENCIRCLEMENT", "Encirclement"), Value = pocketLink });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BELLIGERENTS", "Belligerents"), Band = true });
		page.Infobox.Add(new CWikiInfoRow { Left = Country(r, s.Holder), Right = Country(r, s.Encircler) });

		// The lead: what, where, whose, by whom, when, how long, and how it ended.
		int points = r.State.Province(s.Province).Points;
		page.Lead.AddRange(w.Runs(still ? "WIKI_SIEGE_LEAD_NOW" : "WIKI_SIEGE_LEAD",
			still ? "The $TITLE$ is the encirclement of $PLACE$, worth $POINTS$, held by $HOLDER$ and cut off by $ENCIRCLER$ since $DATE$. "
				: "The $TITLE$ was the encirclement of $PLACE$, worth $POINTS$, held by $HOLDER$ and cut off by $ENCIRCLER$ $SPAN$. ",
			("TITLE", Bold(title)), ("PLACE", Province(r, s.Province)), ("POINTS", Plain(w.Counted(points, "WIKI_N_VICTORY_POINTS", "victory point", "victory points"))),
			("HOLDER", Prose(r, s.Holder)), ("ENCIRCLER", Prose(r, s.Encircler)), ("DATE", Plain(w.Date(s.Formed))), ("SPAN", Plain(still ? "" : FromTo(w, s.Formed, s.End)))));
		page.Lead.AddRange(Plain(w.Text(still ? "WIKI_SIEGE_LASTED_NOW" : "WIKI_SIEGE_LASTED", still ? "It has lasted $N$. " : "It lasted $N$. ",
			("N", w.Counted(s.Days, "WIKI_N_DAYS", "day", "days")))));
		if (!still)
		{
			page.Lead.AddRange(Ending(r, s, place));
		}
		// The units lost at the place while it was cut off - destroyed, sunk, cut off; not merged or disbanded.
		CPlaythroughTable removed = r.T("unit_removed");
		int lost = 0;
		for (int i = removed.FirstAtOrAfter(s.Formed); i < removed.Count && removed.Hours[i] <= until; i++)
		{
			lost += removed[i, CWikiRecord.C(removed, "province")] == s.Province
				&& CWikiCategories.IsLoss((OpenHOI3.Sim.Units.EUnitRemoval)removed[i, CWikiRecord.C(removed, "reason")]) ? 1 : 0;
		}
		if (lost > 0)
		{
			page.Lead.AddRange(Plain(" " + CWikiWords.Capital(still
				? w.Counted(lost, "WIKI_SIEGE_N_LOST_NOW", "unit has been lost there.", "units have been lost there.")
				: w.Counted(lost, "WIKI_SIEGE_N_LOST", "unit was lost there.", "units were lost there."))));
		}

		// The battles fought at the place while it was cut off, and the units lost there.
		var battles = r.AllBattles().Where(b => r.Eng(b).Province == s.Province && r.Eng(b).Start >= s.Formed && r.Eng(b).Start <= until)
			.OrderBy(b => r.Eng(b).Start).ThenBy(b => b).ToList();
		if (battles.Count > 0)
		{
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_VICTOR", "Victor"), false),
				(w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
			foreach (int b in battles)
			{
				long men = r.LandMenLost(b);
				table.Rows.Add((new List<List<CWikiRun>> { Battle(r, b), Plain(r.BattleDates(b)), CWikiBattlesPage.VictorCell(r, b), Plain(men > 0 && !r.LossesOpen(b) ? CWikiWords.Figure(men) : "–") }, false));
				table.Keys.Add(new IComparable[] { r.BattleName(b), r.Eng(b).Start, CWikiBattlesPage.VictorName(r, b), men });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			section.Text(Plain(w.Text("WIKI_SIEGE_BATTLES", "$N$ fought at $PLACE$ while it was cut off.", ("N", CWikiWords.Capital(w.Counted(battles.Count, "WIKI_N_SIEGE_BATTLES", "battle was", "battles were"))), ("PLACE", place))));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		page.Statistics.Add(new CWikiSection(w.Text("WIKI_STAT_SIEGE_RULE", "How a siege is counted")).Text(Plain(w.Text("WIKI_SIEGE_RULE",
			"A siege is a place of victory points that names an encirclement - its province of most victory points as it formed - held inside it for $N$ days or more: from the day the pocket formed to the day the place changed hands, or the pocket ended, or today, both days counted.",
			("N", SiegeDays.ToString(CultureInfo.InvariantCulture))))));
		return page;
	}

	/// <summary>"from 28 February to 7 May 1937", "from 3 December 1941 to 8 January 1942".</summary>
	public static string FromTo(CWikiWords w, long from, long to)
	{
		CDate a = CWikiRecord.DateOf(from), b = CWikiRecord.DateOf(to);
		string first = a.Year == b.Year ? $"{a.Day} {w.Month(a.Month)}" : w.Date(from);
		return w.Text("WIKI_FROM_TO", "from $FROM$ to $TO$", ("FROM", first), ("TO", w.Date(to)));
	}

	/// <summary>How it ended, in the infobox: "Fell to Germany", "Relieved", "Pocket destroyed" ... or "Ongoing".</summary>
	private static List<CWikiRun> Result(CWikiRecord r, CSiege s)
	{
		CWikiWords w = r.Words;
		if (s.End < 0)
		{
			return Plain(w.Text("WIKI_ONGOING_CAP", "Ongoing"));
		}
		if (s.Fell)
		{
			// Fallen in a battle there, ended in the hour it changed hands; else only passed.
			return s.Battle != 0 ? w.Runs("WIKI_SIEGE_FELL_TO", "Fell to $C$", ("C", Country(r, s.FellTo)))
				: w.Runs("WIKI_SIEGE_PASSED_TO", "Passed to $C$", ("C", Country(r, s.FellTo)));
		}
		return Plain(s.Outcome switch
		{
			(int)EPocketEnd.Relieved => w.Text("WIKI_SIEGE_RELIEVED", "Relieved"),
			(int)EPocketEnd.BrokeOut => w.Text("WIKI_SIEGE_BROKE_OUT", "The encircled broke out"),
			(int)EPocketEnd.Destroyed => w.Text("WIKI_SIEGE_DESTROYED", "The encircled divisions destroyed"),
			(int)EPocketEnd.Overrun => w.Text("WIKI_SIEGE_OVERRUN", "Pocket overrun"),
			(int)EPocketEnd.Joined => w.Text("WIKI_SIEGE_JOINED", "Pocket joined another"),
			CWikiPocketPage.WithTheWar => w.Text("WIKI_SIEGE_WITH_WAR", "Ended with the war"),
			_ => w.Text("WIKI_SIEGE_DISSOLVED", "Pocket dissolved"),
		});
	}

	/// <summary>How it ended, as the lead's last sentence.</summary>
	private static List<CWikiRun> Ending(CWikiRecord r, CSiege s, string place)
	{
		CWikiWords w = r.Words;
		string date = w.Date(s.End);
		if (s.Fell)
		{
			return s.Battle != 0
				? w.Runs("WIKI_SIEGE_ENDED_FELL_IN", "It ended when $PLACE$ fell to $C$ on $DATE$, in the $BATTLE$.", ("PLACE", Plain(place)), ("C", Prose(r, s.FellTo)),
					("DATE", Plain(date)), ("BATTLE", Battle(r, s.Battle)))
				: w.Runs("WIKI_SIEGE_ENDED_FELL", "It ended when $PLACE$ passed to $C$ on $DATE$.", ("PLACE", Plain(place)), ("C", Prose(r, s.FellTo)), ("DATE", Plain(date)));
		}
		return Plain(s.Outcome switch
		{
			(int)EPocketEnd.Relieved => w.Text("WIKI_SIEGE_ENDED_RELIEVED", "It ended when the pocket was relieved on $DATE$.", ("DATE", date)),
			(int)EPocketEnd.BrokeOut => w.Text("WIKI_SIEGE_ENDED_BROKE_OUT", "It ended when the encircled broke out on $DATE$.", ("DATE", date)),
			(int)EPocketEnd.Destroyed => w.Text("WIKI_SIEGE_ENDED_DESTROYED", "It ended when the last of the encircled divisions was destroyed on $DATE$.", ("DATE", date)),
			(int)EPocketEnd.Overrun => w.Text("WIKI_SIEGE_ENDED_OVERRUN", "It ended when the pocket was overrun on $DATE$.", ("DATE", date)),
			(int)EPocketEnd.Joined => w.Text("WIKI_SIEGE_ENDED_JOINED", "It ended when the pocket joined another on $DATE$.", ("DATE", date)),
			CWikiPocketPage.WithTheWar => w.Text("WIKI_SIEGE_ENDED_WAR", "It ended with the war, on $DATE$.", ("DATE", date)),
			_ => w.Text("WIKI_SIEGE_ENDED_OTHER", "The pocket ended on $DATE$.", ("DATE", date)),
		});
	}
}
