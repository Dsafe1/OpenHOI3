using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// What <see cref="CWikiRebuiltPattern"/> keeps of a sifting for a record read later (<see cref="CWikiStoryGrowth"/>): the
/// divisions with months, in the order of their first, each found rebuilt with its high point, low and recovery among its
/// months; and the rows of <c>unit_month</c>, <c>brigade_moved</c> and <c>unit_created</c> read.
/// </summary>
internal sealed class CWikiRebuiltKept
{
	public List<int> Units { get; } = new();

	public HashSet<int> Known { get; } = new();

	public Dictionary<int, (int Peak, int Low, int Back)> Found { get; } = new();

	public int Months, Moved, Created;
}
