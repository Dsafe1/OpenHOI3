using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// What <see cref="CWikiUnusual"/> keeps of a sifting for a record read later: each battle over told with its facts, how
/// many battles hold each fact and each set of facts, the battles holding a set held by few, and the
/// grounds numbered as they were met.
/// </summary>
internal sealed class CWikiUnusualKept
{
	public Dictionary<int, List<CWikiUnusual.CFact>> Told { get; } = new();

	public Dictionary<CWikiUnusual.CFact, int> Single { get; } = new();

	public Dictionary<string, int> Sets { get; } = new();

	/// <summary>The battles holding each set held by <see cref="HoldersKept"/> or fewer, in the order they were counted.</summary>
	public Dictionary<string, List<int>> Holders { get; } = new();

	/// <summary>How many battles holding a set are kept: a set held by more is no rarity, and falls back to as many only rarely.</summary>
	public const int HoldersKept = 256;

	/// <summary>The hour the battles were told at: one settled by then holds its facts for good.</summary>
	public long Hour;

	public Dictionary<string, int> Terrains { get; } = new();
}
