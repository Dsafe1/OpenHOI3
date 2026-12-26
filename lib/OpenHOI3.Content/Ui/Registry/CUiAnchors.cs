using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The named rectangles an expression measures from (<c>docs/mechanics/uilanguage.md</c>, section 7): each written
/// <c>anchor.edge</c>, or for another window <c>window:name.edge</c>.
/// </summary>
public static class CUiAnchors
{
	private static readonly string[] Edges = { "left", "right", "top", "bottom", "width", "height" };

	public static IReadOnlyList<CUiAnchor> All { get; } = new[]
	{
		new CUiAnchor("screen") { Edges = Edges, Doc = "the canvas" },
		new CUiAnchor("parent") { Edges = Edges, Doc = "the node's parent's inner rectangle" },
		new CUiAnchor("host") { Edges = Edges, Doc = "the rectangle the window's .gui declaration gives it, where the engine put it" },
		new CUiAnchor("window") { Edges = Edges, TakesName = true, Doc = "the declared window's own rectangle; `window:<name>` another's" },
		new CUiAnchor("node") { Edges = Edges, TakesName = true, NeedsName = true,
			Doc = "a named part of another declared window, where it stands: `node:<window>/<name>`" },
		new CUiAnchor("sibling") { Edges = Edges, TakesName = true, NeedsName = true, Within = true,
			Doc = "in a `free`, a named child of the same `free` that stands before this one: `sibling:<name>`" },
		new CUiAnchor("topbar") { Edges = Edges, Doc = "the engine's top bar, an empty rectangle at the screen's edge where there is none" },
		new CUiAnchor("minimap") { Edges = Edges, Doc = "the engine's minimap, an empty rectangle at the screen's edge where there is none" },
		new CUiAnchor("beside") { Edges = Edges, Doc = "what its screen brought the window up beside: the row or the key it was asked at" },
		new CUiAnchor("fact") { AnyEdge = true, Doc = "a fact that is a number, `fact.level`: how deep in a tree a row stands; nought where none is published" },
		new CUiAnchor("pointer") { Edges = new[] { "left", "top", "x", "y" }, Doc = "the pointer" },
	};
}
