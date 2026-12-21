using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// One thing a patch does (<c>docs/mechanics/uilanguage.md</c>, section 12.2): for a <c>replace</c> or an <c>add</c>,
/// the block and the nodes; for an <c>add</c>, where they go - <c>start</c>, <c>end</c>, or before or after a named node;
/// for a <c>set</c>, the node and the keys, checked against its kind once the tree is known; for a <c>hide</c>, the names.
/// </summary>
public sealed class CUiPatchOp
{
	public EUiPatchOp Op { get; init; }

	/// <summary>The block replaced or added to.</summary>
	public string Block { get; init; } = "";

	/// <summary>The node a <c>set</c> sets keys on.</summary>
	public string Node { get; init; } = "";

	/// <summary>An <c>add</c>'s place: <c>start</c> or <c>end</c>, where it names no node.</summary>
	public string At { get; init; } = "end";

	public string Before { get; init; } = "";

	public string After { get; init; } = "";

	public IReadOnlyList<CUiNode> Nodes { get; init; } = Array.Empty<CUiNode>();

	/// <summary>A <c>set</c>'s keys, as written.</summary>
	public CUiProps Keys { get; init; } = CUiProps.Empty;

	/// <summary>A <c>hide</c>'s names.</summary>
	public IReadOnlyList<string> Names { get; init; } = Array.Empty<string>();

	public int Line { get; init; }
}
