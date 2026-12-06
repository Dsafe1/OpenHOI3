using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A lost unit's or ship's last paragraph (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*): what the lead's
/// sentence of its end does not say - the battle it fell in and how long it had fought there, the others of its country
/// lost in that battle, the fleet that was carrying it, its last commander where the page has not named him, a ship's
/// fleetmates sunk beside it and the divisions lost aboard - under "Loss", or "Last stand" where the record proves one.
/// Nothing where the record ties its end to nothing more than the lead says.
/// </summary>
public static class CWikiObituary
{
	/// <summary>A unit's: a division's, an air wing's, a fleet's lost whole.</summary>
	public static void AddUnit(CWikiRecord r, CWikiPage page, int id)
	{
		if (r.Fallen.OfUnit(id) is not { } loss)
		{
			return;
		}
		CWikiWords w = r.Words;
		CWikiFallen fallen = r.Fallen;
		var said = new List<CWikiRun>();
		void Say(List<CWikiRun> sentence)
		{
			if (said.Count > 0)
			{
				said.Add(CWikiRun.Plain(" "));
			}
			said.AddRange(sentence);
		}
		bool stand = fallen.LastStand(loss, out int defended);
		if (loss.Engagement != 0 && loss.Carrier == 0)
		{
			int battle = r.BattleOf(loss.Engagement);
			// Its battles in the order it first fought in each: this one's place among them, and the day it joined it.
			CPlaythroughTable units = r.T("battle_unit");
			var firsts = new Dictionary<int, long>();
			foreach (int row in units.Where(CWikiRecord.C(units, "unit"), id))
			{
				int n = units[row, CWikiRecord.C(units, "battle")];
				if (r.IsEngagement(n))
				{
					int b = r.BattleOf(n);
					firsts[b] = firsts.TryGetValue(b, out long was) ? System.Math.Min(was, r.Eng(n).Start) : r.Eng(n).Start;
				}
			}
			long joined = firsts.GetValueOrDefault(battle, r.Eng(loss.Engagement).Start);
			int place = firsts.Count(p => p.Value < joined || (p.Value == joined && p.Key <= battle));
			string which = place == 1 ? w.Text("WIKI_OBIT_FIRST_BATTLE", "its first battle") : w.Text("WIKI_OBIT_NTH_BATTLE", "its $N$ battle", ("N", w.Ordinal(place).ToLowerInvariant()));
			Say(joined / OpenHOI3.Sim.CGameState.HoursPerDay == loss.Hour / OpenHOI3.Sim.CGameState.HoursPerDay
				? w.Runs("WIKI_OBIT_FELL_SAME_DAY", "It fell in the $BATTLE$, $WHICH$, on the day it joined it.", ("BATTLE", Battle(r, battle)), ("WHICH", Plain(which)))
				: w.Runs("WIKI_OBIT_FELL", "It fell in the $BATTLE$, $WHICH$, which it had joined on $DATE$.", ("BATTLE", Battle(r, battle)), ("WHICH", Plain(which)),
					("DATE", Plain(w.Date(joined)))));
			// The others of its country lost in the same battle.
			int alongside = fallen.All.Count(l => l != loss && l.Owner == loss.Owner && l.Kind == loss.Kind && l.Engagement != 0 && r.BattleOf(l.Engagement) == battle);
			if (alongside > 0)
			{
				string kinds = loss.Kind == EWikiLossKind.AirWing ? w.Text("WIKI_OBIT_WINGS", "air wings") : w.Text("WIKI_OBIT_DIVISIONS", "divisions");
				Say(Plain(w.Text("WIKI_OBIT_ALONGSIDE", "It was one of $N$ $ADJ$ $KINDS$ lost in that battle.", ("N", w.Count(alongside + 1)),
					("ADJ", r.Adjective(loss.Owner)), ("KINDS", kinds))));
			}
		}
		if (loss.Carrier != 0)
		{
			Say(loss.Engagement != 0
				? w.Runs("WIKI_OBIT_ABOARD_BATTLE", "It was being carried by the $CARRIER$, which was lost in the $BATTLE$.", ("CARRIER", Unit(r, loss.Carrier)), ("BATTLE", Battle(r, loss.Engagement)))
				: w.Runs("WIKI_OBIT_ABOARD", "It was being carried by the $CARRIER$, which was lost in the same hour.", ("CARRIER", Unit(r, loss.Carrier))));
		}
		// Its last commander, where the page has not named him beside his dates: a unit of more than two has them in a table.
		CPlaythroughTable leaders = r.T("unit_leader");
		int commanders = leaders.Where(CWikiRecord.C(leaders, "unit"), id).Select(row => leaders[row, CWikiRecord.C(leaders, "to")]).Where(l => l != 0).Distinct().Count();
		if (loss.Leader != 0 && commanders > 2)
		{
			Say(w.Runs("WIKI_OBIT_LAST_COMMANDER", "Its last commander was $LEADER$.", ("LEADER", Leader(r, loss.Leader))));
		}
		if (stand)
		{
			Say(w.Runs("WIKI_OBIT_LAST_STAND", "It held $PLACE$ to the last: it had defended it in $N$ of the battle before it was destroyed there with no way to retreat.",
				("PLACE", Province(r, loss.Province)), ("N", Plain(w.Counted(defended, "WIKI_N_ENGAGEMENTS", "engagement", "engagements")))));
		}
		if (said.Count == 0)
		{
			return;
		}
		var section = new CWikiSection(stand ? w.Text("WIKI_SECTION_LAST_STAND", "Last stand") : w.Text("WIKI_SECTION_LOSS", "Loss"));
		section.Blocks.Add(new CWikiBlock { Paragraph = said });
		section.Explain(stand ? fallen.LastStandRule() : null);
		page.Sections.Add(section);
	}

