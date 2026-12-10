using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// What <see cref="CWikiUnusual"/> keeps of a sifting for a record read later: each battle over told with its facts, how
/// many battles hold each fact and each set of facts, the one or two battles holding a set held by two or fewer, and the
/// grounds numbered as they were met.
/// </summary>
internal sealed class CWikiUnusualKept
{
	public Dictionary<int, List<CWikiUnusual.CFact>> Told { get; } = new();

	public Dictionary<CWikiUnusual.CFact, int> Single { get; } = new();

	public Dictionary<string, int> Sets { get; } = new();

	public Dictionary<string, (int A, int B)> Holders { get; } = new();

	public Dictionary<string, int> Terrains { get; } = new();
}
