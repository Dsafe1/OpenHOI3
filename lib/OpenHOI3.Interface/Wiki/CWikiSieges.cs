using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The sieges (<c>docs/mechanics/wiki.md</c>, section 4, <i>Encirclement</i>): a province of victory points named by an
/// encirclement - its province of most victory points as it formed - held inside it for <see cref="SiegeDays"/> days or
/// more: from the day the pocket formed to the day the place changed hands, or the pocket ended, or today. Not a battle:
/// a battle of its kind is fought there, a "Siege of X" of the game's engagements (section 2); this is the place's time cut
/// off. A siege has no page of its own: its pocket's page tells it in a sentence (<see cref="Told"/>), and the lists, the
/// stories and a province's hatnote link there.
/// </summary>
public static class CWikiSieges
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
			if (over >= 0 && CWikiRecord.EndSeen(wars, over) && Math.Abs(wars.Hours[over] - pocketEnd) <= CGameState.HoursPerDay)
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

	/// <summary>
	/// A pocket's siege in a sentence of its page's lead, or none where its place was no siege: "The siege of Novgorod, worth
	/// two victory points, lasted 101 days: it passed to Germany on 2 March 1942." - its fall, and the battle it fell in.
	/// </summary>
	public static List<CWikiRun> Told(CWikiRecord r, int pocket)
	{
		var sieges = Sieges(r);
		if (sieges.FirstOrDefault(x => x.Pocket == pocket) is not { } s)
		{
			return new();
		}
		CWikiWords w = r.Words;
		var place = Plain(r.Province(s.Province));
		var points = Plain(w.Counted(r.State.Province(s.Province).Points, "WIKI_N_VICTORY_POINTS", "victory point", "victory points"));
		var days = Plain(w.Counted(s.Days, "WIKI_N_DAYS", "day", "days"));
		var date = Plain(s.End >= 0 ? w.Date(s.End) : "");
		if (s.End < 0)
		{
			return w.Runs("WIKI_POCKET_SIEGE_NOW", "The siege of $PLACE$, worth $POINTS$, has lasted $DAYS$ so far.", ("PLACE", place), ("POINTS", points), ("DAYS", days));
		}
		if (s.Fell)
		{
			// Fallen in a battle there, ended in the hour it changed hands; else only passed.
			return s.Battle != 0
				? w.Runs("WIKI_POCKET_SIEGE_FELL_IN", "The siege of $PLACE$, worth $POINTS$, lasted $DAYS$: it fell to $C$ on $DATE$, in the $BATTLE$.",
					("PLACE", place), ("POINTS", points), ("DAYS", days), ("C", Prose(r, s.FellTo)), ("DATE", date), ("BATTLE", Battle(r, s.Battle)))
				: w.Runs("WIKI_POCKET_SIEGE_PASSED", "The siege of $PLACE$, worth $POINTS$, lasted $DAYS$: it passed to $C$ on $DATE$.",
					("PLACE", place), ("POINTS", points), ("DAYS", days), ("C", Prose(r, s.FellTo)), ("DATE", date));
		}
		return w.Runs("WIKI_POCKET_SIEGE_HELD", "The siege of $PLACE$, worth $POINTS$, lasted $DAYS$, as long as the pocket.", ("PLACE", place), ("POINTS", points), ("DAYS", days));
	}

	/// <summary>A link to the pocket a siege is told in, by the pocket's name: "Novgorod pocket".</summary>
	public static List<CWikiRun> PocketLink(CWikiRecord r, CSiege s)
	{
		CPlaythroughTable started = r.T("pocket_started");
		int row = started.Where(CWikiRecord.C(started, "pocket"), s.Pocket).FirstOrDefault(-1);
		return new List<CWikiRun> { new(row < 0 ? Title(r, s) : CWikiPocketPage.Name(r, row), Address(s)) };
	}

	/// <summary>Where a siege is told: its pocket's page.</summary>
	public static CWikiAddress Address(CSiege s) => new(EWikiKind.Pocket, s.Pocket.ToString(CultureInfo.InvariantCulture));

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

	/// <summary>"from 28 February to 7 May 1937", "from 3 December 1941 to 8 January 1942".</summary>
	public static string FromTo(CWikiWords w, long from, long to)
	{
		CDate a = CWikiRecord.DateOf(from), b = CWikiRecord.DateOf(to);
		string first = a.Year == b.Year ? $"{a.Day} {w.Month(a.Month)}" : w.Date(from);
		return w.Text("WIKI_FROM_TO", "from $FROM$ to $TO$", ("FROM", first), ("TO", w.Date(to)));
	}
}
