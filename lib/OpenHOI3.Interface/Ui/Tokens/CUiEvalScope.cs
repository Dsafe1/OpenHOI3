namespace OpenHOI3.Interface.Ui.Tokens;

/// <summary>
/// Where an expression is evaluated (<c>docs/mechanics/uilanguage.md</c>, section 7): what a percentage is a share of -
/// the parent's inner size along the axis of the key - and the anchors it may measure from.
/// </summary>
public sealed record CUiEvalScope(double PercentBase, IUiAnchors? Anchors)
{
	public static readonly CUiEvalScope None = new(0, null);
}
