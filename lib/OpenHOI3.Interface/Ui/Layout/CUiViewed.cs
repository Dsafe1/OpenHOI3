namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// How what stands in a <c>view</c> is drawn (<c>docs/mechanics/uilanguage.md</c>, section 16): a point laid out at so far
/// from the view's corner is drawn <paramref name="Zoom"/> times as far from it, moved by <paramref name="X"/> and
/// <paramref name="Y"/>.
/// </summary>
public readonly record struct CUiViewed(double X, double Y, double Zoom)
{
	/// <summary>Where a point laid out in the window is drawn, by the view's rectangle in it.</summary>
	public (double X, double Y) Drawn(CUiRect view, double x, double y) => (view.X + X + (x - view.X) * Zoom, view.Y + Y + (y - view.Y) * Zoom);
}
