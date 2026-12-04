using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// When a country was made a puppet (<c>docs/mechanics/wiki.md</c>, section 4, <i>A country's life</i>). The record writes
/// a change of overlord (<c>overlord</c>) as a day turns, beside the day before; the making itself - a war goal enforced,
/// an effect - is written in its own hour where it made the country leave a war (<c>war_side</c>, left as a puppet) or
/// gave it land (<c>province_owner</c>, as a puppet). A page dates the making by that hour where the day before the
/// overlord's row holds one, so that the war's page, the country's and the papers give the one day.
/// </summary>
public static class CWikiPuppets
{
	/// <summary>The hour an <c>overlord</c> row's change was made: its settling's hour in the day before the row, its first hour too, else the row's own.</summary>
	public static long Hour(CWikiRecord r, int row)
	{
		CPlaythroughTable overlords = r.T("overlord");
		long at = overlords.Hours[row];
		int country = overlords[row, CWikiRecord.C(overlords, "country")], to = overlords[row, CWikiRecord.C(overlords, "to")];
		if (to == 0)
		{
			return at;
		}
		// The day before the row, its first hour too: a making by a command drained after a midnight's look - an event's
		// answer - is written that midnight, and its overlord's row at the next.
		long from = at - CGameState.HoursPerDay;
		CPlaythroughTable sides = r.T("war_side");
		foreach (int side in sides.Where(CWikiRecord.C(sides, "country"), country, from, at + 1))
		{
			if (sides[side, CWikiRecord.C(sides, "joined")] == 0 && sides[side, CWikiRecord.C(sides, "how")] == (int)ESettlement.Puppet
				&& sides[side, CWikiRecord.C(sides, "by")] == to)
			{
				return sides.Hours[side];
			}
		}
		CPlaythroughTable owners = r.T("province_owner");
		foreach (int owner in owners.Where(CWikiRecord.C(owners, "to"), country, from, at + 1))
		{
			if (owners[owner, CWikiRecord.C(owners, "how")] == (int)ESettlement.Puppet)
			{
				return owners.Hours[owner];
			}
		}
		return at;
	}
}
