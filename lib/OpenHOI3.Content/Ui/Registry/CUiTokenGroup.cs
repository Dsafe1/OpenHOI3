using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// A group of the theme's tokens (<c>docs/mechanics/uilanguage.md</c>, section 8.1): <c>colour</c>, <c>size</c>... and
/// how each token of it is written - the key every entry of the group is read by.
/// </summary>
public sealed record CUiTokenGroup(string Name, CUiKey Value) : CUiEntry(Name);
