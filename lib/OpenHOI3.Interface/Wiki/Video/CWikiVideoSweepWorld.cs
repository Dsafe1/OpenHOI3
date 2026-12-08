using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// What the sweeps are planned from beside the changes of hands (<see cref="CWikiVideoSweeps.Plan"/>): which provinces are
/// sea, which meet, where each stands in the view, who held each before the first change, and whether two countries are
/// of one side at an hour - from the map and the record in a film (<see cref="CWikiVideoSweeps.FromRecord"/>), made up in
/// a test.
/// </summary>
public sealed class CWikiVideoSweepWorld
{
	public required Func<int, bool> IsSea { get; init; }

	public required Func<int, IReadOnlyList<int>> Neighbours { get; init; }

	/// <summary>A province's place in the view's texels from its north-western corner.</summary>
	public required Func<int, (float X, float Y)> Position { get; init; }

	/// <summary>Who held each province before the first change given, a country's tag; empty for nobody.</summary>
	public required Func<int, string> HeldBefore { get; init; }

	/// <summary>Whether two countries are of one side at an hour: the same, or both in one faction or on one side of a war.</summary>
	public required Func<long, string, string, bool> Allied { get; init; }

	/// <summary>The divisions arriving in a province at an hour that may have taken it: the province each came from and the hour it set out.</summary>
	public required Func<long, int, IReadOnlyList<(int Origin, long SetOut)>> Takers { get; init; }
}
