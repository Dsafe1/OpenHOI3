using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>label</c>: words of the mod's, with any key of a text (<c>docs/mechanics/uilanguage.md</c>, sections 9.4 and 10.2).</summary>
public static class CUiLabelKind
{
	public static readonly CUiKind Kind = new("label", EUiKindFamily.Part, CUiSharedKeys.Of("label", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.TextKeys, new[]
		{
			CUiKeys.Text("text") with { Doc = "a localisation key of the mod's, or a quoted text with bindings" },
		}))
	{
		Doc = "words of the mod's",
	};
}
