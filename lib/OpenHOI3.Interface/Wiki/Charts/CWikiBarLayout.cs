using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A bar chart of two sides (<see cref="EWikiChartStyle.Bars"/>), as cricket draws an innings: on the upper panel a bar a
/// span of days, the first line's figure up from the middle in its colour and the second's down in its own - the
/// Manhattan; on the lower, the first's running total less the second's from the chart's first day, a line shaded toward
/// whichever side is ahead - the worm. The marked days go down both. A column a bar answers the mouse with its point's tip.
/// </summary>
public static class CWikiBarLayout
{
	public static CWikiChartDrawing Lay(CWikiChart chart, double width, CWikiWords w)
	{
		const double Gap = 22, WormHeight = 104;
		bool marked = chart.Marks.Count > 0;
		double top = 26 + (marked ? 16 : 0);
		double left = CWikiChartLayout.Left, right = width - CWikiChartLayout.Right;
		int x0 = chart.Points[0].Day, x1 = chart.Points[^1].Day + chart.BinDays;
		double X(int day) => left + (right - left) * (day - x0) / Math.Max(1, x1 - x0);

		// The upper panel: its scale the larger side's, the middle where the two sides' tops put it.
		long up = chart.Points.Max(p => p.Values.ElementAtOrDefault(0)), down = chart.Points.Max(p => p.Values.ElementAtOrDefault(1));
		(double step, _) = CWikiChartLayout.Axis(Math.Max(up, down));
		double upTop = Math.Max(step, Math.Ceiling(up / step) * step), downTop = Math.Max(step, Math.Ceiling(down / step) * step);
		double barsHeight = 150, unit = barsHeight / (upTop + downTop);
		double middle = top + upTop * unit, barsBottom = top + barsHeight;
		double YB(double v) => middle - v * unit;

		// The lower panel: the running total, its scale on the same round steps either side of nought.
		var net = new long[chart.Points.Count + 1];
		for (int i = 0; i < chart.Points.Count; i++)
		{
			long[] v = chart.Points[i].Values;
			net[i + 1] = net[i] + v.ElementAtOrDefault(0) - v.ElementAtOrDefault(1);
		}
		long high = Math.Max(0, net.Max()), low = Math.Max(0, -net.Min());
		(double netStep, _) = CWikiChartLayout.Axis(Math.Max(1, Math.Max(high, low)));
		// A side the total never went far toward has the room it needs, not a whole step's.
		double highTop = high >= netStep ? Math.Ceiling(high / netStep) * netStep : high, lowTop = low >= netStep ? Math.Ceiling(low / netStep) * netStep : low;
		if (highTop + lowTop == 0)
		{
			highTop = netStep;
		}
		double wormTop = barsBottom + Gap, wormBottom = wormTop + WormHeight, netUnit = WormHeight / (highTop + lowTop);
		double zero = wormTop + highTop * netUnit;
		double YN(double v) => zero - v * netUnit;
		var d = new CWikiChartDrawing(width, wormBottom + CWikiChartLayout.Bottom);

		// Gridlines and their labels: the figures either side of the middle, without a sign - the side says which.
		for (double v = 0; v <= upTop + 1e-9; v += step)
		{
			Grid(d, YB(v), v, left, right);
		}
		for (double v = step; v <= downTop + 1e-9; v += step)
		{
			Grid(d, YB(-v), v, left, right);
		}
		for (double v = 0; v <= highTop + 1e-9; v += netStep)
		{
			Grid(d, YN(v), v, left, right);
		}
		for (double v = netStep; v <= lowTop + 1e-9; v += netStep)
		{
			Grid(d, YN(-v), v, left, right);
		}
		CWikiChartLayout.TimeAxis(d, w, x0, x1, X, left, right, new[] { (top, barsBottom), (wormTop, wormBottom) }, wormBottom + 18);

		// The bars, a gap between them where they are wide enough to show one.
		for (int i = 0; i < chart.Points.Count; i++)
		{
			(int day, long[] values) = chart.Points[i];
			double a = X(day), b = X(day + chart.BinDays), gap = b - a > 3 ? 0.6 : 0;
			for (int side = 0; side < 2; side++)
			{
				long value = values.ElementAtOrDefault(side);
				if (value > 0)
				{
					double y0 = YB(0), y1 = YB(side == 0 ? value : -value);
					d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(a + gap / 2, Math.Min(y0, y1), Math.Max(0.8, b - a - gap), Math.Abs(y1 - y0)),
						Ink = CWikiChartLayout.Ink(chart, side), Colour = CWikiChartLayout.Colour(chart, side) });
				}
			}
		}
		d.Line(EWikiInk.Base, 1, left, middle, right, middle);

		// The worm: shaded toward the side ahead, each stretch cut where it crosses nought.
		var path = new List<double> { X(x0), YN(0) };
		for (int i = 0; i < chart.Points.Count; i++)
		{
			double xa = X(chart.Points[i].Day), xb = X(chart.Points[i].Day + chart.BinDays);
			long na = net[i], nb = net[i + 1];
			if (na != 0 && nb != 0 && Math.Sign(na) != Math.Sign(nb))
			{
				double xc = xa + (xb - xa) * na / (double)(na - nb);
				Fill(d, chart, xa, na, xc, 0, YN);
				Fill(d, chart, xc, 0, xb, nb, YN);
			}
			else
			{
				Fill(d, chart, xa, na, xb, nb, YN);
			}
			path.Add(xb);
			path.Add(YN(nb));
		}
		d.Line(EWikiInk.Base, 1, left, zero, right, zero);
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = path.ToArray(), Ink = EWikiInk.Ink, Stroke = 1.8 });

		if (marked)
		{
			CWikiChartLayout.Marks(d, chart.Marks, X, x0, x1, top - 12, top, wormBottom, right);
		}
		// Which way is which: over the plot, the unit at the left and each side's colour and name at the right, the first's
		// bars above the middle; the running total's words over its panel.
		d.Text(left, 12, chart.Unit, EWikiInk.Ink);
		var names = chart.Lines.Take(2).Select(l => l.Label).ToList();
		double at = right - names.Sum(n => 16 + CWikiChartLayout.Wide(n)) - 12 * Math.Max(0, names.Count - 1);
		for (int side = 0; side < names.Count; side++)
		{
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(at, 3, 10, 10), Ink = CWikiChartLayout.Ink(chart, side), Colour = CWikiChartLayout.Colour(chart, side) });
			d.Text(at + 15, 12, names[side], EWikiInk.Axis);
			at += 16 + CWikiChartLayout.Wide(names[side]) + 12;
		}
		d.Text(left + 6, wormTop + 12, chart.NetUnit, EWikiInk.Ink);

		// A column a bar, down both panels, answering with its point's words.
		for (int i = 0; i < chart.Points.Count; i++)
		{
			double a = X(chart.Points[i].Day), b = X(chart.Points[i].Day + chart.BinDays);
			d.Hit(new[] { a, top, b, top, b, wormBottom, a, wormBottom }, CWikiChartLayout.DefaultTip(chart, i, w));
		}
		return d;
	}

	private static void Grid(CWikiChartDrawing d, double y, double value, double left, double right)
	{
		d.Line(EWikiInk.Grid, 1, left, y, right, y);
		d.Text(left - 8, y + 4, CWikiChart.AxisLabel(value), EWikiInk.Axis, EWikiAnchor.End);
	}

	/// <summary>The worm's shading between two of its points on one side of nought, in that side's colour.</summary>
	private static void Fill(CWikiChartDrawing d, CWikiChart chart, double xa, long na, double xb, long nb, Func<double, double> y)
	{
		if (na == 0 && nb == 0)
		{
			return;
		}
		int side = na > 0 || nb > 0 ? 0 : 1;
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Polygon, Points = new[] { xa, y(0), xa, y(na), xb, y(nb), xb, y(0) },
			Ink = CWikiChartLayout.Ink(chart, side), Colour = CWikiChartLayout.Colour(chart, side), Alpha = 0.22 });
	}
}
