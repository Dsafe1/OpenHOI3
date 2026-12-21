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

	/// <summary>The canvas width under which <c>auto</c> takes it (section 18); null where not given.</summary>
	public CUiValue? Below => Props.Get("below");
}
