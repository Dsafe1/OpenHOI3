using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>field</c>: a box typed into, of the mod's own, read by a controller (<c>docs/mechanics/uilanguage.md</c>, section 10.2).</summary>
public static class CUiFieldKind
{
	public static readonly CUiKind Kind = new("field", EUiKindFamily.Part, CUiSharedKeys.Of("field", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.TextKeys, new[] { CUiKeys.Text("hint") }))
	{
		Doc = "a box typed into",
		Since = CUiVersion.Later,
	};
}
