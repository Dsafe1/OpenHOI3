using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's capital as it stood (<c>docs/mechanics/wiki.md</c>, section 9, <i>A country's capital on a past page</i>):
/// from the record's <c>capital_moved</c>, kept from 4 December 2026. The table's first rows, written as the record begins
/// to keep it - a new game's first hour, or the first load of a save from before - hold each country's capital as it
/// stood then, <c>from</c> and <c>to</c> alike; every row after is a move, written as the day turns after it. Before the
/// table's first hour, and in a record that never kept it, a capital in the past is not known.
/// </summary>
public static class CWikiCapitals
{
	/// <summary>The hour from which the record speaks for every capital, or -1 where it never kept them.</summary>
	public static long KeptSince(CWikiRecord r)
	{
		CPlaythroughTable moved = r.Full("capital_moved");
		return moved.Count > 0 ? moved.Hours[0] : -1;
	}

	/// <summary>
	/// A country's capital at an hour: the province, 0 where it had none, null where the record does not know - an hour
	/// before it kept capitals. At the game's own hour or after, the game's capital. A move is read from the day's turn
	/// after it, as the record writes it.
	/// </summary>
	public static int? At(CWikiRecord r, string tag, long hour)
	{
		if (hour >= r.State.TotalHours)
		{
			return r.State.Country(new CCountryTag(tag))?.Capital ?? 0;
		}
		long since = KeptSince(r);
		if (since < 0 || hour < since)
		{
			return null;
		}
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return 0;
		}
		CPlaythroughTable moved = r.Full("capital_moved");
		int last = moved.Where(CWikiRecord.C(moved, "country"), code, 0, hour + 1).LastOrDefault(-1);
		return last >= 0 ? moved[last, CWikiRecord.C(moved, "to")] : 0;
	}

	/// <summary>A country's capital as the pages are written: the game's now, or as of a past record - null where not known.</summary>
	public static int? Of(CWikiRecord r, CCountry country) => r.Past ? At(r, country.Tag.Value, r.Now) : country.Capital;

	/// <summary>Whether a province was some country's capital at an hour, by the record; false where it does not know.</summary>
	public static bool WasCapital(CWikiRecord r, int province, long hour)
	{
		if (province <= 0 || KeptSince(r) is var since && (since < 0 || hour < since))
		{
			return false;
		}
		CPlaythroughTable moved = r.Full("capital_moved");
		foreach (int row in moved.Where(CWikiRecord.C(moved, "to"), province, 0, hour + 1))
		{
			if (At(r, r.Text(moved[row, CWikiRecord.C(moved, "country")]), hour) == province)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Every province the record read holds as a country's capital at some hour - as it began to keep them, and each moved
	/// to - with the first country it was a capital of; none where the record never kept capitals.
	/// </summary>
	public static List<(int Province, string Tag)> Ever(CWikiRecord r)
	{
		var found = new Dictionary<int, string>();
		CPlaythroughTable moved = r.T("capital_moved");
		int country = CWikiRecord.C(moved, "country"), to = CWikiRecord.C(moved, "to");
		for (int row = 0; row < moved.Count; row++)
		{
			if (moved[row, to] > 0)
			{
				found.TryAdd(moved[row, to], r.Text(moved[row, country]));
			}
		}
		return found.Select(pair => (pair.Key, pair.Value)).ToList();
	}
}
