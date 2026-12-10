using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// What <see cref="CWikiReturnPattern"/> keeps of a sifting for a record read later (<see cref="CWikiStoryGrowth"/>): each
/// division's returns - the battle lost, the hour its place was lost and to whom, the hour it came back, from whom and to
/// whom, and the days between - and the rows of <c>unit_created</c> and <c>unit_removed</c> read.
/// </summary>
internal sealed class CWikiReturnKept
{
	public Dictionary<int, List<(int Battle, long LostAt, string LostTo, long BackAt, string BackFrom, string Owner, long Days)>> Found { get; } = new();

	public int Created, Removed;
}
