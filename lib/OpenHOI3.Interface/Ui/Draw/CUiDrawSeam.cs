namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// Where one run of plain commands ends and another begins, though both are drawn alike: round words that show their changes,
/// so that a figure rolling over is drawn again by an item of its own and not with every other word of the window
/// (<c>docs/mechanics/uilanguage.md</c>, section 19.1). Draws nothing.
/// </summary>
public sealed record CUiDrawSeam(int Node) : CUiDrawCommand(Node);
