using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// A picture (<c>docs/mechanics/uilanguage.md</c>, sections 8.5 and 9.2): a sprite's frame or a file, drawn into
/// <see cref="Dest"/> from <see cref="Source"/> - a share of the frame, nought to one, cut as CSS's <c>object-fit</c> cuts -
/// or tiled, or as the original's cornered border. A mask is drawn by its channels, red times <see cref="Tint"/> and green
/// times <see cref="Tint2"/>; any other picture is never tinted. <see cref="Modulate"/> is every alpha that reaches it.
/// <see cref="ClipTo"/> cuts a <c>cover</c> at a shape that is not a plain rectangle.
/// </summary>
public sealed record CUiDrawPicture(int Node, string Sprite, int Frame, CUiRect Dest, CUiRect Source) : CUiDrawCommand(Node)
{
	public string File { get; init; } = "";

	/// <summary>How many frames the file holds side by side; nought for what its sprite says.</summary>
	public int Frames { get; init; }

	/// <summary><c>tile</c>, <c>nine</c>, or empty for a plain picture.</summary>
	public string Mode { get; init; } = "";

	public bool Mask { get; init; }

	public CUiRgba? Tint { get; init; }

	public CUiRgba? Tint2 { get; init; }

	public CUiRgba Modulate { get; init; } = CUiRgba.White;

	public string Blend { get; init; } = "mix";

	public IReadOnlyList<Vector2>? ClipTo { get; init; }

	public string Layer { get; init; } = "";
}
