namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>sway</c>, a group effect: moved a few units against the camera's motion, sprung (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public static class CUiSwayEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Group("sway", "moved a few units against the camera's motion, sprung", hasBuffer: false);
}
