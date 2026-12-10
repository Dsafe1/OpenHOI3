using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// What a pattern that finds its stories a division at a time keeps of a sifting for a record read later
/// (<see cref="CWikiStoryGrowth"/>, <see cref="CWikiStoryFacts.Again"/>): each division found, with what it was found to be,
/// and the rows of <c>unit_created</c> and <c>unit_removed</c> read.
/// </summary>
internal sealed class CWikiUnitsKept
{
	public Dictionary<int, byte> Found { get; } = new();

	public int Created, Removed;
}
