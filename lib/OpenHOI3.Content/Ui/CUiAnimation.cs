using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>A named animation (<c>docs/mechanics/uilanguage.md</c>, section 14), used by its name: <c>enter = seal</c>, or <c>use = seal</c> in an animation.</summary>
public sealed class CUiAnimation : CUiDeclaration
{
	public CUiAnimation(string name, CUiProps props, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
	}

	public override string Keyword => "animation";

	public string Kind => Props.Text("kind");
}
