using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>view</c>: what is larger than itself, enlarged to its width and moved both ways (<c>docs/mechanics/uilanguage.md</c>, sections 10.1 and 16).</summary>
public static class CUiViewKind
{
	public static readonly CUiKind Kind = new("view", EUiKindFamily.Container, CUiSharedKeys.Of("view", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			CUiKeys.Pair("zoom") with { Doc = "`{ least most }`: enlarged to fill its width between them; `{ 1 1 }` where not given" },
			CUiKeys.Bool("drag") with { Default = "yes", Doc = "moved by the pointer held on it, over what it holds too" },
			CUiSharedKeys.Press("press_right", done: true) with { Doc = "done by a click of the right button on it or on what it holds; held and moved it drags", Capability = "press_right" },
			CUiKeys.Length("wheel") with { Default = "72", Doc = "how far a notch of the wheel sends it; across with Shift" },
			CUiKeys.Either(CUiKeys.Name("rail"), CUiKeys.Block("rail", _ => CUiListKind.Rail)) with { Doc = "its rail at its right: a thumb's style, or `{ style thumb width gap }`" },
			CUiKeys.Either(CUiKeys.Name("rail_across"), CUiKeys.Block("rail_across", _ => CUiListKind.Rail)) with { Doc = "its rail at its foot, as `rail`" },
		}))
	{
		Doc = "its children where a `free` puts them, larger than itself, enlarged and moved",
	};
}
