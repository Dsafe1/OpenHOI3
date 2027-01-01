using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Which convoys a point of the map is on: by the disc at a convoy's far harbour, and by the line of its way. A way over
/// the map's east and west edge lies partly beyond it, so a point is tried a map's width to either side too. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed class CConvoyPicker
{
	private readonly List<(int Convoy, Vector2 Disc, IReadOnlyList<Vector2> Line, Vector2 Least, Vector2 Most)> _convoys = new();

	public void Clear() => _convoys.Clear();

	public void Add(int convoy, Vector2 disc, IReadOnlyList<Vector2> line)
	{
		Vector2 least = disc;
		Vector2 most = disc;
		foreach (Vector2 point in line)
		{
			least = Vector2.Min(least, point);
			most = Vector2.Max(most, point);
		}
		_convoys.Add((convoy, disc, line, least, most));
	}

	/// <summary>The convoys at a point, those whose disc it is on first, then the nearest first.</summary>
	public List<int> At(Vector2 point, float discReach, float lineReach, float mapWidth)
	{
		var found = new List<(int Convoy, bool Disc, float Far)>();
		float reach = Math.Max(discReach, lineReach);
		foreach ((int convoy, Vector2 disc, IReadOnlyList<Vector2> line, Vector2 least, Vector2 most) in _convoys)
		{
			float toDisc = float.MaxValue;
			float toLine = float.MaxValue;
			for (int copy = -1; copy <= 1; copy++)
			{
				Vector2 at = point + new Vector2(copy * mapWidth, 0f);
				if (at.X < least.X - reach || at.X > most.X + reach || at.Y < least.Y - reach || at.Y > most.Y + reach)
				{
					continue;
				}
				toDisc = Math.Min(toDisc, Vector2.Distance(at, disc));
				for (int i = 1; i < line.Count; i++)
				{
					toLine = Math.Min(toLine, Distance(at, line[i - 1], line[i]));
				}
			}
			if (toDisc <= discReach)
			{
				found.Add((convoy, true, toDisc));
			}
			else if (toLine <= lineReach)
			{
				found.Add((convoy, false, toLine));
			}
		}
		return found.OrderBy(one => one.Disc ? 0 : 1).ThenBy(one => one.Far).Select(one => one.Convoy).ToList();
	}

	private static float Distance(Vector2 point, Vector2 from, Vector2 to)
	{
		Vector2 along = to - from;
		float length = along.LengthSquared();
		float part = length <= 0f ? 0f : Math.Clamp(Vector2.Dot(point - from, along) / length, 0f, 1f);
		return Vector2.Distance(point, from + along * part);
	}
}