	/// <summary>A ship's: the others of its fleet sunk beside it, its fleet's commander, and the divisions lost aboard.</summary>
	public static void AddShip(CWikiRecord r, CWikiPage page, int id)
	{
		// A ship sunk: one gone with its fleet another way - its country annexed - went down with no one.
		if (r.Fallen.OfShip(id) is not { IsSunk: true } loss || loss.Fleet == 0)
		{
			return;
		}
		CWikiWords w = r.Words;
		var said = new List<CWikiRun>();
		void Say(List<CWikiRun> sentence)
		{
			if (said.Count > 0)
			{
				said.Add(CWikiRun.Plain(" "));
			}
			said.AddRange(sentence);
		}
		// Fleetmates sunk in the same engagement, or out of one in the same hour.
		var mates = r.Fallen.All.Where(l => l.IsSunk && l.Id != id && l.Fleet == loss.Fleet
			&& (loss.Engagement != 0 ? l.Engagement == loss.Engagement : l.Hour == loss.Hour)).ToList();
		if (mates.Count > 0)
		{
			Say(mates.Count <= 3
				? w.Runs("WIKI_OBIT_MATES", "It went down with $N$ of the $FLEET$: $SHIPS$.", ("N", Plain(w.Counted(mates.Count, "WIKI_N_OTHER_SHIPS", "other ship", "other ships"))),
					("FLEET", Unit(r, loss.Fleet)), ("SHIPS", List(w, mates.Select(m => Ship(r, m.Id)))))
				: w.Runs("WIKI_OBIT_MATES_N", "It went down with $N$ of the $FLEET$.", ("N", Plain(w.Counted(mates.Count, "WIKI_N_OTHER_SHIPS", "other ship", "other ships"))),
					("FLEET", Unit(r, loss.Fleet))));
		}
		// The divisions its fleet carried, lost with it - where it was among the fleet's ships that went in that hour.
		var aboard = r.Fallen.All.Where(l => l.Carrier == loss.Fleet && l.Hour == loss.Hour).ToList();
		if (aboard.Count > 0)
		{
			Say(aboard.Count == 1
				? w.Runs("WIKI_OBIT_ABOARD_LOST_ONE", "The $UNIT$, which the fleet was carrying, was lost with it.", ("UNIT", Unit(r, aboard[0].Id)))
				: w.Runs("WIKI_OBIT_ABOARD_LOST", "$N$ the fleet was carrying were lost with it: $UNITS$.",
					("N", Plain(CWikiWords.Capital(w.Counted(aboard.Count, "WIKI_N_DIVISIONS", "division", "divisions")))), ("UNITS", List(w, aboard.Select(a => Unit(r, a.Id))))));
		}
		// Its fleet's commander only beside what else there is to tell: alone it is the lead's fleet over again.
		if (said.Count == 0)
		{
			return;
		}
		if (loss.Leader != 0)
		{
			Say(w.Runs("WIKI_OBIT_FLEET_COMMANDER", "The fleet was then commanded by $LEADER$.", ("LEADER", Leader(r, loss.Leader))));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_LOSS", "Loss"));
		section.Text(said);
		page.Sections.Add(section);
	}
}
