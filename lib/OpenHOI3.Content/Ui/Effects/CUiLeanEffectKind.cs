namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>lean</c>, a group effect: a plane leant back about an edge, in perspective, its input passed through the same mapping (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public static class CUiLeanEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Group("lean", "a plane leant back about an edge, in perspective, its input passed through the same mapping", hasBuffer: true);
}
