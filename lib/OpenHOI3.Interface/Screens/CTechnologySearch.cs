using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Ours, for a mod that declares a search over the technologies (<c>docs/mechanics/technologyscreen.md</c>, section 8): which
/// names hold what is typed, every word of it somewhere in the name or its folder's, whatever the case - those that begin with
/// it first, then those with a word that does, then the rest, each in the order they were given.
/// </summary>
public static class CTechnologySearch
{
	/// <summary>The places in <paramref name="names"/> of what is found, the best first, <paramref name="most"/> of them at the most.</summary>
	public static List<int> Find(IReadOnlyList<(string Name, string Folder)> names, string typed, int most)
	{
		string wanted = typed.Trim();
		string[] words = wanted.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (words.Length == 0)
		{
			return new List<int>();
		}
		var found = new List<(int Rank, int Place)>();
		for (int place = 0; place < names.Count; place++)
		{
			(string name, string folder) = names[place];
			if (!words.All(word => Holds(name, word) || Holds(folder, word)))
			{
				continue;
			}
			found.Add((name.StartsWith(wanted, StringComparison.CurrentCultureIgnoreCase) ? 0
				: Holds(name, " " + words[0]) ? 1 : Holds(name, words[0]) ? 2 : 3, place));
		}
		return found.OrderBy(one => one.Rank).ThenBy(one => one.Place).Take(most).Select(one => one.Place).ToList();
	}

	private static bool Holds(string text, string part) => text.Contains(part, StringComparison.CurrentCultureIgnoreCase);
}
