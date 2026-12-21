using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>horizon_flashes</c>, an effect of the atmosphere: flashes beyond the horizon (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiHorizonFlashesEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("horizon_flashes", "flashes beyond the horizon",
		CUiKeys.Number("rate", least: 0),
		CUiKeys.Length("height"));
}
