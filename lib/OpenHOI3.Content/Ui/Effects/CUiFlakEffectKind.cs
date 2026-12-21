using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>flak</c>, an effect of the atmosphere: flak bursting in the sky (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiFlakEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("flak", "flak bursting in the sky",
		CUiKeys.Number("rate", least: 0),
		CUiKeys.Length("height"));
}
