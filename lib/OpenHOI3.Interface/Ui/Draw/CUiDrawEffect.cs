using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// An effect of the atmosphere (<c>docs/mechanics/uilanguage.md</c>, section 15.1) in its node's rectangle: by a canvas item of its
/// own, which the engine draws again each frame while it is seen, nothing else of the surface with it.
/// </summary>
public sealed record CUiDrawEffect(int Node, string Kind, CUiRect Rect) : CUiDrawCommand(Node)
{
	/// <summary>Its keys as written, its own over those of the named effect it uses.</summary>
	public CUiProps Keys { get; init; } = CUiProps.Empty;

	/// <summary>What it stands in, which the picture of its <c>behind</c> is as large as.</summary>
	public CUiRect Within { get; init; } = Rect;

	public double Alpha { get; init; } = 1;
}
