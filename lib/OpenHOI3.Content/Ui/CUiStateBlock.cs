using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A style's block for a state (<c>docs/mechanics/uilanguage.md</c>, section 9.3): the keys it changes while the node is
/// in it, a layer addressed by its name. <see cref="IsOwn"/> for a state of the mod's own, <c>state = { name = ... }</c>.
/// </summary>
public sealed record CUiStateBlock(string State, CUiProps Props, int Line, bool IsOwn);
