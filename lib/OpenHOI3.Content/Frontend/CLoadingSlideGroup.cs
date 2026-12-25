using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// One of the <c>groups</c> of a mod's loading slideshow: its name, for reports alone, and the names of its pictures' files
/// (<c>docs/mechanics/frontendlook.md</c>, section 2).
/// </summary>
public sealed record CLoadingSlideGroup(string Name, IReadOnlyList<string> Pictures);
