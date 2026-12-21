using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>view</c>: one child, panned and zoomed - the technology tree's (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public static class CUiViewKind
{
	public static readonly CUiKind Kind = new("view", EUiKindFamily.Container, CUiSharedKeys.Of("view", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			CUiKeys.Pair("zoom") with { Doc = "`{ least most }`" },
			CUiKeys.Bool("drag"),
			CUiKeys.Length("wheel"),
		}))
	{
		Doc = "one child, panned and zoomed",
		Since = CUiVersion.Later,
	};
}
