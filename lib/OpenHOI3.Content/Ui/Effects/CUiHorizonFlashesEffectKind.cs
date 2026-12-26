using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>horizon_flashes</c>, an effect of the atmosphere: flashes beyond the horizon (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiHorizonFlashesEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("horizon_flashes", "flashes beyond the horizon",
		CUiKeys.Number("rate", least: 0) with { Default = "0.625", Doc = "how many a second" },
		CUiKeys.Length("reach") with { Default = "120", Doc = "how far their light reaches" },
		CUiKeys.Text("behind") with { Doc = "a picture as large as what the effect stands in, whose solid parts stand before it" },
		CUiKeys.Bool("opens") with { Doc = "already going as it comes up, and not after a while" });
}
