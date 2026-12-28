using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The places of one block of land in the order one comes past them along the front: a way through the line's positions from
/// one end to the other, as short as exchanges make it, and the garrison posts let into it where they lengthen it least. No
/// round trip, whose way back picks up places the way out left aside, so that two next to each other on the ground are far
/// apart in it. A stretch of that order holds together on the map, whatever way the front bends. Ours; see
/// <c>docs/mechanics/sectors.md</c>, section 3.2. Whole numbers only, and the same whatever order it is handed things in.
/// </summary>
public static class CSectorOrder
{
	/// <summary>How many places one after another are tried elsewhere together.</summary>
	private const int LongestRun = 3;

	/// <summary>How often the way is gone over for a shorter one; it is short after a few.</summary>
	private const int Rounds = 30;

	/// <param name="line">Whether a province is one of the line's positions, and no garrison post alone.</param>
	public static List<CSectorPlace> Along(IReadOnlyList<CSectorPlace> places, Predicate<int> line, int mapWidth)
	{
		var sorted = new List<CSectorPlace>(places);
		sorted.Sort((a, b) => a.Province.CompareTo(b.Province));
		if (sorted.Count < 3)
		{
			return sorted;
		}
		int count = sorted.Count;
		// The last row is nowhere, no way from anywhere: where the trip passes it is where the way begins and ends.
		var apart = new long[count + 1, count + 1];
		for (int a = 0; a < count; a++)
		{
			for (int b = a + 1; b < count; b++)
			{
				apart[a, b] = apart[b, a] = Between(sorted[a].X, sorted[a].Y, sorted[b].X, sorted[b].Y, mapWidth);
			}
		}
		var front = new List<int>();
		var behind = new List<int>();
		for (int index = 0; index < count; index++)
		{
			(line(sorted[index].Province) ? front : behind).Add(index);
		}
		if (front.Count == 0)
		{
			(front, behind) = (behind, front);
		}
		List<int> trip = Around(front, apart);
		trip.Insert(Cheapest(trip, count, apart, out _), count);
		Shorten(trip, apart);
		LetIn(trip, behind, apart);
		int start = trip.IndexOf(count) + 1;
		var along = new List<CSectorPlace>(count);
		for (int step = 0; step < count; step++)
		{
			along.Add(sorted[trip[(start + step) % trip.Count]]);
		}
		// Whichever way it was made, the end with the lower number comes first.
		if (along[0].Province > along[^1].Province)
		{
			along.Reverse();
		}
		return along;
	}

	/// <summary>The place in the order nearest to a point, the first of equals.</summary>
	public static int Nearest(IReadOnlyList<CSectorPlace> along, long x, long y, int mapWidth)
	{
		int best = 0;
		long least = long.MaxValue;
		for (int index = 0; index < along.Count; index++)
		{
			long distance = Between(x, y, along[index].X, along[index].Y, mapWidth);
			if (distance < least)
			{
				least = distance;
				best = index;
			}
		}
		return best;
	}

	/// <summary>In the game's kilometres, the short way round the map.</summary>
	internal static long Between(long x, long y, long toX, long toY, int mapWidth)
	{
		long across = Math.Abs(x - toX);
		if (mapWidth > 0 && across > mapWidth / 2)
		{
			across = mapWidth - across;
		}
		return CMapDistance.WholeRoot((across * across + (y - toY) * (y - toY)) * 16);
	}

	/// <summary>A round trip of the points: each time the one furthest from it let in where it costs least, then made shorter.</summary>
	private static List<int> Around(List<int> points, long[,] apart)
	{
		var trip = new List<int> { points[0] };
		var left = new List<int>(points.GetRange(1, points.Count - 1));
		var away = new Dictionary<int, long>();
		foreach (int point in left)
		{
			away[point] = apart[point, points[0]];
		}
		while (left.Count > 0)
		{
			int next = 0;
			for (int index = 1; index < left.Count; index++)
			{
				next = away[left[index]] > away[left[next]] ? index : next;
			}
			int point = left[next];
			left.RemoveAt(next);
			trip.Insert(Cheapest(trip, point, apart, out _), point);
			foreach (int other in left)
			{
				away[other] = Math.Min(away[other], apart[other, point]);
			}
		}
		Shorten(trip, apart);
		return trip;
	}

