using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A streamgraph (<see cref="EWikiChartStyle.Stream"/>): the lines stacked about a middle line, the first in the middle and
/// the rest set about it by turns, above and below, so that the largest lie in the middle; each as thick as its value,
/// smoothed between its points by a curve that never overshoots them (Fritsch and Carlson's), so a stream never thins
/// below nought or swells past its figures. A scale bar at the left in place of an axis; a stream's name in it where it is
/// thick enough to hold it; each stream a month at a time answers the mouse with its exact figure.
/// </summary>
public static class CWikiStreamLayout
{
	/// <summary>The samples drawn between two points.</summary>
	private const int Samples = 8;

	public static CWikiChartDrawing Lay(CWikiChart chart, double width, CWikiWords w)
	{
		const double Height = 300, PlotTop = 8;
		double left = 70, right = width - CWikiChartLayout.Right, bottom = PlotTop + Height;
		var d = new CWikiChartDrawing(width, bottom + CWikiChartLayout.Bottom);
		int n = chart.Points.Count, lines = chart.Lines.Count;
		int x0 = chart.Points[0].Day, x1 = chart.Points[^1].Day;
		double X(int day) => left + (right - left) * (day - x0) / Math.Max(1, x1 - x0);
		long Value(int point, int line) => Math.Max(0, chart.Points[point].Values.ElementAtOrDefault(line));
		long most = Enumerable.Range(0, n).Max(p => Enumerable.Range(0, lines).Sum(l => Value(p, l)));
		double unit = Height / Math.Max(1, most), middle = PlotTop + Height / 2;

		// The order from the bottom: the first line in the middle, the second above it, the third below, and so on.
		var order = new List<int>();
		for (int line = 0; line < lines; line++)
		{
			if (line % 2 == 1)
			{
				order.Add(line);
			}
			else
			{
				order.Insert(0, line);
			}
		}
		order.Reverse();

		// Each line's thickness at every sample, smoothed, and the boundaries stacked from the silhouette's foot.
		int samples = (n - 1) * Samples + 1;
		var xs = new double[samples];
		var thick = new double[lines][];
		for (int line = 0; line < lines; line++)
		{
			thick[line] = Smooth(Enumerable.Range(0, n).Select(p => (double)Value(p, line)).ToArray(), chart.Points.Select(p => (double)p.Day).ToArray());
		}
		for (int s = 0; s < samples; s++)
		{
			int p = Math.Min(n - 2, s / Samples);
			double t = n == 1 ? 0 : (s - p * Samples) / (double)Samples;
			xs[s] = X(chart.Points[p].Day) + (X(chart.Points[Math.Min(n - 1, p + 1)].Day) - X(chart.Points[p].Day)) * t;
		}
		var lower = new double[lines][];
		var upper = new double[lines][];
		for (int s = 0; s < samples; s++)
		{
			double total = 0;
			for (int line = 0; line < lines; line++)
			{
				total += thick[line][s];
			}
			double y = middle + total * unit / 2;
			foreach (int line in order)
			{
				(lower[line] ??= new double[samples])[s] = y;
				y -= thick[line][s] * unit;
				(upper[line] ??= new double[samples])[s] = y;
			}
		}

		CWikiChartLayout.TimeAxis(d, w, x0, x1, X, left, right, new[] { (PlotTop, bottom) }, bottom + 18);
		for (int line = 0; line < lines; line++)
		{
			var points = new List<double>();
			for (int s = 0; s < samples; s++)
			{
				points.Add(xs[s]);
				points.Add(lower[line][s]);
			}
			for (int s = samples - 1; s >= 0; s--)
			{
				points.Add(xs[s]);
				points.Add(upper[line][s]);
			}
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Polygon, Strip = true, Points = points.ToArray(), Ink = CWikiChartLayout.Ink(chart, line), Colour = CWikiChartLayout.Colour(chart, line) });
		}
		// A hairline between streams, in the page's colour, so that two of one colour stay apart.
		for (int line = 0; line < lines; line++)
		{
			var edge = new double[samples * 2];
			for (int s = 0; s < samples; s++)
			{
				edge[2 * s] = xs[s];
				edge[2 * s + 1] = upper[line][s];
			}
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = edge, Ink = EWikiInk.Grid, Stroke = 0.8 });
		}

		// Names where a stream is thick enough to hold one along its width.
		for (int line = 0; line < lines; line++)
		{
			string name = chart.Lines[line].Label;
			double half = CWikiChartLayout.Wide(name) / 2 + 4;
			int best = -1;
			double bestThick = 0;
			for (int s = 0; s < samples; s++)
			{
				double here = lower[line][s] - upper[line][s];
				if (here > bestThick && xs[s] - half > left && xs[s] + half < right && Fits(xs, lower[line], upper[line], s, half))
				{
					best = s;
					bestThick = here;
				}
			}
			if (best >= 0)
			{
				int rgb = CWikiChartLayout.Colour(chart, line);
				bool dark = CWikiChartLayout.Ink(chart, line) == EWikiInk.Rgb && Luminance(rgb) > 0.5;
				d.Text(xs[best], (lower[line][best] + upper[line][best]) / 2 + 4, name, EWikiInk.Rgb, EWikiAnchor.Middle, dark ? 0x202122 : 0xFFFFFF);
			}
		}

		// The scale: a bar of a round step at the left, and its figure.
		(double step, _) = CWikiChartLayout.Axis(most);
		double barTop = middle - step * unit / 2, barBottom = middle + step * unit / 2;
		d.Line(EWikiInk.Base, 1.5, left - 14, barTop, left - 14, barBottom);
		d.Line(EWikiInk.Base, 1, left - 18, barTop, left - 10, barTop);
		d.Line(EWikiInk.Base, 1, left - 18, barBottom, left - 10, barBottom);
		d.Text(left - 22, middle - 2, CWikiWords.Figure((long)step), EWikiInk.Axis, EWikiAnchor.End);
		d.Text(left - 22, middle + 12, chart.Unit, EWikiInk.Axis, EWikiAnchor.End);

		// Each stream a point at a time, from halfway to the point before to halfway to the next.
		for (int line = 0; line < lines; line++)
		{
			for (int p = 0; p < n; p++)
			{
				if (Value(p, line) == 0)
				{
					continue;
				}
				int from = Math.Max(0, p * Samples - Samples / 2), to = Math.Min(samples - 1, p * Samples + Samples / 2);
				var region = new List<double>();
				for (int s = from; s <= to; s++)
				{
					region.Add(xs[s]);
					region.Add(lower[line][s]);
				}
				for (int s = to; s >= from; s--)
				{
					region.Add(xs[s]);
					region.Add(upper[line][s]);
				}
				d.Hit(region.ToArray(), Tip(chart, line, p, w));
			}
		}
		return d;
	}

	/// <summary>A line's figure at a point, on hover: its name, then the point's month and the figure in the chart's unit.</summary>
	public static string Tip(CWikiChart chart, int line, int point, CWikiWords w) =>
		chart.Lines[line].Label + "\n" + CWikiWords.MonthYear(w, (long)chart.Points[point].Day * CGameState.HoursPerDay) + ": "
		+ CWikiWords.Figure(chart.Points[point].Values.ElementAtOrDefault(line)) + (chart.Unit.Length > 0 ? " " + chart.Unit : "");

	/// <summary>Whether a stream is thick enough for a line of text along a stretch about a sample.</summary>
	private static bool Fits(double[] xs, double[] lower, double[] upper, int at, double half)
	{
		for (int s = 0; s < xs.Length; s++)
		{
			if (Math.Abs(xs[s] - xs[at]) <= half && lower[s] - upper[s] < CWikiChartLayout.TextHeight)
			{
				return false;
			}
		}
		return true;
	}

	private static double Luminance(int rgb) => (0.299 * (rgb >> 16 & 0xFF) + 0.587 * (rgb >> 8 & 0xFF) + 0.114 * (rgb & 0xFF)) / 255;

	/// <summary>
	/// Values at their points, sampled between them by monotone cubic interpolation (Fritsch and Carlson): the curve passes
	/// through every point and stays between each two, so it never dips below nought or rises past a figure.
	/// </summary>
	public static double[] Smooth(double[] values, double[] at)
	{
		int n = values.Length;
		if (n == 1)
		{
			return new[] { values[0] };
		}
		var slope = new double[n - 1];
		for (int i = 0; i < n - 1; i++)
		{
			slope[i] = (values[i + 1] - values[i]) / Math.Max(1e-9, at[i + 1] - at[i]);
		}
		var tangent = new double[n];
		tangent[0] = slope[0];
		tangent[n - 1] = slope[n - 2];
		for (int i = 1; i < n - 1; i++)
		{
			tangent[i] = slope[i - 1] * slope[i] <= 0 ? 0 : (slope[i - 1] + slope[i]) / 2;
		}
		for (int i = 0; i < n - 1; i++)
		{
			if (slope[i] == 0)
			{
				tangent[i] = tangent[i + 1] = 0;
				continue;
			}
			double a = tangent[i] / slope[i], b = tangent[i + 1] / slope[i], h = a * a + b * b;
			if (h > 9)
			{
				double t = 3 / Math.Sqrt(h);
				tangent[i] = t * a * slope[i];
				tangent[i + 1] = t * b * slope[i];
			}
		}
		var result = new double[(n - 1) * Samples + 1];
		for (int i = 0; i < n - 1; i++)
		{
			double span = at[i + 1] - at[i];
			for (int s = 0; s < Samples; s++)
			{
				double t = s / (double)Samples, t2 = t * t, t3 = t2 * t;
				result[i * Samples + s] = (2 * t3 - 3 * t2 + 1) * values[i] + (t3 - 2 * t2 + t) * span * tangent[i]
					+ (-2 * t3 + 3 * t2) * values[i + 1] + (t3 - t2) * span * tangent[i + 1];
			}
		}
		result[^1] = values[n - 1];
		for (int i = 0; i < result.Length; i++)
		{
			result[i] = Math.Max(0, result[i]);
		}
		return result;
	}
}
