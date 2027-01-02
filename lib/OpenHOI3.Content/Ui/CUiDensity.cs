using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A density (<c>docs/mechanics/uilanguage.md</c>, section 8.3): a second set of token overrides, laid over whatever theme
/// is chosen; at the top level, or inside a theme for what it changes under that theme alone. <c>default</c> always
/// exists and needs no block.
/// </summary>
public sealed class CUiDensity : CUiDeclaration
{
	public const string DefaultName = "default";

	public CUiDensity(string name, CUiProps props, CUiTokens tokens, string theme, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Tokens = tokens;
		Theme = theme;
	}

	public override string Keyword => "density";

	public CUiTokens Tokens { get; }

	/// <summary>The theme it is given inside; empty at the top level.</summary>
	public string Theme { get; }

	/// <summary>The localisation key of the name the options show.</summary>
	public string Title => Props.Text("title");

	/// <summary>The density it is a further step of, whose tokens stand where it gives none; empty for a root.</summary>
	public string Parent => Props.Text("parent");

	/// <summary>Whether the player is given it to choose; if not it is had only on a canvas under its <see cref="Below"/>.</summary>
	public bool Offered => Props.Get("offered")?.IsTrue != false;

	/// <summary>The canvas width under which it is had by itself (section 18); null where not given.</summary>
	public CUiValue? Below => Props.Get("below");

	/// <summary>How many of the screen's pixels a unit must at least be for it to be had (section 8.3); nought where not given.</summary>
	public double LeastScale => Props.Get("least_scale")?.Number ?? 0;
}
