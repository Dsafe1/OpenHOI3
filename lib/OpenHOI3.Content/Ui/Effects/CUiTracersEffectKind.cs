using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>tracers</c>, an effect of the atmosphere: tracers rising into the sky (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiTracersEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("tracers", "tracers rising into the sky",
		CUiKeys.Number("rate", least: 0),
		CUiKeys.Length("height"));
}
