using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A style (<c>docs/mechanics/uilanguage.md</c>, section 9): a named face and manner - its shape, its layers in the order
/// drawn, how its text is written, how it changes with its state, what it sounds like - declared once and used by name.
/// Every key is in <see cref="CUiDeclaration.Props"/>; the layers, the states and the whens are also given parted.
/// </summary>
public sealed class CUiStyle : CUiDeclaration
{
	public CUiStyle(string name, CUiProps props, IReadOnlyList<CUiLayer> layers, IReadOnlyList<CUiStateBlock> states,
		IReadOnlyList<CUiWhen> whens, string theme, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Layers = layers;
		States = states;
		Whens = whens;
		Theme = theme;
	}

	public override string Keyword => "style";

	/// <summary>The style it inherits from; empty for none.</summary>
	public string Parent => Props.Text("parent");

	public IReadOnlyList<CUiLayer> Layers { get; }

	public IReadOnlyList<CUiStateBlock> States { get; }

	public IReadOnlyList<CUiWhen> Whens { get; }

	/// <summary>The theme it is given inside, standing under that theme before the top level's; empty at the top level.</summary>
	public string Theme { get; }

	/// <summary>Whether a cycle of parents was cut at this style: its parent is not followed.</summary>
	public bool ParentCut { get; internal set; }
}
