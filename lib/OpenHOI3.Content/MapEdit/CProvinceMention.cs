using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>A place in a mod's files that names a province by its number.</summary>
/// <param name="Text">The words that name it: <c>controls = 5555</c>.</param>
public sealed record CProvinceMention(CFilePlace Place, string Text);
