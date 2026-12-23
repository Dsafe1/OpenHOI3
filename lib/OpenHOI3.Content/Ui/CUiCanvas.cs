using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// What the mod says of the canvas its interface is laid out on (<c>docs/mechanics/uilanguage.md</c>, section 18):
/// <c>canvas = { least_scale = 0.75 }</c>, the least the canvas is shrunk by to fit a small window. It has no name: the
/// frontmost layer's is taken.
/// </summary>
public sealed class CUiCanvas : CUiDeclaration
{
	public CUiCanvas(CUiProps props, string file, int line, int layer) : base("canvas", props, file, line, layer)
	{
	}

	public override string Keyword => "canvas";

	/// <summary>How many of the screen's pixels a unit of the canvas is at the least; nought where nothing holds it.</summary>
	public double LeastScale => Props.Get("least_scale")?.Number ?? 0;
}
