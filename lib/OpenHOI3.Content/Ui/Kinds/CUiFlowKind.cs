using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>flow</c>: its children across or down, onto further lines as they fill (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public static class CUiFlowKind
{
	public static readonly CUiKind Kind = new("flow", EUiKindFamily.Container, CUiSharedKeys.Of("flow", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			CUiKeys.Length("line_gap"),
			CUiKeys.Integer("per_line", least: 1),
			CUiKeys.Word("axis", "across", "down") with { Default = "across", Doc = "`down`: its lines are columns, each `per_line` deep" },
			CUiKeys.Bool("reverse") with { Doc = "of columns: the first at the right, the next at its left" },
		}))
	{
		Doc = "its children across, or down, onto further lines as they fill",
	};
}
