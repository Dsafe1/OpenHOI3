using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>canvas</c>: a picture a controller paints, again only when its size, an input, the theme or the density changes
/// (<c>docs/mechanics/uilanguage.md</c>, sections 10.2 and 17.3).
/// </summary>
public static class CUiCanvasKind
{
	public static readonly CUiKind Kind = new("canvas", EUiKindFamily.Part, CUiSharedKeys.Of("canvas", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, new[]
		{
			CUiKeys.Name("paint") with { Doc = "the controller's function that paints it" },
			CUiKeys.List("inputs", CUiValueTypes.Text) with { Doc = "what it is painted again for: `\"fact.chosen_country\"`" },
		}))
	{
		Doc = "a picture a controller paints",
		Since = CUiVersion.Later,
	};
}
