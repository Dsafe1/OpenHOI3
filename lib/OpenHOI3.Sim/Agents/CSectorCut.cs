using System;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// A sector shared among the commands of it, by halving: the positions in their order along the front, the commands in the
/// order they stand in along it, each half of the commands given its share of what the positions want. Ours;
/// see <c>docs/mechanics/sectors.md</c>, section 3. Whole numbers only, and the same whatever order it is handed things in.
/// </summary>
public static class CSectorCut
{
	/// <summary>How far apart the two sides of a cut have to lie for it to be moved there, in kilometres.</summary>
	private const long WideGap = 200;

	/// <summary>The share of the wants a cut may be moved by for the sake of such a gap: one part in this many.</summary>
	private const long GapShare = 5;

	/// <summary>
	/// One block's positions, in their order along the front (<see cref="CSectorOrder"/>), shared among commands: each its
	/// stretch, by its number and in the same order. Positions are shared only where there are fewer than commands, and then
	/// everybody has one.
	/// </summary>
	public static Dictionary<int, List<int>> Cut(IReadOnlyList<CSectorPlace> along, IReadOnlyList<CSectorPart> parts, int mapWidth)
	{
		var result = new Dictionary<int, List<int>>();
		var ordered = new List<CSectorPart>(parts);
		ordered.Sort((a, b) => a.At != b.At ? a.At.CompareTo(b.At) : a.Id.CompareTo(b.Id));
		foreach (CSectorPart part in ordered)
		{
			result[part.Id] = new List<int>();
		}
		if (along.Count > 0 && ordered.Count > 0)
		{
			Halve(new List<CSectorPlace>(along), ordered, mapWidth, result);
		}
		return result;
	}

	/// <summary>
	/// Each block of land with the commands it is cut among: a command to the block most of its divisions are on, and those on
	/// a block with no position, the strongest first, to the one wanting the most. A block nobody was given goes with the
	/// command nearest to it.
	/// </summary>
	public static List<(List<CSectorPlace>, List<CSectorPart>)> ShareLands(List<CSectorPlace> places, List<CSectorPart> parts, int mapWidth)
	{
		places = new List<CSectorPlace>(places);
		places.Sort((a, b) => a.Province.CompareTo(b.Province));
		parts = new List<CSectorPart>(parts);
		parts.Sort((a, b) => a.Id.CompareTo(b.Id));
		var lands = new List<int>();
		var byLand = new Dictionary<int, List<CSectorPlace>>();
		foreach (CSectorPlace place in places)
		{
			if (!byLand.TryGetValue(place.Land, out List<CSectorPlace>? list))
			{
				byLand[place.Land] = list = new List<CSectorPlace>();
				lands.Add(place.Land);
			}
			list.Add(place);
		}
		var given = new Dictionary<int, List<CSectorPart>>();
		foreach (int land in lands)
		{
			given[land] = new List<CSectorPart>();
		}
		if (lands.Count == 1)
		{
			given[lands[0]].AddRange(parts);
		}
		else
		{
			long strength = Strength(parts);
			long wants = Weight(places);
			// What each block has uncovered, times the whole strength, so that no share is rounded.
			var left = new Dictionary<int, long>();
			foreach (int land in lands)
			{
				left[land] = Weight(byLand[land]) * strength;
			}
			var strongest = new List<CSectorPart>(parts);
			strongest.Sort((a, b) => left.ContainsKey(a.Land) != left.ContainsKey(b.Land) ? (left.ContainsKey(a.Land) ? -1 : 1)
				: a.Strength != b.Strength ? b.Strength.CompareTo(a.Strength) : a.Id.CompareTo(b.Id));
			foreach (CSectorPart part in strongest)
			{
				long covers = part.Strength * wants;
				int best = lands[0];
				foreach (int land in lands)
				{
					if (left[land] > left[best])
					{
						best = land;
					}
				}
				if (left.ContainsKey(part.Land))
				{
					best = part.Land;
				}
				left[best] -= covers;
				given[best].Add(part);
			}
			foreach (int land in lands)
			{
				if (given[land].Count > 0)
				{
					continue;
				}
				CSectorPart nearest = parts[0];
				long least = long.MaxValue;
				foreach (CSectorPart part in parts)
				{
					foreach (CSectorPlace place in byLand[land])
					{
						long distance = CSectorOrder.Between(part.X, part.Y, place.X, place.Y, mapWidth);
						if (distance < least)
						{
							least = distance;
							nearest = part;
						}
					}
				}
				given[land].Add(nearest);
			}
		}
		var shared = new List<(List<CSectorPlace>, List<CSectorPart>)>();
		foreach (int land in lands)
		{
			shared.Add((byLand[land], given[land]));
		}
		return shared;
	}

