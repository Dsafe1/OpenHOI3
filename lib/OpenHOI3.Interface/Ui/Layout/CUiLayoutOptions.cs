namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// What a layout is run with (<c>docs/mechanics/uilanguage.md</c>, sections 9.4 and 10.1): the measure of words; the
/// scale from canvas units to the screen's pixels - the canvas's stretch times the player's interface scale, Yoga's
/// <c>pointScaleFactor</c> - by which edges are rounded; and the least text size in the screen's own pixels, a theme's
/// <c>least_text</c> (11 where none is given).
/// </summary>
public sealed record CUiLayoutOptions(IUiTextMeasure Measure)
{
	public double Scale { get; init; } = 1;

	public double LeastText { get; init; } = 11;
}
