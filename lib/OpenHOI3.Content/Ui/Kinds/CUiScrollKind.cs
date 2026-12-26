using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>scroll</c>: one child, larger than itself, moved (<c>docs/mechanics/uilanguage.md</c>, sections 10.1 and 16).</summary>
public static class CUiScrollKind
{
	public static readonly CUiKind Kind = new("scroll", EUiKindFamily.Container, CUiSharedKeys.Of("scroll", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			CUiKeys.Word("axis", "across", "down", "both") with
			{
				Default = "down", WordSince = new System.Collections.Generic.Dictionary<string, CUiVersion> { ["across"] = CUiVersion.Later, ["both"] = CUiVersion.Later },
			},
			CUiKeys.Either(CUiKeys.Name("rail"), CUiKeys.Block("rail", _ => CUiListKind.Rail)) with { Doc = "a thumb's style, or `{ style thumb width gap }`" },
			CUiKeys.Length("wheel") with { Default = "72", Doc = "how far a notch of the wheel sends it" },
			CUiKeys.Text("restart") with { Doc = "what it shows, `\"[fact.topic]\"`: once that is another it stands at its top again" },
			CUiKeys.Length("fade") with { Doc = "how far in from its edges it fades where there is more" },
			CUiKeys.Colour("fade_colour") with { Doc = "what it fades to: its ground's" },
		}))
	{
		Doc = "one child, larger than itself, moved",
	};
}
