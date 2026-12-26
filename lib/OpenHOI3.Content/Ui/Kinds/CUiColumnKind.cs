namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>column</c>: its children one after another, down (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public static class CUiColumnKind
{
	public static readonly CUiKind Kind = new("column", EUiKindFamily.Container, CUiSharedKeys.Of("column", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, CUiRowKind.Own))
	{
		Doc = "its children one after another, down",
	};
}