	private static void Shorten(List<int> trip, long[,] apart)
	{
		bool shorter = trip.Count > 3;
		for (int round = 0; shorter && round < Rounds; round++)
		{
			shorter = TurnRound(trip, apart) | MoveOne(trip, trip, apart) | MoveRun(trip, apart);
		}
	}

	/// <summary>Stretches turned round where that shortens the trip, which leaves no two of its links crossing.</summary>
	private static bool TurnRound(List<int> trip, long[,] apart)
	{
		bool any = false;
		for (int from = 0; from < trip.Count - 1; from++)
		{
			for (int to = from + 2; to < trip.Count; to++)
			{
				int after = (to + 1) % trip.Count;
				if (after != from && apart[trip[from], trip[to]] + apart[trip[from + 1], trip[after]]
					< apart[trip[from], trip[from + 1]] + apart[trip[to], trip[after]])
				{
					trip.Reverse(from + 1, to - from);
					any = true;
				}
			}
		}
		return any;
	}

	/// <summary>Points taken out and let in elsewhere where that shortens the trip.</summary>
	private static bool MoveOne(List<int> trip, List<int> points, long[,] apart)
	{
		bool any = false;
		foreach (int point in points.ToArray())
		{
			int at = trip.IndexOf(point);
			int before = trip[(at + trip.Count - 1) % trip.Count], after = trip[(at + 1) % trip.Count];
			long saved = apart[before, point] + apart[point, after] - apart[before, after];
			trip.RemoveAt(at);
			int to = Cheapest(trip, point, apart, out long cost);
			any |= cost < saved;
			trip.Insert(cost < saved ? to : at, point);
		}
		return any;
	}

	/// <summary>Two or three points one after another taken out and let in elsewhere, either way round, where that shortens the trip.</summary>
	private static bool MoveRun(List<int> trip, long[,] apart)
	{
		bool any = false;
		for (int length = 2; length <= LongestRun && trip.Count > length + 2; length++)
		{
			for (int from = 0; from + length <= trip.Count; from++)
			{
				int first = trip[from], last = trip[from + length - 1];
				int before = trip[(from + trip.Count - 1) % trip.Count], after = trip[(from + length) % trip.Count];
				long most = apart[before, first] + apart[last, after] - apart[before, after];
				int to = -1;
				bool turned = false;
				for (int index = 0; index < trip.Count; index++)
				{
					int next = (index + 1) % trip.Count;
					if ((index >= from && index < from + length) || (next >= from && next < from + length))
					{
						continue;
					}
					int here = trip[index], there = trip[next];
					long along = apart[here, first] + apart[last, there] - apart[here, there];
					long back = apart[here, last] + apart[first, there] - apart[here, there];
					if (Math.Min(along, back) < most)
					{
						most = Math.Min(along, back);
						to = index;
						turned = back < along;
					}
				}
				if (to < 0)
				{
					continue;
				}
				List<int> run = trip.GetRange(from, length);
				if (turned)
				{
					run.Reverse();
				}
				trip.RemoveRange(from, length);
				trip.InsertRange(to < from ? to + 1 : to + 1 - length, run);
				any = true;
			}
		}
		return any;
	}

	/// <summary>The garrison posts let into the trip, the nearest to it first, the line's own order left as it is.</summary>
	private static void LetIn(List<int> trip, List<int> posts, long[,] apart)
	{
		var left = new List<int>(posts);
		while (left.Count > 0)
		{
			int next = 0, to = 0;
			long least = long.MaxValue;
			for (int index = 0; index < left.Count; index++)
			{
				int at = Cheapest(trip, left[index], apart, out long cost);
				if (cost < least)
				{
					least = cost;
					next = index;
					to = at;
				}
			}
			trip.Insert(to, left[next]);
			left.RemoveAt(next);
		}
		for (int round = 0; round < Rounds && posts.Count > 0 && MoveOne(trip, posts, apart); round++)
		{
		}
	}

	/// <summary>Where in the trip a point lengthens it least, and by how much; the first of equals.</summary>
	private static int Cheapest(List<int> trip, int point, long[,] apart, out long cost)
	{
		int best = trip.Count;
		cost = long.MaxValue;
		for (int index = 0; index < trip.Count; index++)
		{
			int here = trip[index], after = trip[(index + 1) % trip.Count];
			long mine = apart[here, point] + apart[point, after] - apart[here, after];
			if (mine < cost)
			{
				cost = mine;
				best = index + 1;
			}
		}
		return best;
	}

}
