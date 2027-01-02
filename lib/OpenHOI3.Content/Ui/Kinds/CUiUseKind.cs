using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>use</c>: a template, here (<c>docs/mechanics/uilanguage.md</c>, section 12.1). Beside a child's own keys it takes
/// the template's parameters, any key at all until the template is known, and its holes' fillings, a block of nodes
/// under the hole's name.
/// </summary>
public static class CUiUseKind
{
	public static readonly CUiKind Kind = new("use", EUiKindFamily.Part, new CUiSchema("use",
		CUiSharedKeys.Of("use", false, CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.WideKeys).Keys)
	{
		Open = true,
		Each = CUiKeys.Nodes("block"),
	}.With(CUiKeys.Name("template")))
	{
		Doc = "a template, here",
	};
}
