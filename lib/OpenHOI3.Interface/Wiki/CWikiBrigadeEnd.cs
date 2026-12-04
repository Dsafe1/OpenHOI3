using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How a brigade's stay in a unit ended where it never moved out of it (<c>wiki.md</c>, section 4, <i>Unit</i>): its row of
/// <c>brigade_removed</c> - gone from the game, when and why - or still in it, or not recorded. The table was kept from
/// 4 December 2026, so a stay of a game recorded before may have ended untold: such a stay is "not recorded" unless the
/// record or the game shows the brigade still in the unit since the table was kept, never guessed either way.
/// </summary>
public static class CWikiBrigadeEnd
{
	/// <summary>
	/// The cell of a stay with no move out (<paramref name="from"/> its start; <paramref name="goneAt"/> the unit's end, -1
	/// in service) and the hour it sorts by: the end's, or the last of all for one still in it.
	/// </summary>
	public static (List<CWikiRun> Cell, long Key) Left(CWikiRecord r, int unit, int brigade, long from, long goneAt)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable removed = r.T("brigade_removed");
		int row = removed.Where(CWikiRecord.C(removed, "brigade"), brigade, from).FirstOrDefault(-1);
		if (row >= 0)
		{
			var why = (EUnitRemoval)removed[row, CWikiRecord.C(removed, "reason")];
			return (Plain(w.Text("WIKI_CAT_FATE", "$WHY$, $DATE$", ("WHY", CWikiUnitPage.Why(w, why)), ("DATE", w.ShortDate(removed.Hours[row])))),
				removed.Hours[row]);
		}
		// Still in service: its unit is, and the record or the game shows the brigade in it - no end to tell.
		if (goneAt < 0 && StillIn(r, unit, brigade, from))
		{
			return (Plain("–"), long.MaxValue);
		}
		// Not known to be in it, or gone with its unit and told nowhere: the unit went before the record kept brigades' ends.
		return (Plain(w.Text("WIKI_NOT_RECORDED_CELL", "Not recorded")), long.MaxValue - 1);
	}

	/// <summary>
	/// The hour from which every brigade's end is surely recorded: the first row of <c>brigade_removed</c>, or the first
	/// month <c>country_reinforced</c> wrote, which were begun together - long.MaxValue for a record that kept neither.
	/// Read from the whole record, not the tables cut at a past page's day: on a day before their first row the record
	/// still kept brigades' ends from then, so a stay with none by that day is in its unit, not unrecorded.
	/// </summary>
	public static long KeptFrom(CWikiRecord r)
	{
		long kept = long.MaxValue;
		CPlaythroughTable reinforced = r.Full("country_reinforced"), removed = r.Full("brigade_removed");
		if (reinforced.Count > 0)
		{
			kept = Math.Max(r.Began, CWikiRecord.MonthStart(CWikiRecord.MonthOf(reinforced.Hours[0] - 1)));
		}
		if (removed.Count > 0)
		{
			kept = Math.Min(kept, removed.Hours[0]);
		}
		return kept;
	}

	/// <summary>
	/// Whether a brigade with no end recorded is in its unit as the pages are written: its stay begun after brigades' ends
	/// were kept, or shown in the unit since by the whole record - a move out or an end after then - or by the game now.
	/// </summary>
	private static bool StillIn(CWikiRecord r, int unit, int brigade, long from)
	{
		long kept = KeptFrom(r);
		if (from >= kept)
		{
			return true;
		}
		if (kept == long.MaxValue)
		{
			return InUnitNow(r, unit, brigade);
		}
		CPlaythroughTable removed = r.Full("brigade_removed"), moved = r.Full("brigade_moved");
		if (removed.Where(CWikiRecord.C(removed, "brigade"), brigade, kept).Any(row => removed[row, CWikiRecord.C(removed, "unit")] == unit)
			|| moved.Where(CWikiRecord.C(moved, "brigade"), brigade, kept).Any(row => moved[row, CWikiRecord.C(moved, "from")] == unit))
		{
			return true;
		}
		return InUnitNow(r, unit, brigade);
	}

	/// <summary>Whether the game's unit of that id holds the brigade now: as of a past day too, a brigade never coming back.</summary>
	private static bool InUnitNow(CWikiRecord r, int unit, int brigade)
	{
		CUnit? found = r.LiveUnit(unit);
		if (found is null && r.Past)
		{
			foreach (CCountry country in r.State.Countries)
			{
				found = country.AllUnits().FirstOrDefault(u => u.Id == unit) ?? country.LentUnits.FirstOrDefault(u => u.Id == unit);
				if (found is not null)
				{
					break;
				}
			}
		}
		return found is not null && found.SubUnits.Any(b => b.Id == brigade);
	}
}
