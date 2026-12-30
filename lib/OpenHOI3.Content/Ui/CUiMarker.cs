using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// What the engine draws at a place on the map (<c>docs/mechanics/uilanguage.md</c>, section 11.7): a tree as a window's,
/// made once and instantiated for each thing marked, its <c>data</c> what the engine hands for that one. Its name is one
/// of the registry's marker kinds; the engine places it.
/// </summary>
public sealed class CUiMarker : CUiDeclaration
{
	public CUiMarker(string name, CUiProps props, IReadOnlyList<CUiNode> content, List<string> faults, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Content = content;
		Faults = faults;
	}

	public override string Keyword => "marker";

	/// <summary>The theme it is the marker's declaration for (section 8.4); empty for the one every theme without one of its own shows.</summary>
	public string Theme => Props.Text("theme");

	public IReadOnlyList<CUiNode> Content { get; }

	public List<string> Faults { get; }

	public bool Failed => Faults.Count > 0;

	private CUiWindow? _window;

	/// <summary>The marker as the tree, the layout and the surface take one: a window of its content with no place, which the engine puts on the map.</summary>
	public CUiWindow Window => _window ??= new CUiWindow(Name, Props, Content, Faults, File, Line, Layer) { IsMarker = true };
}
