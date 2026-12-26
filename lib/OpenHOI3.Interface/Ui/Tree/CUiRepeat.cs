namespace OpenHOI3.Interface.Ui.Tree;

/// <summary>
/// An <c>each</c> of a tree as it was built (<c>docs/mechanics/uilanguage.md</c>, section 13.3): its list's path and its key as
/// written, and what the list was (<see cref="Bindings.CUiEntries.Signature"/>) - once that is another, the tree is made again.
/// </summary>
public sealed record CUiRepeat(string Each, string Key, string Signature);
