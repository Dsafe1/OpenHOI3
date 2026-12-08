using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The largest line of letters an army's land holds (<c>docs/mechanics/video.md</c>, section 4, <i>Lettered</i>): its box -
/// the capitals with a margin above and below and room before and after - laid at an angle and grown until it would leave
/// the land, so that the line runs along the land's length as far as the land is thick there. Tried level, every 15 degrees
/// to <see cref="MostAngle"/> either way, along the land's longest direction and at the last frame's angle; a line turned
/// is scored a little lower, so that a land as long every way is lettered level. In cells.
/// </summary>
public static class CWikiVideoLetterFitter
{
	/// <summary>The most a line is turned from level either way: never steeper, never upside down.</summary>
	public const double MostAngle = 60;

	/// <summary>The margin above and below the capitals, and the room before and after the line, shares of the capitals' height.</summary>
	public const double Pad = 0.12, PadAlong = 0.3;

	/// <summary>Liberation Sans Bold's capitals' height over its size, near enough.</summary>
	public const double CapitalShare = 0.7;

	/// <summary>How much lower a line turned the most is scored than a level one of the same size.</summary>
	public const double Tilt = 0.3;

	/// <summary>The angles always tried, level first.</summary>
	public static readonly IReadOnlyList<double> Angles = new double[] { 0, 15, -15, 30, -30, 45, -45, 60, -60 };

	/// <summary>
	/// A line's length in its capitals' heights: Liberation Sans Bold's advances - a digit 0.556 of its size, a comma and a
	/// point 0.278, an M 0.833, a K 0.722, anything else 0.6 - and <paramref name="tracking"/> of its size between letters.
	/// </summary>
	public static double Length(string text, double tracking = 0)
	{
		double em = 0;
		foreach (char c in text)
		{
			em += c switch
			{
				>= '0' and <= '9' => 0.556,
				',' or '.' or ' ' => 0.278,
				'M' => 0.833,
				'K' => 0.722,
				_ => 0.6,
			};
		}
		em += Math.Max(0, text.Length - 1) * tracking;
		return em / CapitalShare;
	}

	/// <summary>A line's box, its length over its height: the letters spaced their most, with the room before and after and the margins.</summary>
	public static double Aspect(string text) =>
		(Length(text, CWikiVideoLettering.MostTracking) + 2 * PadAlong) / (1 + 2 * Pad);

	/// <summary>
	/// The best place for a line of <paramref name="text"/> in a shape: the largest at any angle tried, a turned one scored
	/// lower, its capitals at most <paramref name="most"/> cells high and, of the places as large, the nearest
	/// <paramref name="near"/>. With the <paramref name="last"/> frame's, that one's angle and middle are kept where the line
	/// may still be <paramref name="keep"/> of the best's size there, so that a line does not jump between two places alike.
	/// Null where nothing of the shape holds one.
	/// </summary>
	public static CWikiVideoLetterFit? Best(CWikiVideoLetterShape shape, string text, (double X, double Y) near, double most,
		CWikiVideoLetterFit? last = null, double keep = 0.85)
	{
		if (shape.Cells == 0)
		{
			return null;
		}
		double aspect = Aspect(text);
		IEnumerable<double> angles = Angles.Append(Math.Clamp(shape.Axis, -MostAngle, MostAngle));
		if (last is not null)
		{
			angles = angles.Append(last.Angle);
		}
		CWikiVideoLetterFit? best = null;
		double bestScore = 0;
		foreach (double angle in angles.Distinct())
		{
			if (Largest(shape, angle, aspect, near, most) is { } fit && Score(fit) > bestScore + 1e-9)
			{
				best = fit;
				bestScore = Score(fit);
			}
		}
		if (last is not null && Around(shape, last.Angle, aspect, (last.X, last.Y), most) is { } stay && Score(stay) >= keep * bestScore)
		{
			return stay;
		}
		return best;
	}

	/// <summary>A place's score: its capitals' height, less for a line turned from level.</summary>
	public static double Score(CWikiVideoLetterFit fit) => fit.Height * (1 - Tilt * Math.Abs(fit.Angle) / MostAngle);

