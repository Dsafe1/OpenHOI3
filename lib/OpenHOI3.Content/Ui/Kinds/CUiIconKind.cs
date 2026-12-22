using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>icon</c>: an <c>iconType</c> a screen finds by name (<c>docs/mechanics/uilanguage.md</c>, section 10.3); with
/// <c>as = meter</c> its fill drawn as a <c>meter</c>, with <c>as = ring</c> a pie's slices as a ring.
/// </summary>
public static class CUiIconKind
{
	public static readonly CUiKind Kind = CUiElements.Make("icon", "CGuiIcon", new[] { "icontype" },
		"an icon of the .gui files", CUiMeterKind.Own, new[]
		{
			CUiKeys.Word("as", "meter", "ring", "flag") with
			{
				Doc = "drawn as a meter or a ring, the value its fill or its frame's share where it is given none; or as the plain flag of the country it shows",
			},
			CUiKeys.Length("raise") with { Doc = "how far out of a pie's ring the slice its screen chose stands, lit" },
			CUiKeys.Colour("lift") with { Doc = "what a slice too dark to be seen is mixed towards" },
			CUiKeys.Number("lift_under", 0, 1) with { Default = "0.16", Doc = "how light a slice must be not to be" },
		});
}
