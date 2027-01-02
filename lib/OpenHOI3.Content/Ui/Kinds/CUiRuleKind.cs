using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>rule</c>: a line, drawn out as its window arrives with <c>sweep = yes</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.2).</summary>
public static class CUiRuleKind
{
	public static readonly CUiKind Kind = new("rule", EUiKindFamily.Part, CUiSharedKeys.Of("rule", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, new[] { CUiKeys.Bool("sweep") }))
	{
		Doc = "a line",
	};
}