	/// <summary>
	/// The largest box of the given length over height a shape holds at an angle, its capitals at most <paramref name="most"/>
	/// cells high; of the places as large, the nearest <paramref name="near"/>. The shape is sampled in the box's own frame, a
	/// cell across and its length over height a cell along, so that the box is a square of samples, and the largest square
	/// of samples inside found at once (each sample the side of the largest square ending at it).
	/// </summary>
	public static CWikiVideoLetterFit? Largest(CWikiVideoLetterShape shape, double angle, double aspect, (double X, double Y) near, double most)
	{
		if (shape.Cells == 0)
		{
			return null;
		}
		double t = angle * Math.PI / 180, c = Math.Cos(t), s = Math.Sin(t);
		// Along the line (c, -s) and across it, downward (s, c), in cells with y down.
		double uMin = double.MaxValue, uMax = double.MinValue, vMin = double.MaxValue, vMax = double.MinValue;
		foreach ((double x, double y) in new[] { ((double)shape.MinX, (double)shape.MinY), (shape.MaxX + 1.0, shape.MinY), (shape.MinX, shape.MaxY + 1.0), (shape.MaxX + 1.0, shape.MaxY + 1.0) })
		{
			double u = x * c - y * s, v = x * s + y * c;
			uMin = Math.Min(uMin, u);
			uMax = Math.Max(uMax, u);
			vMin = Math.Min(vMin, v);
			vMax = Math.Max(vMax, v);
		}
		double across = 1, along = aspect;
		int nu = Math.Max(1, (int)Math.Ceiling((uMax - uMin) / along)), nv = Math.Max(1, (int)Math.Ceiling((vMax - vMin) / across));
		var side = new int[nu * nv];
		int largest = 0;
		for (int j = 0; j < nv; j++)
		{
			double v = vMin + (j + 0.5) * across;
			for (int i = 0; i < nu; i++)
			{
				double u = uMin + (i + 0.5) * along;
				if (!shape.Holds(c * u + s * v, -s * u + c * v))
				{
					continue;
				}
				int up = j > 0 ? side[(j - 1) * nu + i] : 0, left = i > 0 ? side[j * nu + i - 1] : 0, both = i > 0 && j > 0 ? side[(j - 1) * nu + i - 1] : 0;
				int k = 1 + Math.Min(up, Math.Min(left, both));
				side[j * nu + i] = k;
				largest = Math.Max(largest, k);
			}
		}
		if (largest == 0)
		{
			return null;
		}
		double box = 1 + 2 * Pad;
		int capped = Math.Max(1, (int)Math.Ceiling(most * box / across - 1e-9));
		int size = Math.Min(largest, capped);
		double ru = near.X * c - near.Y * s, rv = near.X * s + near.Y * c;
		double bestU = 0, bestV = 0, bestD = double.MaxValue;
		for (int j = 0; j < nv; j++)
		{
			for (int i = 0; i < nu; i++)
			{
				int k = side[j * nu + i];
				if (k < size)
				{
					continue;
				}
				// The squares of the size inside the largest ending here: their middles fill a box, the nearest the place wanted taken.
				double u1 = uMin + (i + 1 - size / 2.0) * along, v1 = vMin + (j + 1 - size / 2.0) * across;
				double u0 = uMin + (i + 1 - k + size / 2.0) * along, v0 = vMin + (j + 1 - k + size / 2.0) * across;
				double mu = Math.Clamp(ru, u0, u1), mv = Math.Clamp(rv, v0, v1);
				double d = (mu - ru) * (mu - ru) + (mv - rv) * (mv - rv);
				if (d < bestD)
				{
					bestD = d;
					bestU = mu;
					bestV = mv;
				}
			}
		}
		double height = Math.Min(size * across / box, most);
		return new CWikiVideoLetterFit(c * bestU + s * bestV, -s * bestU + c * bestV, angle, height);
	}

	/// <summary>
	/// The largest box of the given length over height a shape holds about a middle at an angle, its capitals at most
	/// <paramref name="most"/> cells high: null where not even a cell's height does.
	/// </summary>
	public static CWikiVideoLetterFit? Around(CWikiVideoLetterShape shape, double angle, double aspect, (double X, double Y) middle, double most)
	{
		double t = angle * Math.PI / 180, c = Math.Cos(t), s = Math.Sin(t);
		double box = 1 + 2 * Pad;
		bool Fits(double height)
		{
			double length = aspect * height, step = Math.Max(0.7, height / 40);
			int nu = Math.Max(1, (int)Math.Ceiling(length / step)), nv = Math.Max(1, (int)Math.Ceiling(height / step));
			for (int j = 0; j < nv; j++)
			{
				double v = -height / 2 + (j + 0.5) * height / nv;
				for (int i = 0; i < nu; i++)
				{
					double u = -length / 2 + (i + 0.5) * length / nu;
					if (!shape.Holds(middle.X + c * u + s * v, middle.Y - s * u + c * v))
					{
						return false;
					}
				}
			}
			return true;
		}
		double lo = 0, hi = most * box;
		if (Fits(hi))
		{
			lo = hi;
		}
		else
		{
			for (int k = 0; k < 14; k++)
			{
				double mid = (lo + hi) / 2;
				if (Fits(mid))
				{
					lo = mid;
				}
				else
				{
					hi = mid;
				}
			}
		}
		return lo < 1 ? null : new CWikiVideoLetterFit(middle.X, middle.Y, angle, lo / box);
	}
}
