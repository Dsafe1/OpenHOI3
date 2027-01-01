using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// The way of a convoy whose owner has marked seas, and the home harbour such a country's automatic convoys run from. Ours.
/// See <c>docs/mechanics/ownconvoys.md</c>, section 3:
///
///     with no mark, the original's way and the original's harbour and nothing else;
///     with marks, the original's search with every marked sea closed;
///     where that finds none, an exact search with <c>never</c> alone closed: the way with the fewest avoided provinces,
///     and of those the cheapest;
///     the home harbour stays the original's while a way clear of every marked sea leads from it, and otherwise is the one
///     such an exact way leads to, looked for outward from the far harbour.
/// </summary>
public static class CConvoyWays
{
	/// <summary>
	/// What an avoided province weighs beside the cost of a way, as a shift: more than any way through a whole map costs, so
	/// that one avoided province less is always the better way. It leaves room for 131,071 of them.
	/// </summary>
	private const int AvoidedShift = 46;

	/// <summary>The provinces of the way, the start first and the end last, or null where there is none.</summary>
	public static List<int>? Find(CGameState state, int from, int to, CCountryTag owner)
	{
		return Find(state, from, to, owner, CSeaMarks.Of(state, owner));
	}

	/// <summary>The same by marks the owner has not made, or not yet: what its way would be.</summary>
	public static List<int>? Find(CGameState state, int from, int to, CCountryTag owner, SortedDictionary<int, ESeaMark>? marks)
	{
		if (marks is null || marks.Count == 0)
		{
			return CConvoyRoute.Find(state, from, to, owner);
		}
		if (CConvoyRoute.Find(state, from, to, owner, marks) is { } clear)
		{
			return clear;
		}
		// With nothing but never there is no second look to take: the first was all there is.
		return marks.ContainsValue(ESeaMark.Avoid) ? FindExact(state, from, to, owner, marks) : null;
	}

	/// <summary>
	/// The way with the fewest provinces its owner avoids, and of those with as few the cheapest, by the costs of the
	/// original's search - or null where every way is shut. Unlike that search it takes a province as settled only as it
	/// comes off the heap, so what it gives is the cheapest indeed.
	/// </summary>
	public static List<int>? FindExact(CGameState state, int from, int to, CCountryTag owner)
	{
		return FindExact(state, from, to, owner, CSeaMarks.Of(state, owner));
	}

	private static List<int>? FindExact(CGameState state, int from, int to, CCountryTag owner, SortedDictionary<int, ESeaMark>? marks)
	{
		int count = state.Provinces.Count;
		if (from <= 0 || to <= 0 || from >= count || to >= count
			|| CSeaMarks.ClosesHarbour(state, marks, from) || CSeaMarks.ClosesHarbour(state, marks, to))
		{
			return null;
		}
		CRouteScratch scratch = CRouteScratch.Take(state, count);
		try
		{
			// Whose straits are shut is asked of whoever holds the harbour it sails from, as the original's search does.
			CCountry? sailing = state.Country(state.Province(from).Controller);
			if (Walk(state, scratch, new[] { from }, new[] { to }, owner, marks, sailing, againstTheWay: false) == 0)
			{
				return null;
			}
			var path = new List<int>();
			for (int at = to; at != -1; at = scratch.CameFrom[at])
			{
				path.Add(at);
			}
			path.Reverse();
			return path;
		}
		finally
		{
			scratch.Release();
		}
	}

	/// <summary>
	/// The harbour of a country's home block its convoy to or from a far harbour runs from or to, or 0. With no mark of the
	/// country's it is the original's, the nearest by a straight line (<see cref="CConvoyRules.NearestPort"/>), and with
	/// marks too while a way clear of all of them leads from there - a mark turns a convoy's way before it moves its
	/// harbour. Otherwise it is the one the way with the fewest avoided provinces and then the cheapest leads to, and of two alike the first of the
	/// block's, which is the larger.
	/// </summary>
	/// <param name="homeward">It sails from the far harbour home, as a convoy for resources does, and not out to it.</param>
	public static int HomePort(CGameState state, CCountry country, CSupplyArea? home, int far, bool homeward)
	{
		return HomePort(state, country, home, far, homeward, CSeaMarks.Of(state, country.Tag));
	}

