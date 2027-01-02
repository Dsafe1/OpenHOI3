using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>smoke</c>, an effect of the atmosphere: smoke drifting (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiSmokeEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("smoke", "smoke drifting",
		CUiKeys.Number("scale", least: 0));
}
