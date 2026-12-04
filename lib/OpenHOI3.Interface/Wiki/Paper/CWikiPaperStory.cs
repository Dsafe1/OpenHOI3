using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Paper;

/// <summary>
/// A story of a week (<c>docs/mechanics/wiki.md</c>, section 4.2), as the record holds it and before any paper takes a side:
/// what it tells, when, its rank by kind and size, who won by it and who lost, and the rows it is told from. A paper's
/// writer words it (<see cref="CWikiPaperWriter"/>).
/// </summary>
public sealed class CWikiPaperStory
{
	public required EWikiPaperStory Kind { get; init; }

	/// <summary>The hour it happened, or was told: a pocket's after its first week, a battle's once it was over.</summary>
	public required long Hour { get; init; }

	/// <summary>Its rank by kind, 1 the greatest (<see cref="CWikiPaperDesk"/>).</summary>
	public required int Tier { get; init; }

	/// <summary>Its size within its rank: men lost or trapped, ships sunk, a country's industry.</summary>
	public long Size { get; init; }

	/// <summary>What it is of: a battle's or a war's number, a pocket's.</summary>
	public int Id { get; init; }

	/// <summary>The province it happened in, or 0.</summary>
	public int Province { get; init; }

	/// <summary>The war it belongs to, or 0.</summary>
	public int War { get; set; }

	/// <summary>Its row in the table it is told from, or -1.</summary>
	public int Row { get; init; } = -1;

	/// <summary>Its rows, where it is told from several: the ships sunk, the raids, the countries joining.</summary>
	public List<int> Rows { get; } = new();

	/// <summary>A second figure of its own: the camp that lost the ships sunk; a pocket's outcome.</summary>
	public int Detail { get; init; }

	public List<string> Winners { get; } = new();

	public List<string> Losers { get; } = new();

	/// <summary>Every other country it names.</summary>
	public List<string> Concerns { get; } = new();

	/// <summary>Whether it names a country at all, won, lost or concerned.</summary>
	public bool Names(string tag) => Winners.Contains(tag) || Losers.Contains(tag) || Concerns.Contains(tag);
}
