using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Ui.Shapes;

/// <summary>What is asked of an outline (<c>docs/mechanics/uilanguage.md</c>, section 16): whether a point is inside it, whether two overlap, its bounds.</summary>
public static class CUiPolygon
{
	/// <summary>Whether a point lies inside, by the even-odd rule, a point on an edge counting inside.</summary>
	public static bool Contains(IReadOnlyList<Vector2> polygon, double x, double y)
	{
		bool inside = false;
		for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
		{
			Vector2 a = polygon[i], b = polygon[j];
			if (OnSegment(a, b, x, y))
			{
				return true;
			}
			if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X)
			{
				inside = !inside;
			}
		}
		return inside;
	}

	private static bool OnSegment(Vector2 a, Vector2 b, double x, double y)
	{
		double cross = (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X);
		if (Math.Abs(cross) > 1e-4)
		{
			return false;
		}
		return x >= Math.Min(a.X, b.X) - 1e-4 && x <= Math.Max(a.X, b.X) + 1e-4 && y >= Math.Min(a.Y, b.Y) - 1e-4 && y <= Math.Max(a.Y, b.Y) + 1e-4;
	}

	/// <summary>What of a convex outline lies inside a rectangle (Sutherland and Hodgman's clipping, a side at a time); empty where none does.</summary>
	public static List<Vector2> Within(IReadOnlyList<Vector2> outline, CUiRect rect)
	{
		var kept = new List<Vector2>(outline);
		Cut(point => point.X - (float)rect.Left);
		Cut(point => (float)rect.Right - point.X);
		Cut(point => point.Y - (float)rect.Top);
		Cut(point => (float)rect.Bottom - point.Y);
		return kept;

		void Cut(Func<Vector2, float> inside)
		{
			var next = new List<Vector2>();
			for (int i = 0; i < kept.Count; i++)
			{
				Vector2 a = kept[i], b = kept[(i + 1) % kept.Count];
				float ia = inside(a), ib = inside(b);
				if (ia >= 0)
				{
					next.Add(a);
				}
				if (ia >= 0 != ib >= 0)
				{
					next.Add(Vector2.Lerp(a, b, ia / (ia - ib)));
				}
			}
			kept = next;
		}
	}

	/// <summary>
	/// Whether two convex outlines share any area - edges that only touch do not - by the separating axis: every outline
	/// of a shape (a rectangle, cut or round corners) is convex.
	/// </summary>
	public static bool Overlap(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
	{
		return !Separated(a, b) && !Separated(b, a);
	}

	private static bool Separated(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
	{
		for (int i = 0, j = a.Count - 1; i < a.Count; j = i++)
		{
			var axis = new Vector2(-(a[i].Y - a[j].Y), a[i].X - a[j].X);
			if (axis.LengthSquared() < 1e-12f)
			{
				continue;
			}
			(double minA, double maxA) = Project(a, axis);
			(double minB, double maxB) = Project(b, axis);
			if (maxA <= minB + 1e-4 || maxB <= minA + 1e-4)
			{
				return true;
			}
		}
		return false;
	}

	private static (double, double) Project(IReadOnlyList<Vector2> polygon, Vector2 axis)
	{
		double min = double.MaxValue, max = double.MinValue;
		foreach (Vector2 point in polygon)
		{
			double d = Vector2.Dot(point, axis);
			min = Math.Min(min, d);
			max = Math.Max(max, d);
		}
		return (min, max);
	}

	/// <summary>The smallest rectangle holding the outline.</summary>
	public static CUiRect Bounds(IReadOnlyList<Vector2> polygon)
	{
		if (polygon.Count == 0)
		{
			return CUiRect.Empty;
		}
		double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
		foreach (Vector2 point in polygon)
		{
			left = Math.Min(left, point.X);
			top = Math.Min(top, point.Y);
			right = Math.Max(right, point.X);
			bottom = Math.Max(bottom, point.Y);
		}
		return CUiRect.FromEdges(left, top, right, bottom);
	}

	/// <summary>Every point moved by the same offset.</summary>
	public static List<Vector2> Offset(IReadOnlyList<Vector2> polygon, double dx, double dy)
	{
		var moved = new List<Vector2>(polygon.Count);
		foreach (Vector2 point in polygon)
		{
			moved.Add(new Vector2((float)(point.X + dx), (float)(point.Y + dy)));
		}
		return moved;
	}
}
