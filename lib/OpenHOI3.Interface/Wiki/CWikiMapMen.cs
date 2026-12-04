using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki;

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

	/// <summary>Each holder the scene's borders name, its colour as the game's political map colours its land (<see cref="CWikiMapScene.Countries"/>).</summary>
	public static void AddCountries(CWikiRecord r, CWikiMapScene scene)
	{
		foreach (CWikiMapBorders borders in scene.Layers.Concat(scene.Moments.SelectMany(m => m.Layers)).OfType<CWikiMapBorders>())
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
}
