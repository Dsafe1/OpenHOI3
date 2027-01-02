using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// How a window of the <c>.gui</c> files is drawn (<c>docs/mechanics/uilanguage.md</c>, section 11): its own keys and the
/// tree that is built inside it instead of its type's children. A name written <c>parent/window</c> is the declaration
/// for that parent alone, standing before the bare name. A window that <see cref="Failed"/> is reported once with every
/// fault found, and built from its <c>.gui</c> declaration.
/// </summary>
public sealed class CUiWindow : CUiDeclaration
{
	public CUiWindow(string name, CUiProps props, IReadOnlyList<CUiNode> content, List<string> faults, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Content = content;
		Faults = faults;
		int slash = name.IndexOf('/');
		Within = slash < 0 ? "" : name[..slash];
		Window = slash < 0 ? name : name[(slash + 1)..];
	}

	public override string Keyword => IsMarker ? "marker" : "window";

	/// <summary>Whether it is a <c>marker</c>'s (section 11.7): no window of the files, and only a <c>key</c> in it takes the pointer.</summary>
	public bool IsMarker { get; init; }

	/// <summary>What is inside it: one container, or several nodes, which are a <c>stack</c>.</summary>
	public IReadOnlyList<CUiNode> Content { get; }

	/// <summary>The window of the <c>.gui</c> files it is: the name after a slash.</summary>
	public string Window { get; }

	/// <summary>The parent it is declared for alone, before a slash; empty for every parent.</summary>
	public string Within { get; }

	/// <summary>The theme it is the window's declaration for (section 8.4); empty for the one every theme without one of its own shows.</summary>
	public string Theme => Props.Text("theme");

	/// <summary>Names of its type's left out on purpose (section 11.1).</summary>
	public IReadOnlyList<string> Omit => Props.Names("omit");

	/// <summary>Every fault that makes it fail, each with its line.</summary>
	public List<string> Faults { get; }

	public bool Failed => Faults.Count > 0;

	/// <summary>Every node of its tree, depth first, a use's fillings with them; the templates it uses not opened.</summary>
	public IEnumerable<CUiNode> Nodes() => CUiNode.WalkAll(Content);

	public bool Is(string name) => string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);
}
