using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>box</c>: an <c>OverlappingElementsBoxType</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.3).</summary>
public static class CUiBoxKind
{
	public static readonly CUiKind Kind = CUiElements.Make("box", "CGuiOverlappingBox",
		new[] { "overlappingelementsboxtype" }, "an overlapping box of the .gui files", new[]
		{
			CUiKeys.Word("from", "left", "right", "centre"),
			CUiKeys.Word("axis", "across", "down") with { Default = "across", Doc = "its elements beside one another, or one under another" },
			CUiKeys.Word("scroll", "none", "glide") with
			{
				Default = "none", Capability = "box_glide",
				Doc = "`glide`: its elements never over one another, but whole, cut at the box and moved along it by the wheel and its rail",
			},
			CUiKeys.Length("gap") with { Default = "0", Doc = "the room between two elements of a box that glides", Capability = "box_glide" },
			CUiKeys.Block("rail", _ => CUiListKind.Rail) with
			{
				Doc = "`{ style thumb width gap }`: a gliding box's, at its foot, or at its right where it runs down", Capability = "box_glide",
			},
		});
}