	/// <summary>The same by marks the country has not made, or not yet.</summary>
	public static int HomePort(CGameState state, CCountry country, CSupplyArea? home, int far, bool homeward,
		SortedDictionary<int, ESeaMark>? marks)
	{
		int nearest = CConvoyRules.NearestPort(state, country, home, far);
		if (marks is null || marks.Count == 0)
		{
			return nearest;
		}
		if (home is null || far <= 0 || far >= state.Provinces.Count)
		{
			return 0;
		}
		if (nearest != 0 && CConvoyRules.IsHarbour(state, state.Province(nearest))
			&& CConvoyRoute.Find(state, homeward ? far : nearest, homeward ? nearest : far, country.Tag, marks) is not null)
		{
			return nearest;
		}
		return CheapestPort(state, country, home.Ports, far, homeward, marks);
	}

	/// <summary>
	/// The one of some harbours of a country's that the way with the fewest avoided provinces and then the cheapest leads to,
	/// or 0; of two alike the first.
	/// </summary>
	public static int CheapestPort(CGameState state, CCountry country, IReadOnlyList<int> ports, int far, bool homeward,
		SortedDictionary<int, ESeaMark>? marks)
	{
		if (CSeaMarks.ClosesHarbour(state, marks, far))
		{
			return 0;
		}
		// A harbour the original's rule could not take is none here either: its convoy's way would be broken from the start.
		// Asked of a harbour only as the search comes to it, the asking being dearer than the search.
		bool MayTake(int port)
		{
			return CConvoyRules.IsHarbour(state, state.Province(port)) && !CSeaMarks.ClosesHarbour(state, marks, port)
				&& CMovementRules.SeaConnected(state, country, state.Province(port), state.Province(far));
		}
		CRouteScratch scratch = CRouteScratch.Take(state, state.Provinces.Count);
		try
		{
			CCountry? sailing = state.Country(homeward ? state.Province(far).Controller : country.Tag);
			return Walk(state, scratch, new[] { far }, ports, country.Tag, marks, sailing, againstTheWay: !homeward, MayTake);
		}
		finally
		{
			scratch.Release();
		}
	}

	/// <summary>
	/// Of some harbours of a country's and some at the other end, the two the way with the fewest avoided provinces and then
	/// the cheapest joins, or null where none does. For a convoy that runs by an agreement with a partner.
	/// </summary>
	/// <param name="homeward">It sails from the far harbour home.</param>
	public static (int Ours, int Far)? CheapestPair(CGameState state, CCountry country, CCountry partner, IReadOnlyList<int> ours,
		IReadOnlyList<int> far, bool homeward, SortedDictionary<int, ESeaMark>? marks)
	{
		var begins = new List<int>();
		foreach (int port in far)
		{
			if (CConvoyRules.IsHarbour(state, state.Province(port)) && !CSeaMarks.ClosesHarbour(state, marks, port))
			{
				begins.Add(port);
			}
		}
		if (begins.Count == 0 || ours.Count == 0)
		{
			return null;
		}
		CRouteScratch scratch = CRouteScratch.Take(state, state.Provinces.Count);
		int Root(int at)
		{
			while (scratch.CameFrom[at] != -1)
			{
				at = scratch.CameFrom[at];
			}
			return at;
		}
		// The straits are open to the owner, whose way it is, and on the way home to the partner too, whose harbour it leaves.
		bool MayTake(int port)
		{
			Provinces.CProvince here = state.Province(port), there = state.Province(Root(port));
			return CConvoyRules.IsHarbour(state, here) && !CSeaMarks.ClosesHarbour(state, marks, port)
				&& CMovementRules.SeaConnected(state, country, here, there)
				&& (!homeward || CMovementRules.SeaConnected(state, partner, here, there));
		}
		try
		{
			CCountry sailing = homeward ? partner : country;
			int port = Walk(state, scratch, begins, ours, country.Tag, marks, sailing, againstTheWay: !homeward, MayTake);
			return port == 0 ? null : (port, Root(port));
		}
		finally
		{
			scratch.Release();
		}
	}

