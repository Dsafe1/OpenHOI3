using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Ui.Shapes;

/// <summary>
/// The outline everything of a node is drawn in and hit by (<c>docs/mechanics/uilanguage.md</c>, sections 9.1 and 16): a
/// rectangle with, at each corner, a straight <c>cut</c> of so many units or a <c>round</c> of a radius. A cut or a round
/// larger than half the shorter side is held to it. <see cref="Outline"/> is the polygon, clockwise from the upper left,
/// a round corner drawn as an arc of short straight steps; the same polygon is drawn, hit and clipped by, so what is
/// drawn and what is pressed cannot part.
/// </summary>
public sealed record CUiShape
{
	public static readonly CUiShape Rectangle = new();

	/// <summary>Each corner's cut, upper left, upper right, lower right, lower left.</summary>
	public double CutUpperLeft { get; init; }
	public double CutUpperRight { get; init; }
	public double CutLowerRight { get; init; }
	public double CutLowerLeft { get; init; }

	/// <summary>Each corner's round's radius, in the same order.</summary>
	public double RoundUpperLeft { get; init; }
	public double RoundUpperRight { get; init; }
	public double RoundLowerRight { get; init; }
	public double RoundLowerLeft { get; init; }

	/// <summary>How far its left side and its right are pushed in to a point at their middle.</summary>
	public double NotchLeft { get; init; }
	public double NotchRight { get; init; }

	/// <summary>How far its head stands to the right of its foot, both within the rectangle; to the left where under nought.</summary>
	public double Slant { get; init; }

	/// <summary>Whether it is a plain rectangle: no corner cut or rounded, no side notched, not slanted.</summary>
	public bool IsRectangle =>
		Slant == 0 && NotchLeft <= 0 && NotchRight <= 0 && CutUpperLeft <= 0 && CutUpperRight <= 0 && CutLowerRight <= 0 && CutLowerLeft <= 0
		&& RoundUpperLeft <= 0 && RoundUpperRight <= 0 && RoundLowerRight <= 0 && RoundLowerLeft <= 0;

	/// <summary>
	/// The same shape grown outward by an amount (a shadow's <c>spread</c>, a hit area's <c>grow</c>): its straight edges
	/// moved out, **each cut kept the same length** - so a shadow keeps the plate's silhouette - and each round's radius
	/// grown by the amount, as CSS's box shadow has it (section 9.2). Inward where negative.
	/// </summary>
	public CUiShape Grown(double by) => this with
	{
		RoundUpperLeft = RoundUpperLeft > 0 ? Math.Max(0, RoundUpperLeft + by) : 0,
		RoundUpperRight = RoundUpperRight > 0 ? Math.Max(0, RoundUpperRight + by) : 0,
		RoundLowerRight = RoundLowerRight > 0 ? Math.Max(0, RoundLowerRight + by) : 0,
		RoundLowerLeft = RoundLowerLeft > 0 ? Math.Max(0, RoundLowerLeft + by) : 0,
	};

	/// <summary>The outline of the shape over a rectangle, clockwise from the upper left in a y-down plane.</summary>
	public List<Vector2> Outline(CUiRect rect, int arcSteps = 6)
	{
		var points = new List<Vector2>();
		double limit = Math.Min(rect.W, rect.H) / 2;
		Corner(rect.Left, rect.Top, 1, 1, CutUpperLeft, RoundUpperLeft, 180);
		Corner(rect.Right, rect.Top, -1, 1, CutUpperRight, RoundUpperRight, 270);
		if (NotchRight > 0)
		{
			points.Add(new Vector2((float)(rect.Right - Math.Min(NotchRight, rect.W)), (float)rect.CentreY));
		}
		Corner(rect.Right, rect.Bottom, -1, -1, CutLowerRight, RoundLowerRight, 0);
		Corner(rect.Left, rect.Bottom, 1, -1, CutLowerLeft, RoundLowerLeft, 90);
		if (NotchLeft > 0)
		{
			points.Add(new Vector2((float)(rect.Left + Math.Min(NotchLeft, rect.W)), (float)rect.CentreY));
		}
		if (Slant != 0 && rect.W > 0 && rect.H > 0)
		{
			double by = Math.Min(Math.Abs(Slant), rect.W), narrowed = (rect.W - by) / rect.W;
			for (int i = 0; i < points.Count; i++)
			{
				double down = (points[i].Y - rect.Top) / rect.H, across = Slant > 0 ? 1 - down : down;
				points[i] = new Vector2((float)(rect.Left + (points[i].X - rect.Left) * narrowed + by * across), points[i].Y);
			}
		}
		return points;

		// A corner at (x, y), the rectangle lying towards (dx, dy); the arc of a round from its start angle, clockwise.
		void Corner(double x, double y, int dx, int dy, double cut, double round, double startDegrees)
		{
			cut = Math.Min(cut, limit);
			round = Math.Min(round, limit);
			if (round > 0)
			{
				double cx = x + dx * round, cy = y + dy * round;
				for (int i = 0; i <= arcSteps; i++)
				{
					double angle = (startDegrees + 90.0 * i / arcSteps) * Math.PI / 180;
					points.Add(new Vector2((float)(cx + round * Math.Cos(angle)), (float)(cy + round * Math.Sin(angle))));
				}
				return;
			}
			if (cut > 0)
			{
				// Clockwise: along the edge coming in, then the edge going out.
				bool vertical = (dx == 1 && dy == 1) || (dx == -1 && dy == -1);
				if (vertical)
				{
					points.Add(new Vector2((float)x, (float)(y + dy * cut)));
					points.Add(new Vector2((float)(x + dx * cut), (float)y));
				}
				else
				{
					points.Add(new Vector2((float)(x + dx * cut), (float)y));
					points.Add(new Vector2((float)x, (float)(y + dy * cut)));
				}
				return;
			}
			points.Add(new Vector2((float)x, (float)y));
		}
	}

	/// <summary>Whether a point lies inside the outline over a rectangle (even-odd, a point on an edge counting inside).</summary>
	public bool Contains(CUiRect rect, double x, double y)
	{
		if (!rect.Contains(x, y) && !(x == rect.Right || y == rect.Bottom))
		{
			return false;
		}
		return IsRectangle || CUiPolygon.Contains(Outline(rect), x, y);
	}
}
