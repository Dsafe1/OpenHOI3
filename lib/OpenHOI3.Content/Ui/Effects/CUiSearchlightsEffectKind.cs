using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>searchlights</c>, an effect of the atmosphere: searchlights over a sky, worked out per pixel from each lamp (<c>docs/mechanics/uilanguage.md</c>, section 15.1).</summary>
public static class CUiSearchlightsEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Atmosphere("searchlights", "searchlights over a sky, worked out per pixel from each lamp",
		CUiKeys.Integer("lamps", least: 1),
		CUiKeys.Number("sweep"),
		CUiKeys.Length("width"),
		CUiKeys.Name("behind") with { Doc = "a picture that holds the beams back" });
}
