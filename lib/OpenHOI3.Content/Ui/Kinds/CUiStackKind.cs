using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>stack</c>: its children all in one rectangle, later over earlier (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public static class CUiStackKind
{
	public static readonly CUiKind Kind = new("stack", EUiKindFamily.Container, CUiSharedKeys.Of("stack", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			CUiKeys.Word("valign", "top", "centre", "bottom"),
		}))
	{
		Doc = "its children all in the same rectangle, later over earlier",
	};
}
