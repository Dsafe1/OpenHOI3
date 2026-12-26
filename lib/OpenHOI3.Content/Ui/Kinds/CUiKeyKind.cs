using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>key</c>: a button of the mod's own, with an action (<c>docs/mechanics/uilanguage.md</c>, sections 10.2 and 13.5).</summary>
public static class CUiKeyKind
{
	public static readonly CUiKind Kind = new("key", EUiKindFamily.Part, CUiSharedKeys.Of("key", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.TextKeys, new[]
		{
			CUiKeys.Text("text"),
			CUiSharedKeys.Press("press", done: true),
			CUiKeys.Block("point", _ => CUiActions.Facts) with { Doc = "facts that hold while the pointer is on it, nothing once it has left" },
			CUiKeys.Text("tooltip") with { Doc = "words of the mod's for the engine's tooltip" },
			CUiKeys.Text("shortcut") with { Doc = "the engine's name for a key no screen or game key holds", Since = CUiVersion.Later },
		}))
	{
		Doc = "a button of the mod's own, with an action",
	};
}
