using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// What a pattern sifting a record read later is handed (<c>docs/mechanics/wiki.md</c>, section 5, <i>The indexes grown
/// with the record</i>): what it kept of its sifting of the record before, and what has changed since - the battles
/// touched, the units whose land battles were read again, the rows each table had. A pattern that keeps nothing sifts the
/// record whole; one that does finds again only the subjects the changes reach, and tells every story it finds again from
/// the record as it stands, so that a name in it is the name now.
/// </summary>
public sealed class CWikiStoryGrowth
{
	/// <summary>What the pattern kept of its sifting of the record before; null where there was none, or it cannot be grown from.</summary>
	public object? Was { get; init; }

	/// <summary>The battles whose engagements were placed again or begun since, or whose units' rows grew; null where unknown.</summary>
	public IReadOnlySet<int>? Touched { get; init; }

	/// <summary>The units whose land battles (<see cref="CWikiStoryFacts.LandBattles"/>) were read again; null for every unit.</summary>
	public IReadOnlySet<int>? Redone { get; init; }

	/// <summary>
	/// The battles the record book made again (<see cref="CWikiRecordBook.Again"/>): those touched, and those not settled -
	/// over, and two days past their end - as the sifting before was made, whose being over or victor may have changed since;
	/// null where it was not grown.
	/// </summary>
	public IReadOnlySet<int>? Again { get; init; }

	/// <summary>The units whose provinces taken (<see cref="CWikiRecord.ProvincesTaken"/>) may have changed; null for every unit.</summary>
	public IReadOnlySet<int>? Taken { get; init; }

	/// <summary>The battles whose titles changed since the sifting before; null where the titles were named whole.</summary>
	public IReadOnlySet<int>? Renamed { get; init; }

	/// <summary>What the pattern keeps of this sifting, for a record read later to sift from: set by the pattern.</summary>
	public object? Now { get; set; }

	/// <summary>Whether the pattern grew what it kept rather than sifting whole: set by the pattern, for the tools' look.</summary>
	public bool Grew { get; set; }
}
