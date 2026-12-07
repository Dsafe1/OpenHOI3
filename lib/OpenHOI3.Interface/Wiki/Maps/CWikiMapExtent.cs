using System.Collections.Generic;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// How many land provinces each country held over the record (<c>docs/mechanics/wiki.md</c>, section 5a), exact: each land
/// province's holder as the record began - whom its first change of hands took it from, or its controller today where the
/// record tells none - and every change of hands after it in order (<c>province_controller</c>, told for every change). What
/// a country's land at its largest and a war's sides at theirs are found from.
/// </summary>
public sealed class CWikiMapExtent
{
	/// <summary>Each country's land provinces as the record began.</summary>
	public Dictionary<string, int> Start { get; } = new();

	/// <summary>Every change of a country's count, in the record's order: the hour, the country, one more or one fewer.</summary>
	public List<(long Hour, string Tag, int Delta)> Changes { get; } = new();

	public static CWikiMapExtent Of(CWikiRecord r)
	{
		var extent = new CWikiMapExtent();
		int count = r.State.Provinces.Count;
		var holders = new string[count];
		var land = new bool[count];
		for (int id = 1; id < count; id++)
		{
			if (r.State.Province(id).IsSea)
			{
				continue;
			}
			land[id] = true;
			var changes = r.ControlOf(id);
			holders[id] = changes.Count > 0 ? changes[0].From : r.FirstHolder(id);
		}
		return Counted(r, extent, holders, land, r.T("province_controller"));
	}

	/// <summary>
	/// The same of the land each country owned (<c>province_owner</c>, told for every change of owner): each land province's
	/// owner as the record began - whom its first change of owner in the whole record took it from, or its owner today where
	/// it tells none - and every change after. What a paper's enemies owning land are found from.
	/// </summary>
	public static CWikiMapExtent OwnedOf(CWikiRecord r)
	{
		var extent = new CWikiMapExtent();
		int count = r.State.Provinces.Count;
		var owners = new string[count];
		var land = new bool[count];
		var changed = new bool[count];
		CPlaythroughTable t = r.Full("province_owner");
		int province = CWikiRecord.C(t, "province"), from = CWikiRecord.C(t, "from");
		for (int row = t.Count - 1; row >= 0; row--)
		{
			if (t[row, province] is int id and > 0 && id < count)
			{
				owners[id] = r.Text(t[row, from]);
				changed[id] = true;
			}
		}
		for (int id = 1; id < count; id++)
		{
			if (!r.State.Province(id).IsSea)
			{
				land[id] = true;
				if (!changed[id])
				{
					owners[id] = r.State.Province(id).Owner?.Value ?? "";
				}
			}
		}
		return Counted(r, extent, owners, land, t);
	}

	/// <summary>Each country's count as the record began, from each land province's first holder, and after each change a table tells.</summary>
	private static CWikiMapExtent Counted(CWikiRecord r, CWikiMapExtent extent, string[] holders, bool[] land, CPlaythroughTable t)
	{
		int count = holders.Length;
		for (int id = 1; id < count; id++)
		{
			if (land[id] && holders[id] is { Length: > 0 } first)
			{
				extent.Start[first] = extent.Start.GetValueOrDefault(first) + 1;
			}
		}
		int province = CWikiRecord.C(t, "province"), to = CWikiRecord.C(t, "to");
		for (int row = 0; row < t.Count; row++)
		{
			int id = t[row, province];
			if (id <= 0 || id >= count || !land[id])
			{
				continue;
			}
			string was = holders[id], now = r.Text(t[row, to]);
			if (was == now)
			{
				continue;
			}
			if (was.Length > 0)
			{
				extent.Changes.Add((t.Hours[row], was, -1));
			}
			if (now.Length > 0)
			{
				extent.Changes.Add((t.Hours[row], now, 1));
			}
			holders[id] = now;
		}
		foreach ((long hour, string tag, int delta) in extent.Changes)
		{
			if (!extent._held.TryGetValue(tag, out var counts))
			{
				extent._held[tag] = counts = new List<(long, int)>();
			}
			counts.Add((hour, (counts.Count > 0 ? counts[^1].Held : extent.Start.GetValueOrDefault(tag)) + delta));
		}
		return extent;
	}

	/// <summary>Each country's count after each of its changes, in order.</summary>
	private readonly Dictionary<string, List<(long Hour, int Held)>> _held = new();

	/// <summary>
	/// A country's land over the record: its count at the start, at its largest and the first hour it stood so - the
	/// record's first hour where it began so - its count today, and the last hour it held any (-1 for never; today's for one
	/// holding land now).
	/// </summary>
	public (int Start, int Largest, long LargestAt, int Now, long LastHeld) Of(string tag, long began, long now)
	{
		int held = Start.GetValueOrDefault(tag), largest = held;
		long largestAt = began, lastHeld = held > 0 ? now : -1;
		int start = held;
		for (int i = 0; i < Changes.Count; i++)
		{
			(long hour, string country, int delta) = Changes[i];
			if (country != tag)
			{
				continue;
			}
			held += delta;
			// An hour's changes are taken together: its largest after the hour's last.
			bool hourEnds = true;
			for (int j = i + 1; j < Changes.Count && Changes[j].Hour == hour; j++)
			{
				if (Changes[j].Tag == tag)
				{
					hourEnds = false;
					break;
				}
			}
			if (!hourEnds)
			{
				continue;
			}
			if (held > largest)
			{
				largest = held;
				largestAt = hour;
			}
			if (held == 0)
			{
				lastHeld = hour - 1;
			}
		}
		if (held > 0)
		{
			lastHeld = now;
		}
		return (start, largest, largestAt, held, lastHeld);
	}

	/// <summary>How many land provinces a country held at an hour, the hour's own changes made.</summary>
	public int At(string tag, long hour)
	{
		if (!_held.TryGetValue(tag, out var counts) || counts[0].Hour > hour)
		{
			return Start.GetValueOrDefault(tag);
		}
		// The last change by the hour.
		int low = 0, high = counts.Count - 1;
		while (low < high)
		{
			int mid = (low + high + 1) / 2;
			if (counts[mid].Hour <= hour)
			{
				low = mid;
			}
			else
			{
				high = mid - 1;
			}
		}
		return counts[low].Held;
	}
}
