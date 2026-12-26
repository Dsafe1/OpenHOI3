using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A template (<c>docs/mechanics/uilanguage.md</c>, section 12.1): a piece of tree with a name, parameters and holes,
/// instantiated into a window's tree at load by <c>Interface/Ui</c>. One that fails - an unknown kind of node in it, a use
/// that reaches itself - fails every window that uses it.
/// </summary>
public sealed class CUiTemplate : CUiDeclaration
{
	public CUiTemplate(string name, CUiProps props, IReadOnlyList<CUiParam> parameters, IReadOnlyList<CUiNode> content,
		List<string> faults, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Parameters = parameters;
		Content = content;
		Faults = faults;
	}

	public override string Keyword => "template";

	public IReadOnlyList<CUiParam> Parameters { get; }

	public IReadOnlyList<CUiNode> Content { get; }

	/// <summary>Every fault that makes it fail, each with its line.</summary>
	public List<string> Faults { get; }

	public bool Failed => Faults.Count > 0;

	/// <summary>Its uses that would reach itself again, reported and not followed when it is instantiated (section 12.1).</summary>
	public List<CUiNode> CutUses { get; } = new();
}
