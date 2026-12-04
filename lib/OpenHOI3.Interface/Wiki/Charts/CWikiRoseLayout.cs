using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// Nightingale's rose (<see cref="EWikiChartStyle.Rose"/>): a rose a year, side by side, its twelve wedges the months from
/// January at the top, clockwise; a wedge's area its month's value - its radius the square root, on one scale for every
/// rose - and the lines stacked out from the middle, so each band's area is its line's figure. A faint ring at the scale's
/// round step; the months' initials about each rose; the year under it; the lines' legend under them all. Each band of a
/// wedge answers the mouse with its exact figure.
/// </summary>
public static class CWikiRoseLayout
{
	public static CWikiChartDrawing Lay(CWikiChart chart, double width, CWikiWords w)
	{
		const double Gap = 18, Caption = 22, LegendHeight = 26;
		var byYear = chart.Points.Select((p, i) => (Point: i, Date: CDate.FromDayNumber(p.Day))).GroupBy(p => p.Date.Year).OrderBy(g => g.Key).ToList();
		int years = byYear.Count, lines = chart.Lines.Count;
		int across = Math.Max(1, Math.Min(years, (int)((width + Gap) / (150 + Gap))));
		double diameter = Math.Min(240, (width - (across - 1) * Gap) / across), radius = diameter / 2 - 14;
		int rows = (years + across - 1) / across;
		long Value(int point, int line) => Math.Max(0, chart.Points[point].Values.ElementAtOrDefault(line));
		long most = Math.Max(1, chart.Points.Select((_, i) => Enumerable.Range(0, lines).Sum(l => Value(i, l))).Max());
		double R(double value) => radius * Math.Sqrt(value / most);
		double legendTop = rows * (diameter + Caption);
		var d = new CWikiChartDrawing(width, legendTop + LegendHeight);
		(double step, _) = CWikiChartLayout.Axis(most);
		double start = (width - (across * diameter + (across - 1) * Gap)) / 2;
		for (int y = 0; y < years; y++)
		{
			double cx = start + y % across * (diameter + Gap) + diameter / 2, cy = y / across * (diameter + Caption) + diameter / 2;
			for (double ring = step; ring <= most + 1e-9; ring += step)
			{
				d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = Closed(CWikiChartLayout.Ring(cx, cy, R(ring), 72)), Ink = EWikiInk.Grid });
			}
			for (int month = 1; month <= 12; month++)
			{
				double a = Angle(month - 0.5);
				d.Text(cx + (radius + 8) * Math.Sin(a), cy - (radius + 8) * Math.Cos(a) + 4, CWikiChartLayout.ShortMonth(w, month)[..1], EWikiInk.Axis, EWikiAnchor.Middle);
			}
			foreach ((int point, CDate date) in byYear[y])
			{
				double inner = 0;
				for (int line = 0; line < lines; line++)
				{
					long value = Value(point, line);
					if (value == 0)
					{
						continue;
					}
					double outer = inner + value;
					double[] wedge = Wedge(cx, cy, R(inner), R(outer), Angle(date.Month - 1), Angle(date.Month));
					d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Polygon, Strip = true, Points = wedge, Ink = CWikiChartLayout.Ink(chart, line), Colour = CWikiChartLayout.Colour(chart, line),
						Alpha = 0.85, Tip = CWikiStreamLayout.Tip(chart, line, point, w) });
					d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = Closed(wedge), Ink = EWikiInk.Grid, Stroke = 0.8 });
					inner = outer;
				}
			}
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Text, Points = new[] { cx, cy + diameter / 2 + 14 }, Text = byYear[y].Key.ToString(), Ink = EWikiInk.Ink,
				Anchor = EWikiAnchor.Middle, Bold = true });
		}
		// The legend: each line's colour and name, and what a ring is.
		double at = 4;
		for (int line = 0; line < lines; line++)
		{
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(at, legendTop + 6, 11, 11), Ink = CWikiChartLayout.Ink(chart, line),
				Colour = CWikiChartLayout.Colour(chart, line), Alpha = 0.85 });
			d.Text(at + 16, legendTop + 16, chart.Lines[line].Label, EWikiInk.Axis);
			at += 16 + CWikiChartLayout.Wide(chart.Lines[line].Label) + 16;
		}
		d.Text(width - 4, legendTop + 16, w.Text("WIKI_CHART_ROSE_RING", "Rings: every $N$ $UNIT$", ("N", CWikiWords.Figure((long)step)), ("UNIT", chart.Unit.ToLowerInvariant())),
			EWikiInk.Axis, EWikiAnchor.End);
		return d;
	}

	/// <summary>A month's edge, as an angle clockwise from the top: nought January's start, twelve December's end.</summary>
	private static double Angle(double month) => 2 * Math.PI * month / 12;

	/// <summary>A band of a wedge between two radii and two angles, its arcs in steps of some three degrees.</summary>
	private static double[] Wedge(double cx, double cy, double inner, double outer, double from, double to)
	{
		var points = new List<double>();
		int steps = 10;
		for (int i = 0; i <= steps; i++)
		{
			double a = from + (to - from) * i / steps;
			points.Add(cx + outer * Math.Sin(a));
			points.Add(cy - outer * Math.Cos(a));
		}
		for (int i = steps; i >= 0; i--)
		{
			double a = from + (to - from) * i / steps;
			points.Add(cx + inner * Math.Sin(a));
			points.Add(cy - inner * Math.Cos(a));
		}
		return points.ToArray();
	}

	private static double[] Closed(double[] points) => points.Concat(points.Take(2)).ToArray();
}
