using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A theme (<c>docs/mechanics/uilanguage.md</c>, section 8.2): its tokens, a parent whose every token it has unless it
/// gives its own, the styles that stand before the top level's under it, its own densities, and its ramps.
/// </summary>
public sealed class CUiTheme : CUiDeclaration
{
	public CUiTheme(string name, CUiProps props, CUiTokens tokens, IReadOnlyList<CUiStyle> styles,
		IReadOnlyList<CUiDensity> densities, IReadOnlyList<CUiRamp> ramps, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Tokens = tokens;
		Styles = styles;
		Densities = densities;
		Ramps = ramps;
	}

	public override string Keyword => "theme";

	public CUiTokens Tokens { get; }

	public IReadOnlyList<CUiStyle> Styles { get; }

	public IReadOnlyList<CUiDensity> Densities { get; }

	public IReadOnlyList<CUiRamp> Ramps { get; }

	public string Title => Props.Text("title");

	/// <summary>The theme it inherits from; empty for a root.</summary>
	public string Parent => Props.Text("parent");

	/// <summary>Whether it says it is the one taken where the player has chosen none.</summary>
	public bool IsDefault => Props.Get("default")?.IsTrue == true;

	/// <summary>Whether a cycle of parents was cut at this theme: its parent is not followed (section 8.2).</summary>
	public bool ParentCut { get; internal set; }
}
