using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// What <see cref="CWikiSweepPattern"/> keeps of a sifting for a record read later (<see cref="CWikiStoryGrowth"/>): the
/// record book it sifted (<see cref="CWikiRecordBook.Token"/>), and each commander's opponents he beat every time, by his
/// id in order, each with how often they met.
/// </summary>
internal sealed class CWikiSweepKept
{
	public object? Book { get; init; }

	public SortedDictionary<int, List<(string Loser, int Met)>> Found { get; } = new();
}
