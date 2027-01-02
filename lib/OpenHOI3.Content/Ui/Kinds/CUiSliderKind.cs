using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>slider</c>: a figure of the mod's own, set by hand (<c>docs/mechanics/uilanguage.md</c>, section 10.2): drawn part by part as a
/// <c>scrollbar</c> is, its value its page's or a fact's. What it stands at is the fact of its <c>name</c> while it is dragged,
/// and its <c>press</c> is done as it is let go.
/// </summary>
public static class CUiSliderKind
{
	public static readonly CUiKind Kind = new("slider", EUiKindFamily.Part, CUiSharedKeys.Of("slider", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, new[]
		{
			CUiKeys.Number("value") with { Bindable = true, Doc = "what it is set at" },
			CUiKeys.Number("least") with { Bindable = true, Default = "0" },
			CUiKeys.Number("most") with { Bindable = true, Default = "100" },
			CUiKeys.Number("step", least: 0) with { Default = "1", Doc = "what it goes by; nought for any figure" },
			CUiSharedKeys.Press("press", done: true) with { Doc = "done as it is let go: `{ act = share value = \"[fact.<its name>]\" }`" },
			CUiKeys.Text("tooltip") with { Doc = "words of the mod's for the engine's tooltip" },
			CUiKeys.Block("thumb", _ => CUiScrollbarKind.Part) with { Doc = "what is moved" },
			CUiKeys.Name("fill") with { Doc = "the style of the track from its least end to the middle of the thumb" },
			CUiKeys.Length("thick") with { Doc = "how thick the track is, in the bar's middle; as the bar where not given" },
			CUiKeys.Length("inset") with { Doc = "how far short of its ends the track stops" },
		}))
	{
		Doc = "a figure of the mod's own, set by hand",
	};
}
