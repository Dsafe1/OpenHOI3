using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>A named effect of the atmosphere (<c>docs/mechanics/uilanguage.md</c>, section 15.1): its kind and keys, for an <c>effect</c> part's <c>use</c>.</summary>
public sealed class CUiEffect : CUiDeclaration
{
	public CUiEffect(string name, CUiProps props, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
	}

	public override string Keyword => "effect";

	public string Kind => Props.Text("kind");
}
