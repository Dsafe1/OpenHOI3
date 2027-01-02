using System;

namespace OpenHOI3.Interface.Ui;

/// <summary>
/// A rectangle in units of the 1080-high canvas (<c>docs/mechanics/uilanguage.md</c>, section 7): its left and top edges,
/// its width and its height. Layout's rectangles are in a window's own coordinates, from its corner.
/// </summary>
public readonly record struct CUiRect(double X, double Y, double W, double H)
{
	public static readonly CUiRect Empty = new(0, 0, 0, 0);

	public double Left => X;

	public double Top => Y;

	public double Right => X + W;

	public double Bottom => Y + H;

	public double CentreX => X + W / 2;

	public double CentreY => Y + H / 2;

	/// <summary>The rectangle between four edges.</summary>
	public static CUiRect FromEdges(double left, double top, double right, double bottom) => new(left, top, right - left, bottom - top);

	/// <summary>Grown outward by an amount on every side; inward where negative, never under nought.</summary>
	public CUiRect Inflate(double by) => new(X - by, Y - by, Math.Max(0, W + 2 * by), Math.Max(0, H + 2 * by));

	/// <summary>Shrunk by pad on each side, never under nought.</summary>
	public CUiRect Inside(CUiEdges pad) =>
		new(X + pad.Left, Y + pad.Top, Math.Max(0, W - pad.Left - pad.Right), Math.Max(0, H - pad.Top - pad.Bottom));

	public CUiRect Offset(double dx, double dy) => new(X + dx, Y + dy, W, H);

	public bool Contains(double x, double y) => x >= X && x < Right && y >= Y && y < Bottom;

	/// <summary>Whether the two share any area; edges that touch do not.</summary>
	public bool Overlaps(CUiRect other) => X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

	/// <summary>Whether every point of the other is inside this one, to a margin.</summary>
	public bool Holds(CUiRect other, double margin = 0) =>
		other.X >= X - margin && other.Y >= Y - margin && other.Right <= Right + margin && other.Bottom <= Bottom + margin;

	public override string ToString() => FormattableString.Invariant($"({X:0.###}, {Y:0.###}, {W:0.###} x {H:0.###})");
}
