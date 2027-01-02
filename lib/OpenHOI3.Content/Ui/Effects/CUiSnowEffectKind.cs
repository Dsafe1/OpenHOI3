using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>snow</c>, an effect of the atmosphere: snow falling, between two days of the year (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiSnowEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("snow", "snow falling, between two days of the year",
		CUiKeys.Integer("from", 1, 366) with { Doc = "the first day of the year it falls on" },
		CUiKeys.Integer("to", 1, 366) with { Doc = "the last" });
}
