using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A patch (<c>docs/mechanics/uilanguage.md</c>, section 12.2): changes to a window or a template, always or under a
/// <c>when</c>. Every layer's patches apply, the rearmost's first, and one layer's in the order read - how a submod
/// adjusts a window without restating it. Its name is its target's.
/// </summary>
public sealed class CUiPatch : CUiDeclaration
{
	public CUiPatch(string target, bool onTemplate, CUiWhen? when, IReadOnlyList<CUiPatchOp> ops, CUiProps props, string file,
		int line, int layer)
		: base(target, props, file, line, layer)
	{
		OnTemplate = onTemplate;
		When = when;
		Ops = ops;
	}

	public override string Keyword => "patch";

	/// <summary>Whether it patches a template; a window where not.</summary>
	public bool OnTemplate { get; }

	/// <summary>Under what it applies; always where null.</summary>
	public CUiWhen? When { get; }

	public IReadOnlyList<CUiPatchOp> Ops { get; }
}
