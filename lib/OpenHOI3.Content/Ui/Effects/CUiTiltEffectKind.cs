namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>tilt</c>, a group effect: one plane turned and pushed by the map camera's motion: the HUD's (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public static class CUiTiltEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Group("tilt", "one plane turned and pushed by the map camera's motion: the HUD's", hasBuffer: true);
}
