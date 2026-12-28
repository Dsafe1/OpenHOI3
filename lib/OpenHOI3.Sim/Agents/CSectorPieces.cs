using System;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// Which places of one block of land lie next to each other as one sees them on the map, and into how many pieces a command's
/// share of them falls: two are neighbours where no third lies within the circle drawn on the way between them. That joins the
/// whole block, whether its places are a line or spread over the land. Ours; see <c>docs/mechanics/sectors.md</c>, section 3.3.
/// Whole numbers only.
/// </summary>
public sealed class CSectorPieces
{
	private readonly Dictionary<int, List<int>> _beside = new();

	public CSectorPieces(IReadOnlyList<CSectorPlace> places, int mapWidth)
	{
		foreach (CSectorPlace place in places)
		{
			_beside[place.Province] = new List<int>();
		}
		for (int a = 0; a < places.Count; a++)
		{
			for (int b = a + 1; b < places.Count; b++)
			{
				long apart = Square(places[a], places[b], mapWidth);
				bool between = false;
				for (int c = 0; c < places.Count && !between; c++)
				{
					between = c != a && c != b && Square(places[a], places[c], mapWidth) + Square(places[c], places[b], mapWidth) < apart;
				}
				if (!between)
				{
					_beside[places[a].Province].Add(places[b].Province);
					_beside[places[b].Province].Add(places[a].Province);
				}
			}
		}
	}

	/// <summary>The places next to one of the block's.</summary>
	public List<int> Beside(int province) => _beside[province];

	/// <summary>How many pieces the places among these that are of the block lie in, how many they are, and how many the largest piece has.</summary>
	public (int Pieces, int All, int Largest) Of(IEnumerable<int> provinces)
	{
		var left = new HashSet<int>();
		foreach (int province in provinces)
		{
			if (_beside.ContainsKey(province))
			{
				left.Add(province);
			}
		}
		int pieces = 0, all = left.Count, largest = 0;
		var open = new Stack<int>();
		foreach (int start in new List<int>(left))
		{
			if (!left.Remove(start))
			{
				continue;
			}
			int size = 0;
			open.Push(start);
			while (open.Count > 0)
			{
				size++;
				foreach (int next in _beside[open.Pop()])
				{
					if (left.Remove(next))
					{
						open.Push(next);
					}
				}
			}
			pieces++;
			largest = Math.Max(largest, size);
		}
		return (pieces, all, largest);
	}

	private static long Square(CSectorPlace a, CSectorPlace b, int mapWidth)
	{
		long across = Math.Abs(a.X - b.X), down = a.Y - b.Y;
		if (mapWidth > 0 && across > mapWidth / 2)
		{
			across = mapWidth - across;
		}
		return across * across + down * down;
	}
}
