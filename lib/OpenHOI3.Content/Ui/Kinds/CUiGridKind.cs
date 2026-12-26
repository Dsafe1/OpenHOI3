using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>grid</c>: its children in cells (<c>docs/mechanics/uilanguage.md</c>, section 10.1); its <c>columns</c> a count, a
/// list of lengths, or the name of a <c>columns</c> set a list's head and its rows share.
/// </summary>
public static class CUiGridKind
{
	public static readonly CUiKind Kind = new("grid", EUiKindFamily.Container, CUiSharedKeys.Of("grid", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			CUiKeys.Either(CUiKeys.Integer("columns", least: 1), CUiKeys.List("columns", CUiValueTypes.Length),
				CUiKeys.Name("columns")) with { Doc = "a count, a list of lengths, or a columns set's name" },
			CUiKeys.Either(CUiKeys.Integer("rows", least: 1), CUiKeys.List("rows", CUiValueTypes.Length)),
		}))
	{
		Doc = "its children in cells",
	};
}
