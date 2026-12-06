using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// What the pages' maps share (<c>docs/mechanics/wiki.md</c>, section 5a): the men the record counted in each unit at a
/// month's turn (<c>unit_month</c>, a strength point a hundred men), the provinces in a view, and each holder's colour.
/// </summary>
public static class CWikiMapMen
{
	/// <summary>
	/// The last month's turn at or before an hour and each unit's men then, as <c>unit_month</c> wrote them that day; the
	/// hour 0 and none where the record holds no month before it.
	/// </summary>
	public static (long Turn, Dictionary<int, long> Men) Month(CWikiRecord r, long hour)
	{
		var months = r.T("unit_month");
		int last = months.FirstAtOrAfter(hour + 1) - 1;
		var men = new Dictionary<int, long>();
		if (last < 0)
		{
			return (0, men);
		}
		// The turn's first row: its rows are written in one hour of its day.
		long day = months.Hours[last] - months.Hours[last] % Sim.CGameState.HoursPerDay;
		long turn = months.Hours[months.FirstAtOrAfter(day)];
		foreach ((int unit, _, _, long count) in At(r, turn))
		{
			men.TryAdd(unit, count);
		}
		return (turn, men);
	}

	/// <summary>The hours of the month's turns the record wrote <c>unit_month</c> at, from one hour to another (both kept), in order.</summary>
	public static List<long> Turns(CWikiRecord r, long from, long to)
	{
		var turns = new List<long>();
		var months = r.T("unit_month");
		for (int row = months.FirstAtOrAfter(from); row < months.Count && months.Hours[row] <= to; row++)
		{
			long hour = months.Hours[row];
			// A turn's rows are written in its one hour; a day apart is another turn.
			if (turns.Count == 0 || hour - turns[^1] >= Sim.CGameState.HoursPerDay)
			{
				turns.Add(hour);
			}
		}
		return turns;
	}

	/// <summary>The month's turn of a list nearest an hour, the earlier of two as near; null for none.</summary>
	public static long? Nearest(IReadOnlyList<long> turns, long hour) =>
		turns.Count == 0 ? null : turns.OrderBy(t => Math.Abs(t - hour)).ThenBy(t => t).First();

	/// <summary>
	/// The month's turn of a list (in order) whose men are a span's strength as it opened: the last at or before its
	/// opening, if no further before it than a reach; else the first after its opening, if not after its end - never a turn
	/// counted once it was over; null for none.
	/// </summary>
	public static long? Opening(IReadOnlyList<long> turns, long from, long to, long reach)
	{
		long? before = null, after = null;
		foreach (long turn in turns)
		{
			if (turn <= from)
			{
				before = turn;
			}
			else
			{
				after ??= turn;
			}
		}
		return before is long b && from - b <= reach ? b : after is long a && a <= to ? a : null;
	}

	/// <summary>Each unit's men at a month's turn, its owner and its province, as <c>unit_month</c> wrote them that day.</summary>
	public static List<(int Unit, string Owner, int Province, long Men)> At(CWikiRecord r, long turn)
	{
		var rows = new List<(int, string, int, long)>();
		var months = r.T("unit_month");
		int unit = CWikiRecord.C(months, "unit"), owner = CWikiRecord.C(months, "owner"), province = CWikiRecord.C(months, "province"),
			strength = CWikiRecord.C(months, "strength");
		for (int row = months.FirstAtOrAfter(turn); row < months.Count && months.Hours[row] < turn + Sim.CGameState.HoursPerDay; row++)
		{
			rows.Add((months[row, unit], r.Text(months[row, owner]), months[row, province], CWikiRecord.Men(months[row, strength])));
		}
		return rows;
	}

	/// <summary>Every province whose box overlaps a view, by id.</summary>
	public static List<int> InView(CMap map, CWikiMapView view)
	{
		var inView = new List<int>();
		for (int id = 1; id < map.Shapes.Count; id++)
		{
			CProvinceShape shape = map.Shapes[id];
			if (!shape.IsEmpty && view.Overlaps(shape.MinX, shape.MinY, shape.MaxX, shape.MaxY))
			{
				inView.Add(id);
			}
		}
		return inView;
	}

