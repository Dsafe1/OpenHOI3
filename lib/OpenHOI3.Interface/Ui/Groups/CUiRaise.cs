using System;
using System.Linq;

namespace OpenHOI3.Interface.Ui.Groups;

/// <summary>
/// A plate standing up off a <c>lean</c> group's plane (<c>docs/mechanics/uilanguage.md</c>, section 15.3): turned part of the way
/// back up about the group's edge, a little larger for being nearer, and moved off the plane by <see cref="By"/> units, all by
/// <see cref="Share"/>, nought where it lies on the plane and one where it is up. What lies on it is the flat plane's, so a point is
/// read back through both as the renderer's shader does it, and it is pressed where it is drawn.
/// </summary>
public sealed record CUiRaise(CUiLean Lean, CUiRect Plate, double Share)
{
	/// <summary>How far it comes off the plane, in units.</summary>
	public double By { get; init; } = 18;

	/// <summary>How much of the lean it gives up, nought to one.</summary>
	public double Turn { get; init; } = 0.5;

	/// <summary>How much larger it is drawn, as a share of its size.</summary>
	public double Near { get; init; } = 0.05;

	/// <summary>The plate's own lean.</summary>
	public CUiLean Own => Lean with { Angle = Lean.Angle * (1 - Turn * Share) };

	/// <summary>How much larger it is.</summary>
	public double Scale => 1 + Near * Share;

	/// <summary>How far it is moved: into the plane's way on the screen, away from the edge it leans about.</summary>
	public (double X, double Y) Moved => (Lean.In.X * By * Share, Lean.In.Y * By * Share);

	/// <summary>The middle of the plate on the edge the plane leans about, which it grows from.</summary>
	public (double X, double Y) Foot => Lean.About is "left" or "right" ? (Lean.Hinge.X, Plate.CentreY) : (Plate.CentreX, Lean.Hinge.Y);

	/// <summary>Where a point of the flat plane that lies on the plate is drawn.</summary>
	public (double X, double Y) Forward(double x, double y)
	{
		(double atX, double atY) = Own.Forward(x, y);
		(double footX, double footY) = Foot;
		(double movedX, double movedY) = Moved;
		return (footX + (atX - footX) * Scale + movedX, footY + (atY - footY) * Scale + movedY);
	}

	/// <summary>The point of the flat plane drawn at a point, where the plate is there; null where it is not.</summary>
	public (double X, double Y)? Back(double x, double y)
	{
		(double footX, double footY) = Foot;
		(double movedX, double movedY) = Moved;
		return Own.Back(footX + (x - movedX - footX) / Scale, footY + (y - movedY - footY) / Scale) is { } at && Plate.Contains(at.X, at.Y) ? at : null;
	}

	/// <summary>The rectangle on the screen that holds the plate and the front under it.</summary>
	public CUiRect Bounds()
	{
		var corners = new[]
		{
			Forward(Plate.Left, Plate.Top), Forward(Plate.Right, Plate.Top), Forward(Plate.Right, Plate.Bottom), Forward(Plate.Left, Plate.Bottom),
		};
		(double movedX, double movedY) = Moved;
		double left = corners.Min(corner => corner.X) - Math.Max(movedX, 0), right = corners.Max(corner => corner.X) - Math.Min(movedX, 0);
		double top = corners.Min(corner => corner.Y) - Math.Max(movedY, 0), bottom = corners.Max(corner => corner.Y) - Math.Min(movedY, 0);
		return new CUiRect(left, top, right - left, bottom - top);
	}
}
