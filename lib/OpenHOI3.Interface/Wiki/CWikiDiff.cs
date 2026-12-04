using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Two lists of lines set against each other as a revision's difference is (<c>docs/mechanics/wiki.md</c>, section 9):
/// the longest run of lines both hold in order kept, the rest removed from the first or added in the second. Lines alike
/// at both ends are matched first; the middle by the longest common subsequence, or, where it is too long to compare
/// line by line, wholly removed and added.
/// </summary>
public static class CWikiDiff
{
	/// <summary>Beyond this many lines a side in the middle, the middle is told as removed and added whole.</summary>
	public const int MostLines = 4000;

	/// <summary>Each line in order: 0 in both (its place in each), -1 only in the first, +1 only in the second (-1 for the side without it).</summary>
	public static List<(int Change, int A, int B)> Lines(IReadOnlyList<string> a, IReadOnlyList<string> b)
	{
		var ops = new List<(int, int, int)>();
		int start = 0;
		while (start < a.Count && start < b.Count && a[start] == b[start])
		{
			ops.Add((0, start, start));
			start++;
		}
		int endA = a.Count, endB = b.Count;
		var tail = new List<(int, int, int)>();
		while (endA > start && endB > start && a[endA - 1] == b[endB - 1])
		{
			endA--;
			endB--;
			tail.Add((0, endA, endB));
		}
		int n = endA - start, m = endB - start;
		if (n > MostLines || m > MostLines)
		{
			for (int i = start; i < endA; i++)
			{
				ops.Add((-1, i, -1));
			}
			for (int j = start; j < endB; j++)
			{
				ops.Add((1, -1, j));
			}
		}
		else
		{
			// The longest common subsequence's lengths from each place to the ends, then walked from the start.
			var lcs = new int[n + 1, m + 1];
			for (int i = n - 1; i >= 0; i--)
			{
				for (int j = m - 1; j >= 0; j--)
				{
					lcs[i, j] = a[start + i] == b[start + j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
				}
			}
			int x = 0, y = 0;
			while (x < n || y < m)
			{
				if (x < n && y < m && a[start + x] == b[start + y])
				{
					ops.Add((0, start + x, start + y));
					x++;
					y++;
				}
				else if (y < m && (x == n || lcs[x, y + 1] > lcs[x + 1, y]))
				{
					ops.Add((1, -1, start + y));
					y++;
				}
				else
				{
					ops.Add((-1, start + x, -1));
					x++;
				}
			}
		}
		tail.Reverse();
		ops.AddRange(tail);
		return ops;
	}
}