	/// <summary>
	/// Each holder the scene's borders name - and those of a moment drawn over its base outside its list, if given - its
	/// colour as the game's political map colours its land (<see cref="CWikiMapScene.Countries"/>).
	/// </summary>
	public static void AddCountries(CWikiRecord r, CWikiMapScene scene, CWikiMapMoment? also = null)
	{
		var moments = also is null ? scene.Moments : scene.Moments.Append(also);
		foreach (CWikiMapBorders borders in scene.Layers.Concat(moments.SelectMany(m => m.Layers)).OfType<CWikiMapBorders>())
		{
			foreach (string holder in borders.Holders.Values)
			{
				if (holder.Length > 0 && !scene.Countries.ContainsKey(holder) && CWikiPocketMap.CountryColour(r, holder) is { } colour)
				{
					scene.Countries[holder] = colour;
				}
			}
		}
	}

	/// <summary>
	/// Every unit standing in one of some provinces at an hour, with its owner then, in the order of its id: where its road
	/// (<c>unit_created</c>, <c>unit_moved</c>) last put it by that hour, raised by then and not yet removed
	/// (<c>unit_removed</c>), its owner the last it passed to by then (<c>unit_owner</c>), else the one it was made under.
	/// Exact, as a unit's province and owner at any hour are. Found from the units the last month's turn before the hour
	/// counted there and those made in or moved into them since, each read again along its road.
	/// </summary>
	public static List<(int Unit, string Owner, int Province)> StandingIn(CWikiRecord r, IReadOnlySet<int> provinces, long hour)
	{
		var candidates = new SortedSet<int>();
		CPlaythroughTable months = r.T("unit_month"), moved = r.T("unit_moved"), created = r.T("unit_created"), removed = r.T("unit_removed"),
			owners = r.T("unit_owner");
		(long turn, _) = Month(r, hour);
		// Moves from a day before the turn, so that one at the turn's own hour, read beside its month, is not missed.
		long since = turn > 0 ? Math.Max(0, turn - Sim.CGameState.HoursPerDay) : 0;
		if (turn > 0)
		{
			foreach ((int unit, _, int province, _) in At(r, turn))
			{
				if (provinces.Contains(province))
				{
					candidates.Add(unit);
				}
			}
		}
		int movedUnit = CWikiRecord.C(moved, "unit"), movedProvince = CWikiRecord.C(moved, "province");
		(int first, int end) = moved.Between(since, hour + 1);
		for (int row = first; row < end; row++)
		{
			if (provinces.Contains(moved[row, movedProvince]))
			{
				candidates.Add(moved[row, movedUnit]);
			}
		}
		int createdUnit = CWikiRecord.C(created, "unit"), createdProvince = CWikiRecord.C(created, "province");
		(first, end) = created.Between(since, hour + 1);
		for (int row = first; row < end; row++)
		{
			if (provinces.Contains(created[row, createdProvince]))
			{
				candidates.Add(created[row, createdUnit]);
			}
		}
		var standing = new List<(int, string, int)>();
		foreach (int unit in candidates)
		{
			int at = CWikiBattleMap.PlaceAt(r, unit, hour);
			if (!provinces.Contains(at) || removed.Where(CWikiRecord.C(removed, "unit"), unit, 0, hour + 1).Count > 0)
			{
				continue;
			}
			int handed = owners.Where(CWikiRecord.C(owners, "unit"), unit, 0, hour + 1).LastOrDefault(-1);
			int made = created.Where(createdUnit, unit).FirstOrDefault(-1);
			string owner = handed >= 0 ? r.Text(owners[handed, CWikiRecord.C(owners, "to")]) : made >= 0 ? r.Text(created[made, CWikiRecord.C(created, "owner")]) : "";
			standing.Add((unit, owner, at));
		}
		return standing;
	}
}
