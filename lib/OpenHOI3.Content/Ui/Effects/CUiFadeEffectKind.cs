namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>fade</c>, a group effect: one opacity for the whole, so that overlapping children do not show through each other (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public static class CUiFadeEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Group("fade", "one opacity for the whole, so that overlapping children do not show through each other", hasBuffer: true);
}
