using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The counters of a video of the war at its scale (<c>docs/mechanics/video.md</c>, section 4, <i>The choices</i>): how high
/// one is drawn, and which of a side's stacks are drawn as one counter where theirs would cover each other - the largest
/// first, each joining the nearest counter of its side it would cover, else standing as one of its own. So no two counters
/// of a side ever overlap, and stacks merged at a continent's scale stand apart again where the view gives them room.
/// </summary>
public static class CWikiVideoCounters
{
	/// <summary>A counter's height in pixels of a picture 1080 high: <see cref="Tallest"/> in a campaign's view, down to <see cref="Shortest"/> over a wide one.</summary>
	public const float Tallest = 26f, Shortest = 20f;

	/// <summary>The view's rows at which a counter is <see cref="Tallest"/> and less, and those at which it is <see cref="Shortest"/> and more.</summary>
	public const int CloseRows = 700, WideRows = 1400;

	/// <summary>A counter's height in pixels of a picture 1080 high, for a view so many map rows high: between the two straight.</summary>
	public static float Height(int viewRows)
	{
		double share = Math.Clamp((viewRows - CloseRows) / (double)(WideRows - CloseRows), 0, 1);
		return (float)(Tallest + (Shortest - Tallest) * share);
	}

	/// <summary>
	/// A side's stacks grouped into the counters drawn: given each stack's place in map pixels, its side and its divisions,
	/// and a counter's width and height in map pixels, each group the stacks' indices, its first the largest, whose place it
	/// is drawn at. The largest first - the earlier given where as large - each joins the group of its side whose place it
	/// would cover, the nearest where several, and else begins one: two groups of a side are never closer than a counter's
	/// width across and its height up and down.
	/// </summary>
	public static List<List<int>> Merge(IReadOnlyList<(double X, double Y, int Side, int Divisions)> stacks, double width, double height)
	{
		var order = new List<int>(stacks.Count);
		for (int i = 0; i < stacks.Count; i++)
		{
			order.Add(i);
		}
		order.Sort((a, b) => stacks[b].Divisions != stacks[a].Divisions ? stacks[b].Divisions.CompareTo(stacks[a].Divisions) : a.CompareTo(b));
		var groups = new List<List<int>>();
		foreach (int i in order)
		{
			(double x, double y, int side, _) = stacks[i];
			List<int>? nearest = null;
			double best = double.MaxValue;
			foreach (List<int> group in groups)
			{
				(double gx, double gy, int gside, _) = stacks[group[0]];
				double dx = Math.Abs(gx - x), dy = Math.Abs(gy - y);
				if (gside != side || dx >= width || dy >= height)
				{
					continue;
				}
				double distance = dx / width * (dx / width) + dy / height * (dy / height);
				if (distance < best)
				{
					best = distance;
					nearest = group;
				}
			}
			if (nearest is null)
			{
				groups.Add(new List<int> { i });
			}
			else
			{
				nearest.Add(i);
			}
		}
		return groups;
	}
}
