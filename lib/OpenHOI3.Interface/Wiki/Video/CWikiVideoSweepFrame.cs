using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A frame's sweeps (<c>docs/mechanics/video.md</c>, section 4, <i>Borders that move</i>): the moment with every sweeping
/// province its taker's - the frame's own moment having each its holder before - which the picture draws a second time and
/// lays over the first wherever a sweep has come (<see cref="CWikiVideoSweeps.SweepAt"/>, <see cref="CWikiVideoSweeps.Field"/>,
/// <see cref="CWikiVideoSweeps.Levels"/>); the pairs of provinces whose lines are drawn from here; and the front's lines
/// along them and along each sweep's moving edge, in the view's texels from its north-western corner.
/// </summary>
public sealed record CWikiVideoSweepFrame(CWikiVideoSweeps Sweeps, CWikiMapMoment After, IReadOnlySet<(int, int)> Pairs,
	IReadOnlyList<Vector2[]> Fronts);
