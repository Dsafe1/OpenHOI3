using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// A named rectangle an expression may measure from (<c>docs/mechanics/uilanguage.md</c>, section 7): <c>screen</c>,
/// <c>parent</c>, <c>host</c>... and the edges and sizes of it that may be named. <c>window:&lt;name&gt;</c> is the
/// rectangle of another window, by its name.
/// </summary>
public sealed record CUiAnchor(string Name) : CUiEntry(Name)
{
	public IReadOnlyList<string> Edges { get; init; } = Array.Empty<string>();

	/// <summary>Whether what follows its dot is a name of the mod's or a screen's and no edge: <c>fact.level</c>.</summary>
	public bool AnyEdge { get; init; }

	/// <summary>Whether it is written with a window's name after a colon, <c>window:unitpanel</c>, as well as alone.</summary>
	public bool TakesName { get; init; }

	/// <summary>Whether it means nothing without one: a part of a window, <c>node:topbar/alerts</c>.</summary>
	public bool NeedsName { get; init; }

	/// <summary>Whether that name is a part's of the same window, and no window's with a part's after it: <c>sibling:first</c>.</summary>
	public bool Within { get; init; }
}
