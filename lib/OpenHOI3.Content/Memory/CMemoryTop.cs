using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Memory;

/// <summary>
/// Ours: the head of what the program holds (<c>docs/mechanics/logs.md</c>, section 7) - the classes of object there
/// are most of, and the single objects that hold the most - asked for: "naming the 10 most numerous/largest objects".
/// The first shows what is being made and not let go of; the second what one thing takes.
/// </summary>
/// <param name="Numerous">The classes with the most objects, the commonest first, equal counts by name.</param>
/// <param name="Largest">The objects that hold the most, the largest first, equal sizes by name.</param>
public sealed record CMemoryTop(IReadOnlyList<(string Name, int Count)> Numerous, IReadOnlyList<CMemoryObject> Largest)
{
	/// <summary>How many of each are named.</summary>
	public const int Named = 10;

	/// <summary>The head of the objects given by their classes' names, and of those among them whose size is told.</summary>
	public static CMemoryTop Of(IEnumerable<string> classes, IEnumerable<CMemoryObject> sized, int named = Named)
	{
		return new CMemoryTop(
			classes.GroupBy(name => name, StringComparer.Ordinal).Select(group => (group.Key, group.Count()))
				.OrderByDescending(counted => counted.Item2).ThenBy(counted => counted.Item1, StringComparer.Ordinal).Take(named).ToList(),
			sized.OrderByDescending(one => one.Bytes).ThenBy(one => one.Name, StringComparer.Ordinal).Take(named).ToList());
	}

	/// <summary>The two lists for a report, written the same on every machine.</summary>
	public IReadOnlyList<string> Lines()
	{
		var lines = new List<string> { $"The {Numerous.Count} classes there are most objects of:" };
		foreach ((string name, int count) in Numerous)
		{
			lines.Add(FormattableString.Invariant($"  {count,9:#,0}  {name}"));
		}
		lines.Add("");
		lines.Add($"The {Largest.Count} largest objects whose size can be told - \"about\" where it is worked out from a size and a format:");
		foreach (CMemoryObject one in Largest)
		{
			lines.Add(FormattableString.Invariant($"  {(one.About ? "about" : ""),5} {one.Bytes / (1024.0 * 1024),9:#,0.0} MB  {one.Name}"));
		}
		return lines;
	}
}
