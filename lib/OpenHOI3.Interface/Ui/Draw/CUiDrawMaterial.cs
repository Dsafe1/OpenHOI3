using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// A layer drawn through a material (<c>docs/mechanics/uilanguage.md</c>, sections 15.2 and 19.1): by a canvas item of its
/// own, the material's shader given the node's own values - its rectangle and shape (for <c>edge</c>), the colour the
/// layer would fill with or its picture (<c>base</c>), the parameters the layer and its states set - as per-instance
/// uniforms. The engine's tail applies the shape's edge and <see cref="Alpha"/>, every alpha that reaches it, after the
/// material's colour.
/// </summary>
public sealed record CUiDrawMaterial(int Node, string Material, CUiRect Rect, CUiShape Shape) : CUiDrawCommand(Node)
{
	public CUiRgba Base { get; init; } = CUiRgba.White;

	public string Sprite { get; init; } = "";

	public int Frame { get; init; } = 1;

	/// <summary>How many frames the picture holds side by side; nought where its sprite says.</summary>
	public int Frames { get; init; }

	/// <summary>What of the frame is drawn, in shares of it: a picture fitted or cropped.</summary>
	public CUiRect Source { get; init; } = new(0, 0, 1, 1);

	/// <summary>The layer's <c>tint</c>, white where it gives none: what the shader reads as <c>tint</c> (section 15.4).</summary>
	public CUiRgba Tint { get; init; } = CUiRgba.White;

	public IReadOnlyDictionary<string, object> Params { get; init; } = new Dictionary<string, object>();

	public double Alpha { get; init; } = 1;

	public string Blend { get; init; } = "mix";

	public string Layer { get; init; } = "";
}
