namespace OpenHOI3.Interface.Ui.Groups;

/// <summary>
/// The plane's lean at one place, as a transform of the canvas's units: a point is at
/// <c>(XX x + YX y + X, XY x + YY y + Y)</c>. What a window on the plane is drawn and pressed through.
/// </summary>
public readonly record struct CUiPlaneLean(double XX, double XY, double YX, double YY, double X, double Y)
{
	public static readonly CUiPlaneLean None = new(1, 0, 0, 1, 0, 0);

	public (double X, double Y) Apply(double x, double y) => (XX * x + YX * y + X, XY * x + YY * y + Y);
}
