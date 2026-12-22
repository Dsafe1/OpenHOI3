using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>flak</c>, an effect of the atmosphere: flak bursting in the sky (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiFlakEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("flak", "flak bursting in the sky",
		CUiKeys.Number("rate", least: 0) with { Default = "0.32", Doc = "how many a second, now one and now three at once" },
		CUiKeys.Number("size", least: 0) with { Default = "1" },
		CUiKeys.Text("behind") with { Doc = "a picture as large as what the effect stands in, whose solid parts stand before it" },
		CUiKeys.Bool("opens") with { Doc = "already going as it comes up, and not after a while" });
}
