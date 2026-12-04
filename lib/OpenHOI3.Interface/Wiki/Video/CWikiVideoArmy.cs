using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// An army of a video of the war, to be written over its land (<c>docs/mechanics/video.md</c>, section 4): its side, the
/// enemy it faces (0 none), its men, the middle of its divisions in map pixels (y counting north), and the stretches of its
/// side's land it stands on - one, or more where two of a side were written as one.
/// </summary>
public sealed record CWikiVideoArmy(int Side, int Enemy, long Men, double X, double Y, IReadOnlySet<int> Stretches);
