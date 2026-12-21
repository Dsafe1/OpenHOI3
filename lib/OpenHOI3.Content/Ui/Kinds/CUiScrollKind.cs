using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>scroll</c>: one child, larger than itself, moved (<c>docs/mechanics/uilanguage.md</c>, sections 10.1 and 16).</summary>
public static class CUiScrollKind
{
	public static readonly CUiKind Kind = new("scroll", EUiKindFamily.Container, CUiSharedKeys.Of("scroll", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			CUiKeys.Word("axis", "across", "down", "both") with { Default = "down" },
			CUiKeys.Bool("glide") with { Default = "yes" },
			CUiKeys.Name("rail") with { Doc = "the style its rail is drawn in" },
			CUiKeys.Length("wheel") with { Default = "72" },
		}))
	{
		Doc = "one child, larger than itself, moved",
		Since = CUiVersion.Later,
	};
}
