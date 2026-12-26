using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Groups;

/// <summary>
/// A <c>lean</c> group's mapping (<c>docs/mechanics/uilanguage.md</c>, section 15.3): the group's flat rectangle leant back
/// about one of its edges, seen in perspective by an eye <see cref="Distance"/> units before the middle of that edge. A
/// point <c>d</c> units in from the edge and <c>u</c> along it from the middle is drawn at <c>u k</c> and
/// <c>d cos(angle) k</c>, with <c>k = distance / (distance + d sin(angle))</c>. The edge itself does not move.
/// <para>The one mapping both ways: what is drawn is read back through <see cref="Back"/>, and a hit area's outline goes
/// through <see cref="Forward"/> - a perspective keeps straight lines straight, so an outline's corners are all of it.</para>
/// </summary>
public sealed record CUiLean(CUiRect Rect, double Angle, string About, double Distance)
{
	/// <summary>The steepest a plane may lean: at a right angle nothing of it is seen.</summary>
	public const double Most = 85;

	/// <summary>How many degrees further it leans with the map's camera at its full speed across the screen, the other way below nought.</summary>
	public double SwayAngle { get; init; }

	/// <summary>How many units it is moved against the camera at its full speed.</summary>
	public double Sway { get; init; }

	/// <summary>How much darker the far edge is drawn than the one it leans about, nought to one.</summary>
	public double Dim { get; init; }

	/// <summary>Leant so many degrees further: the camera's motion, an animation of the group's own.</summary>
	public CUiLean Further(double degrees) => degrees == 0 ? this : this with { Angle = Math.Clamp(Angle + degrees, 0, Most) };

	/// <summary>How far it goes from the edge it leans about to the other, in its own plane.</summary>
	public double Deep => About is "left" or "right" ? Rect.W : Rect.H;

	/// <summary>A group node's lean, laid out at a rectangle; null where the node is no such group.</summary>
	public static CUiLean? Of(CUiTreeNode node, CUiRect rect, CUiLook look)
	{
		if (node.Kind.Name != "group" || node.Props.Text("effect") != "lean")
		{
			return null;
		}
		double Figure(string key, double without) => node.Props.Get(key) is { } value ? look.NumberOf(value) : without;
		return new CUiLean(rect, Figure("angle", 30), node.Props.Text("about", "bottom"), Math.Max(1, Figure("distance", 1600)))
		{
			SwayAngle = Figure("sway_angle", 0), Sway = Figure("sway", 0), Dim = Math.Clamp(Figure("dim", 0), 0, 1),
		};
	}

	private double Sine => Math.Sin(Math.Clamp(Angle, 0, Most) * Math.PI / 180);
	private double Cosine => Math.Cos(Math.Clamp(Angle, 0, Most) * Math.PI / 180);

	/// <summary>The middle of the edge it leans about.</summary>
	public (double X, double Y) Hinge => About switch
	{
		"top" => (Rect.CentreX, Rect.Top),
		"left" => (Rect.Left, Rect.CentreY),
		"right" => (Rect.Right, Rect.CentreY),
		_ => (Rect.CentreX, Rect.Bottom),
	};

	/// <summary>The way from that edge into the plane, a unit long.</summary>
	public (double X, double Y) In => About switch
	{
		"top" => (0, 1), "left" => (1, 0), "right" => (-1, 0), _ => (0, -1),
	};

	/// <summary>Where a point of the flat plane is drawn.</summary>
	public (double X, double Y) Forward(double x, double y)
	{
		(double depth, double along) = Split(x, y);
		double k = Distance / Math.Max(Distance + depth * Sine, 1e-6);
		return Join(depth * Cosine * k, along * k);
	}

	/// <summary>The point of the flat plane drawn at a point; null where the plane, however far it went on, is not there.</summary>
	public (double X, double Y)? Back(double x, double y)
	{
		(double depth, double along) = Split(x, y);
		double room = Distance * Cosine - depth * Sine;
		if (room <= 1e-6)
		{
			return null;                                    // beyond where the plane meets the horizon
		}
		double flat = depth * Distance / room;
		double k = Distance / (Distance + flat * Sine);
		return k <= 0 ? null : Join(flat, along / k);
	}

	/// <summary>An outline's corners as they are drawn.</summary>
	public List<Vector2> Forward(IEnumerable<Vector2> outline) => outline.Select(point =>
	{
		(double x, double y) = Forward(point.X, point.Y);
		return new Vector2((float)x, (float)y);
	}).ToList();

	/// <summary>The rectangle on the screen that holds a flat rectangle as it is drawn.</summary>
	public CUiRect Bounds(CUiRect flat)
	{
		var corners = new[] { Forward(flat.Left, flat.Top), Forward(flat.Right, flat.Top), Forward(flat.Right, flat.Bottom), Forward(flat.Left, flat.Bottom) };
		double left = corners.Min(corner => corner.X), top = corners.Min(corner => corner.Y);
		return new CUiRect(left, top, corners.Max(corner => corner.X) - left, corners.Max(corner => corner.Y) - top);
	}

	private (double Depth, double Along) Split(double x, double y)
	{
		(double hx, double hy) = Hinge;
		(double ix, double iy) = In;
		return ((x - hx) * ix + (y - hy) * iy, (x - hx) * -iy + (y - hy) * ix);
	}

	private (double X, double Y) Join(double depth, double along)
	{
		(double hx, double hy) = Hinge;
		(double ix, double iy) = In;
		return (hx + ix * depth - iy * along, hy + iy * depth + ix * along);
	}
}