	private static void Halve(List<CSectorPlace> places, List<CSectorPart> parts, int mapWidth, Dictionary<int, List<int>> result)
	{
		if (parts.Count == 1 || places.Count == 1)
		{
			foreach (CSectorPart part in parts)
			{
				foreach (CSectorPlace place in places)
				{
					result[part.Id].Add(place.Province);
				}
			}
			return;
		}
		long strength = Strength(parts);
		int cutParts = 1;
		long before = 0, ahead = 0, least = long.MaxValue;
		for (int index = 1; index < parts.Count; index++)
		{
			before += parts[index - 1].Strength;
			long apart = Math.Abs(2 * before - strength);
			if (apart < least)
			{
				least = apart;
				cutParts = index;
				ahead = before;
			}
		}
		// Positions that want nobody at all are shared evenly.
		long wants = Weight(places);
		bool even = Wants(places) == 0;
		// A place of its own for every command while there are as many, and else one place each, shared.
		int first = Holders(parts.GetRange(0, cutParts)), second = Holders(parts) - first;
		bool enough = places.Count >= first + second;
		int from = enough ? first : Math.Max(1, places.Count - second);
		int to = enough ? places.Count - second : Math.Min(places.Count - 1, first);
		int cutPlaces = from;
		before = 0;
		least = long.MaxValue;
		for (int index = 1; index <= to; index++)
		{
			before += even ? 1 : places[index - 1].Want;
			long apart = Math.Abs(before * strength - ahead * wants);
			if (index >= from && apart < least)
			{
				least = apart;
				cutPlaces = index;
			}
		}
		// Moved a little to where the two sides lie furthest apart, so that nobody gets the end of a far-off stretch with its own.
		long widest = Math.Max(Apart(cutPlaces), WideGap);
		before = 0;
		for (int index = 1; index <= to; index++)
		{
			before += even ? 1 : places[index - 1].Want;
			if (index >= from && Math.Abs(before * strength - ahead * wants) <= least + wants * strength / GapShare && Apart(index) is var gap && gap > widest)
			{
				widest = gap;
				cutPlaces = index;
			}
		}
		// The least way from a position before the cut to one after it.
		long Apart(int cut)
		{
			long nearest = long.MaxValue;
			for (int before = 0; before < cut; before++)
			{
				for (int after = cut; after < places.Count; after++)
				{
					CSectorPlace a = places[before], b = places[after];
					nearest = Math.Min(nearest, CSectorOrder.Between(a.X, a.Y, b.X, b.Y, mapWidth));
				}
			}
			return nearest;
		}
		Halve(places.GetRange(0, cutPlaces),
			parts.GetRange(0, cutParts), mapWidth, result);
		Halve(places.GetRange(cutPlaces, places.Count - cutPlaces),
			parts.GetRange(cutParts, parts.Count - cutParts), mapWidth, result);
	}

	private static int Holders(List<CSectorPart> parts)
	{
		int sum = 0;
		foreach (CSectorPart part in parts)
		{
			sum += part.Holders;
		}
		return sum;
	}

	private static long Strength(List<CSectorPart> parts)
	{
		long sum = 0;
		foreach (CSectorPart part in parts)
		{
			sum += part.Strength;
		}
		return sum;
	}

	private static long Wants(List<CSectorPlace> places)
	{
		long sum = 0;
		foreach (CSectorPlace place in places)
		{
			sum += place.Want;
		}
		return sum;
	}

	/// <summary>What the places want, or their number where they want nobody.</summary>
	private static long Weight(List<CSectorPlace> places)
	{
		long wants = Wants(places);
		return wants > 0 ? wants : places.Count;
	}
}
