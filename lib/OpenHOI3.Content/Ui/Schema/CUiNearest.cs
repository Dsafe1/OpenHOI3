using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Ui.Schema;

/// <summary>
/// The names nearest a name that nothing registers, for a report's "did you mean" (<c>docs/mechanics/uilanguage.md</c>,
/// section 20.1): those within an edit or two of it, the nearest first, at most three.
/// </summary>
public static class CUiNearest
{
	/// <summary><c>; did you mean `gap`?</c>, or nothing where no name is near.</summary>
	public static string Suggest(string name, IEnumerable<string> names)
	{
		IReadOnlyList<string> near = Find(name, names);
		return near.Count == 0 ? "" : "; did you mean " + string.Join(" or ", near.Select(n => $"`{n}`")) + "?";
	}

	public static IReadOnlyList<string> Find(string name, IEnumerable<string> names)
	{
		string small = name.ToLowerInvariant();
		int most = Math.Max(1, Math.Min(2, small.Length / 3));
		return names
			.Distinct(StringComparer.OrdinalIgnoreCase)
			.Select(candidate => (candidate, distance: Distance(small, candidate.ToLowerInvariant())))
			.Where(pair => pair.distance <= most)
			.OrderBy(pair => pair.distance)
			.ThenBy(pair => pair.candidate, StringComparer.Ordinal)
			.Take(3)
			.Select(pair => pair.candidate)
			.ToList();
	}

	/// <summary>Levenshtein's: the fewest insertions, deletions and substitutions that make one the other.</summary>
	public static int Distance(string a, string b)
	{
		var previous = new int[b.Length + 1];
		var current = new int[b.Length + 1];
		for (int j = 0; j <= b.Length; j++)
		{
			previous[j] = j;
		}
		for (int i = 1; i <= a.Length; i++)
		{
			current[0] = i;
			for (int j = 1; j <= b.Length; j++)
			{
				int cost = a[i - 1] == b[j - 1] ? 0 : 1;
				current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
			}
			(previous, current) = (current, previous);
		}
		return previous[b.Length];
	}
}
