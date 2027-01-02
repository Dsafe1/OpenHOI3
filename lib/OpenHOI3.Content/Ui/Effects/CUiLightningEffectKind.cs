using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>lightning</c>, an effect of the atmosphere: what catches the front end's strikes (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiLightningEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("lightning", "what catches the front end's strikes",
		CUiKeys.Number("gain", least: 0));
}
