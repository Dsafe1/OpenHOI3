using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>box</c>: an <c>OverlappingElementsBoxType</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.3).</summary>
public static class CUiBoxKind
{
	public static readonly CUiKind Kind = CUiElements.Make("box", "CGuiOverlappingBox",
		new[] { "overlappingelementsboxtype" }, "an overlapping box of the .gui files", new[]
		{
			CUiKeys.Word("from", "left", "right", "centre") with { Since = CUiVersion.Later },
		});
}
