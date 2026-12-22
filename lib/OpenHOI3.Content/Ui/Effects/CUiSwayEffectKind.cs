using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>sway</c>, a group effect: moved a few units against the camera's motion, sprung (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public static class CUiSwayEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Group("sway", "moved a few units against the camera's motion, sprung", hasBuffer: false, By);

	/// <summary>How far it is moved, a <c>lean</c>'s too: one key of a group's.</summary>
	internal static CUiKey By => CUiKeys.Length("sway") with
	{
		Default = "0", Doc = "how many units it is moved against the map's camera at that one's full speed", Capability = "group_sway",
	};
}
