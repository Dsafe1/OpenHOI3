using System;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// The eases, the standard set taken whole and once (<c>docs/mechanics/uilanguage.md</c>, section 14): <c>linear</c>; the
/// ten families usually called Penner's - each <c>in_</c>, <c>out_</c> and <c>in_out_</c> - by the functions every
/// implementation since writes them (easings.net's forms); <c>cubic_bezier</c>, CSS's (CSS Easing 1, section 3.2: the
/// curve from (0, 0) to (1, 1) through two control points, its x solved for the time); and <c>steps</c>, CSS's
/// <c>steps(n)</c> (<c>jump-end</c>: the value jumps at the end of each of n intervals). Each a pure function of the share
/// of the time gone, nought to one; <c>back</c> and <c>elastic</c> may run past nought and one between.
/// </summary>
public static class CUiEase
{
	private const double C1 = 1.70158;
	private const double C2 = C1 * 1.525;
	private const double C3 = C1 + 1;
	private const double C4 = 2 * Math.PI / 3;
	private const double C5 = 2 * Math.PI / 4.5;

	public static double Apply(CUiEaseSpec ease, double t)
	{
		t = Math.Clamp(t, 0, 1);
		return ease.Name switch
		{
			"cubic_bezier" when ease.Bezier is { } b => Bezier(b.X1, b.Y1, b.X2, b.Y2, t),
			"steps" => Steps(Math.Max(1, ease.Steps), t),
			_ => Named(ease.Name, t),
		};
	}

	public static double Named(string name, double t)
	{
		t = Math.Clamp(t, 0, 1);
		switch (name)
		{
			case "in_sine": return 1 - Math.Cos(t * Math.PI / 2);
			case "out_sine": return Math.Sin(t * Math.PI / 2);
			case "in_out_sine": return -(Math.Cos(Math.PI * t) - 1) / 2;
			case "in_quad": return t * t;
			case "out_quad": return 1 - (1 - t) * (1 - t);
			case "in_out_quad": return t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
			case "in_cubic": return t * t * t;
			case "out_cubic": return 1 - Math.Pow(1 - t, 3);
			case "in_out_cubic": return t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
			case "in_quart": return Math.Pow(t, 4);
			case "out_quart": return 1 - Math.Pow(1 - t, 4);
			case "in_out_quart": return t < 0.5 ? 8 * Math.Pow(t, 4) : 1 - Math.Pow(-2 * t + 2, 4) / 2;
			case "in_quint": return Math.Pow(t, 5);
			case "out_quint": return 1 - Math.Pow(1 - t, 5);
			case "in_out_quint": return t < 0.5 ? 16 * Math.Pow(t, 5) : 1 - Math.Pow(-2 * t + 2, 5) / 2;
			case "in_expo": return t == 0 ? 0 : Math.Pow(2, 10 * t - 10);
			case "out_expo": return t == 1 ? 1 : 1 - Math.Pow(2, -10 * t);
			case "in_out_expo":
				return t == 0 ? 0 : t == 1 ? 1 : t < 0.5 ? Math.Pow(2, 20 * t - 10) / 2 : (2 - Math.Pow(2, -20 * t + 10)) / 2;
			case "in_circ": return 1 - Math.Sqrt(1 - t * t);
			case "out_circ": return Math.Sqrt(1 - Math.Pow(t - 1, 2));
			case "in_out_circ":
				return t < 0.5 ? (1 - Math.Sqrt(1 - Math.Pow(2 * t, 2))) / 2 : (Math.Sqrt(1 - Math.Pow(-2 * t + 2, 2)) + 1) / 2;
			case "in_back": return C3 * t * t * t - C1 * t * t;
			case "out_back": return 1 + C3 * Math.Pow(t - 1, 3) + C1 * Math.Pow(t - 1, 2);
			case "in_out_back":
				return t < 0.5
					? Math.Pow(2 * t, 2) * ((C2 + 1) * 2 * t - C2) / 2
					: (Math.Pow(2 * t - 2, 2) * ((C2 + 1) * (t * 2 - 2) + C2) + 2) / 2;
			case "in_elastic":
				return t == 0 ? 0 : t == 1 ? 1 : -Math.Pow(2, 10 * t - 10) * Math.Sin((t * 10 - 10.75) * C4);
			case "out_elastic":
				return t == 0 ? 0 : t == 1 ? 1 : Math.Pow(2, -10 * t) * Math.Sin((t * 10 - 0.75) * C4) + 1;
			case "in_out_elastic":
				return t == 0 ? 0 : t == 1 ? 1 : t < 0.5
					? -(Math.Pow(2, 20 * t - 10) * Math.Sin((20 * t - 11.125) * C5)) / 2
					: Math.Pow(2, -20 * t + 10) * Math.Sin((20 * t - 11.125) * C5) / 2 + 1;
			case "in_bounce": return 1 - OutBounce(1 - t);
			case "out_bounce": return OutBounce(t);
			case "in_out_bounce": return t < 0.5 ? (1 - OutBounce(1 - 2 * t)) / 2 : (1 + OutBounce(2 * t - 1)) / 2;
			default: return t;                              // linear, and a word nothing names (reported at load)
		}
	}

	private static double OutBounce(double t)
	{
		const double n1 = 7.5625, d1 = 2.75;
		if (t < 1 / d1)
		{
			return n1 * t * t;
		}
		if (t < 2 / d1)
		{
			t -= 1.5 / d1;
			return n1 * t * t + 0.75;
		}
		if (t < 2.5 / d1)
		{
			t -= 2.25 / d1;
			return n1 * t * t + 0.9375;
		}
		t -= 2.625 / d1;
		return n1 * t * t + 0.984375;
	}

	/// <summary>CSS's <c>steps(n)</c>, <c>jump-end</c>: the share at the start of the interval the time is in; one at the end.</summary>
	public static double Steps(int n, double t) => t >= 1 ? 1 : Math.Floor(t * n) / n;

	/// <summary>CSS's <c>cubic-bezier(x1, y1, x2, y2)</c>: the curve's x solved for the time by Newton's steps, bisection where they fail, and its y.</summary>
	public static double Bezier(double x1, double y1, double x2, double y2, double t)
	{
		if (t <= 0 || t >= 1)
		{
			return t <= 0 ? 0 : 1;
		}
		x1 = Math.Clamp(x1, 0, 1);
		x2 = Math.Clamp(x2, 0, 1);
		double Curve(double a, double b, double s) => 3 * a * s * (1 - s) * (1 - s) + 3 * b * s * s * (1 - s) + s * s * s;
		double Slope(double a, double b, double s) => 3 * a * (1 - s) * (1 - s) + 6 * (b - a) * s * (1 - s) + 3 * (1 - b) * s * s;
		double u = t;
		for (int i = 0; i < 8; i++)
		{
			double error = Curve(x1, x2, u) - t;
			if (Math.Abs(error) < 1e-7)
			{
				return Curve(y1, y2, u);
			}
			double slope = Slope(x1, x2, u);
			if (Math.Abs(slope) < 1e-6)
			{
				break;
			}
			u -= error / slope;
		}
		double low = 0, high = 1;
		u = t;
		for (int i = 0; i < 60; i++)
		{
			double x = Curve(x1, x2, u);
			if (Math.Abs(x - t) < 1e-9)
			{
				break;
			}
			if (x < t)
			{
				low = u;
			}
			else
			{
				high = u;
			}
			u = (low + high) / 2;
		}
		return Curve(y1, y2, u);
	}
}
