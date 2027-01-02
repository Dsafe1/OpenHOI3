using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A ground of a theme's (<c>docs/mechanics/uilanguage.md</c>, section 8.6): what its tokens are on some of its plates - ink on
/// paper, dark words on a light key - for whatever is written and drawn on them. A style, or a node, names the ground that
/// begins with it.
/// </summary>
public sealed class CUiGround : CUiDeclaration
{
	/// <summary>The ground a style or a node names to be back on the theme's own: a dark well let into paper.</summary>
	public const string None = "none";

	public CUiGround(string name, CUiProps props, CUiTokens tokens, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Tokens = tokens;
	}

	public override string Keyword => "ground";

	public CUiTokens Tokens { get; }
}