	/// <summary>
	/// Goes outward from some harbours, the least first, until it comes to one of the goals, and gives that goal - the first in
	/// the goals' order of any it comes to at the same cost - or 0. The scratch's <c>CameFrom</c> then leads back from it.
	/// </summary>
	/// <param name="againstTheWay">
	/// The harbours begun at are where the convoy ends, so each step is taken backwards and costs what it does the way the
	/// convoy sails: the edge from the far province to the near one, and what makes leaving the far one dearer.
	/// </param>
	/// <param name="mayTake">Whether a goal come to will do; every one where it is null.</param>
	private static int Walk(CGameState state, CRouteScratch scratch, IReadOnlyList<int> begins, IReadOnlyList<int> goals, CCountryTag owner,
		SortedDictionary<int, ESeaMark>? marks, CCountry? sailing, bool againstTheWay, System.Predicate<int>? mayTake = null)
	{
		int stamp = scratch.Stamp;
		// Estimate holds what leaving a province is multiplied by, worked out once; Next whether it is done with - its cost
		// final, or shut to the convoy.
		int[] reached = scratch.Settled;
		long[] cost = scratch.Cost;
		long[] dearer = scratch.Estimate;
		int[] final = scratch.Next;
		int[] cameFrom = scratch.CameFrom;
		var heap = new CPathHeap();
		foreach (int begin in begins)
		{
			reached[begin] = stamp;
			cost[begin] = 0;
			dearer[begin] = CConvoyRoute.TimesDearer(state, state.Province(begin), owner);
			final[begin] = 0;
			cameFrom[begin] = -1;
			heap.Push(0, begin);
		}

		int found = -1;
		while (heap.Count > 0)
		{
			int current = heap.Pop();
			if (final[current] != 0)
			{
				continue;
			}
			if (found >= 0 && cost[current] > cost[goals[found]])
			{
				break;
			}
			final[current] = 1;
			CProvince here = state.Province(current);
			if (!here.IsSea && cameFrom[current] != -1)
			{
				if (mayTake is null || mayTake(current))
				{
					int goal = IndexOf(goals, current);
					found = found < 0 ? goal : System.Math.Min(found, goal);
				}
				continue;
			}
			foreach (CProvinceEdge edge in here.Edges)
			{
				if (edge.To <= 0 || edge.To >= state.Provinces.Count)
				{
					continue;
				}
				bool first = reached[edge.To] != stamp;
				if (!first && final[edge.To] != 0)
				{
					continue;
				}
				CProvince there = state.Province(edge.To);
				bool avoided = false;
				if (marks is not null && marks.TryGetValue(there.Id, out ESeaMark mark))
				{
					avoided = mark == ESeaMark.Avoid;
					if (mark == ESeaMark.Never)
					{
						continue;
					}
				}
				if (first)
				{
					// What is no water and no goal, or shut to whoever sails, is done with at once.
					bool shut = (!CSeaMarks.CanMark(there) && IndexOf(goals, there.Id) < 0)
						|| (sailing is not null && CMovementRules.IsClosedWater(state, sailing, there));
					reached[there.Id] = stamp;
					final[there.Id] = shut ? 1 : 0;
					cost[there.Id] = long.MaxValue;
					if (shut)
					{
						continue;
					}
					dearer[there.Id] = CConvoyRoute.TimesDearer(state, there, owner);
				}
				long distance = againstTheWay ? Distance(there, current) : edge.Kind == EProvinceEdgeKind.Impassable ? -1 : edge.Distance.Raw;
				if (distance < 0)
				{
					continue;
				}
				long step = dearer[againstTheWay ? there.Id : current] * distance / CFixedPoint.Scale;
				long total = cost[current] + step + (avoided ? 1L << AvoidedShift : 0);
				if (total >= cost[there.Id])
				{
					continue;
				}
				cost[there.Id] = total;
				cameFrom[there.Id] = current;
				heap.Push(total, there.Id);
			}
		}
		return found < 0 ? 0 : goals[found];
	}

	/// <summary>How far it is from a province to a neighbour by the edge that leads there, or -1 where none may be taken.</summary>
	private static long Distance(CProvince from, int to)
	{
		foreach (CProvinceEdge edge in from.Edges)
		{
			if (edge.To == to && edge.Kind != EProvinceEdgeKind.Impassable)
			{
				return edge.Distance.Raw;
			}
		}
		return -1;
	}

	private static int IndexOf(IReadOnlyList<int> goals, int province)
	{
		for (int at = 0; at < goals.Count; at++)
		{
			if (goals[at] == province)
			{
				return at;
			}
		}
		return -1;
	}
}
