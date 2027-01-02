using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>tracers</c>, an effect of the atmosphere: tracers rising into the sky (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiTracersEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("tracers", "tracers rising into the sky",
		CUiKeys.Number("rate", least: 0) with { Default = "0.5", Doc = "how many guns open fire a second" },
		CUiKeys.Length("reach") with { Default = "880", Doc = "how far they climb from the rectangle's foot" },
		CUiKeys.Text("behind") with { Doc = "a picture as large as what the effect stands in, whose solid parts stand before it" },
		CUiKeys.Bool("opens") with { Doc = "already going as it comes up, and not after a while" });
}
