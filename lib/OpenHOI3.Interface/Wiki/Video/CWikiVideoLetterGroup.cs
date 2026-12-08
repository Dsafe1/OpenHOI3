using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// An army to be lettered onto its land (<c>docs/mechanics/video.md</c>, section 4, <i>Lettered</i>): its camp - a side's
/// number, or one of the others at war - the enemy it faces (0 none), its men, the provinces in view of the land it holds,
/// and the colour that land is shaded in, which its letters are inked in a darker shade of.
/// </summary>
public sealed record CWikiVideoLetterGroup(int Camp, int Enemy, long Men, IReadOnlyCollection<int> Provinces, (byte R, byte G, byte B) Colour);
