using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>embers</c>, an effect of the atmosphere: embers rising: the lobby's and the menu's (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiEmbersEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("embers", "embers rising: the lobby's and the menu's",
		CUiKeys.Number("rise"),
		CUiKeys.Number("drift"),
		CUiKeys.Number("size", least: 0));
}
