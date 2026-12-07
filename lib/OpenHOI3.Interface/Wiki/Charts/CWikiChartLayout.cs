using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A chart laid out as shapes (<c>wiki.md</c>, section 5b), once for both renderers: the window paints the shapes on its
/// draw list and answers the mouse with their tips and links, the saved page writes them as SVG. A chart is laid out at
/// a width in its own units - the saved page's 760, the window's width over its text scale - and its height follows from
/// its style. Nothing here measures text: a label is placed by its anchor, and room for it is judged by an estimate of
/// its width.
/// </summary>
public static class CWikiChartLayout
{
	/// <summary>The plot's margins: the value labels at the left, the time labels under it.</summary>
	public const double Left = 64, Right = 16, Top = 18, Bottom = 28;

	/// <summary>A line's height of the charts' text, and an estimate of a character's width, in the chart's units.</summary>
	public const double TextHeight = 14, CharWidth = 6.4;

	/// <summary>The width a chart is laid out at where nothing else decides: the saved page's.</summary>
	public const double PageWidth = 760;

	public static CWikiChartDrawing Lay(CWikiChart chart, double width, CWikiWords w)
	{
		CWikiChartDrawing d = chart.Style switch
		{
			EWikiChartStyle.Bars => CWikiBarLayout.Lay(chart, width, w),
			EWikiChartStyle.Calendar => CWikiCalendarLayout.Lay(chart, width, w),
			EWikiChartStyle.Stream => CWikiStreamLayout.Lay(chart, width, w),
			EWikiChartStyle.Rose => CWikiRoseLayout.Lay(chart, width, w),
			EWikiChartStyle.Flow => CWikiFlowLayout.Lay(chart, width, w),
			EWikiChartStyle.Tree => CWikiTreeLayout.Lay(chart, w),
			_ => LayLines(chart, width, w),
		};
		d.Shapes.AddRange(d.Over);
		d.Over.Clear();
		return d;
	}

	/// <summary>Whether a chart has anything to draw: two points for a time chart, a point for a calendar or a rose, a band for a flow, a top for a tree.</summary>
	public static bool Drawable(CWikiChart chart) => chart.Style switch
	{
		EWikiChartStyle.Calendar or EWikiChartStyle.Rose => chart.Points.Count > 0,
		EWikiChartStyle.Flow => chart.Flows.Any(f => f.Value > 0),
		EWikiChartStyle.Tree => chart.Tree is not null,
		_ => chart.Points.Count >= 2,
	};

	/// <summary>A rough width of a text in the chart's units, to judge whether it has room.</summary>
	public static double Wide(string text) => text.Length * CharWidth;

	/// <summary>
	/// A round step for an axis to a largest value, as <see cref="CWikiChart.ValueAxis"/> chooses one: 1, 2, 2.5 or 5 of a
	/// power of ten, whole, five or fewer to the value.
	/// </summary>
	public static (double Step, double Top) Axis(long most)
	{
		most = Math.Max(1, most);
		double magnitude = Math.Max(1, Math.Pow(10, Math.Floor(Math.Log10(most / 4.0))));
		double step = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * magnitude).Where(s => s % 1 == 0).First(s => most / s <= 5);
		return (step, Math.Ceiling(most / step) * step);
	}

	/// <summary>A month's name as an axis writes it: its first three letters, or whole where it has fewer.</summary>
	public static string ShortMonth(CWikiWords w, int month) => w.Month(month) is { Length: > 3 } named ? named[..3] : w.Month(month);

	/// <summary>
	/// The time axis under a plot: a tick every month, every two, three or six, or every year, as many as the width takes,
	/// each with its gridline up the plot; a month by its short name and the year where it changes, or the year alone.
	/// </summary>
	public static void TimeAxis(CWikiChartDrawing d, CWikiWords w, int x0, int x1, Func<int, double> x, double plotLeft, double plotRight,
		IReadOnlyList<(double Top, double Bottom)> panels, double labelsAt)
	{
		double months = (x1 - x0) / 30.44;
		int room = Math.Max(1, (int)((plotRight - plotLeft) / 70));
		int every = new[] { 1, 2, 3, 6, 12, 24 }.FirstOrDefault(n => months / n <= room, 48);
		CDate first = CDate.FromDayNumber(x0);
		int lastYear = -1;
		for (int m = first.Year * 12 + first.Month - 1; ; m++)
		{
			var tick = new CDate(m / 12, m % 12 + 1, 1);
			if (tick.DayNumber > x1)
			{
				break;
			}
			if (tick.DayNumber < x0 || m % every != 0)
			{
				continue;
			}
			string month = ShortMonth(w, tick.Month);
			string text = every >= 12 ? tick.Year.ToString() : lastYear != tick.Year ? $"{month} {tick.Year}" : month;
			lastYear = tick.Year;
			double at = x(tick.DayNumber);
			foreach ((double top, double bottom) in panels)
			{
				d.Line(EWikiInk.Grid, 1, at, top, at, bottom);
			}
			d.Text(at, labelsAt, text, EWikiInk.Axis, EWikiAnchor.Middle);
		}
	}

	/// <summary>The value axis's gridlines and labels over a plot, from nought to its top.</summary>
	public static void ValueGrid(CWikiChartDrawing d, double step, double top, Func<double, double> y, double plotLeft, double plotRight)
	{
		for (double v = 0; v <= top + 1e-9; v += step)
		{
			d.Line(EWikiInk.Grid, 1, plotLeft, y(v), plotRight, y(v));
			d.Text(plotLeft - 8, y(v) + 4, CWikiChart.AxisLabel(v), EWikiInk.Axis, EWikiAnchor.End);
		}
	}

	/// <summary>
	/// The spans shaded behind a plot, each with a darker rail along its foot that answers the mouse: a battle's days, so
	/// that a dip in a line has its cause beside it.
	/// </summary>
	public static void Spans(CWikiChartDrawing d, IEnumerable<CWikiChartSpan> spans, Func<int, double> x, int x0, int x1, double top, double bottom)
	{
		const double Rail = 5;
		foreach (CWikiChartSpan span in spans)
		{
			if (span.To < x0 || span.From > x1)
			{
				continue;
			}
			double a = x(Math.Max(x0, span.From)), b = Math.Max(a + 1.5, x(Math.Min(x1, span.To + 1)));
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(a, top, b - a, bottom - top), Ink = EWikiInk.Shade });
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(a, bottom - Rail, b - a, Rail), Ink = EWikiInk.Shade, Alpha = 2.5,
				Tip = span.Tip, Link = span.Link });
		}
	}

	/// <summary>
	/// The days marked on a plot: a dashed line down it and a symbol above it, its short label beside the symbol where it
	/// runs into neither the label before nor another symbol; the symbol and the line answer the mouse.
	/// </summary>
	public static void Marks(CWikiChartDrawing d, IEnumerable<CWikiChartMark> marks, Func<int, double> x, int x0, int x1, double symbolAt,
		double top, double bottom, double plotRight)
	{
		var shown = marks.Where(m => m.Day >= x0 && m.Day <= x1).OrderBy(m => m.Day).ToList();
		var places = shown.Select(m => x(m.Day)).ToList();
		double free = double.MinValue;
		for (int i = 0; i < shown.Count; i++)
		{
			CWikiChartMark mark = shown[i];
			double at = places[i], end = at + 8 + Wide(mark.Label);
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = new[] { at, top, at, bottom }, Ink = EWikiInk.Base, Alpha = 0.45, Dashed = true });
			Symbol(d, mark.Symbol, at, symbolAt);
			bool clear = places.Where((p, j) => j != i).All(p => p < at - 6 || p > end + 6);
			if (mark.Label.Length > 0 && at - 6 > free && end < plotRight && clear)
			{
				d.Text(at + 7, symbolAt + 4, mark.Label, EWikiInk.Axis);
				free = end + 6;
			}
			else
			{
				free = Math.Max(free, at + 6);
			}
			// Over everything else that answers the mouse, a point's column too: added as the chart is finished.
			d.Over.Add(new CWikiShape { Kind = EWikiShapeKind.Hit, Points = new[] { at - 5, symbolAt - 6, at + 5, symbolAt - 6, at + 5, bottom, at - 5, bottom }, Tip = mark.Tip, Link = mark.Link });
		}
	}

	/// <summary>A mark's symbol, some ten units across, centred at a point.</summary>
	public static void Symbol(CWikiChartDrawing d, EWikiMarkSymbol symbol, double x, double y)
	{
		double[] points = symbol switch
		{
			EWikiMarkSymbol.Pocket => new[] { x - 5, y - 4, x + 5, y - 4, x, y + 4 },
			EWikiMarkSymbol.War => new[] { x - 4, y - 4, x + 4, y - 4, x + 4, y + 4, x - 4, y + 4 },
			EWikiMarkSymbol.Crossover => new[] { x, y - 5, x + 5, y, x, y + 5, x - 5, y },
			_ => Ring(x, y, 4.5, 12),
		};
		d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Polygon, Points = points, Ink = EWikiInk.Ink });
	}

	/// <summary>A circle as a polygon of so many sides.</summary>
	public static double[] Ring(double x, double y, double radius, int sides)
	{
		var points = new double[sides * 2];
		for (int i = 0; i < sides; i++)
		{
			double a = 2 * Math.PI * i / sides;
			points[2 * i] = x + radius * Math.Cos(a);
			points[2 * i + 1] = y + radius * Math.Sin(a);
		}
		return points;
	}

	/// <summary>
	/// A point's words on hover where its page gave none: its date, then each line's name and value - a chart of one line
	/// its unit's.
	/// </summary>
	public static string DefaultTip(CWikiChart chart, int point, CWikiWords w)
	{
		if (point < chart.Tips.Count && chart.Tips[point] is { } given)
		{
			return given;
		}
		(int day, long[] values) = chart.Points[point];
		var lines = new List<string> { w.Date(CDate.FromDayNumber(day)) };
		for (int i = 0; i < chart.Lines.Count; i++)
		{
			string label = chart.Lines.Count == 1 ? chart.Unit : chart.Lines[i].Label;
			lines.Add($"{label}: {CWikiWords.Figure(i < values.Length ? values[i] : 0)}");
		}
		return string.Join("\n", lines);
	}

	/// <summary>
	/// The Wiki's first chart, a line a series: its value axis with gridlines on round steps, its time axis by months or
	/// years as its span suits, the lines' names at the top right, its unit at the top left; shaded spans and marked days
	/// where it has them; and a column a point that answers the mouse with the point's figures.
	/// </summary>
	private static CWikiChartDrawing LayLines(CWikiChart chart, double width, CWikiWords w)
	{
		bool marked = chart.Marks.Count > 0;
		double plotRight = width - Right;
		// Over the plot, a line of its own: the unit at the left, and the lines' names at the right, each after a stroke of
		// its colour - on a second line where the two would meet.
		var legend = chart.Lines.Count > 1 ? chart.Lines.Select(l => 22 + Wide(l.Label)).ToList() : new List<double>();
		double legendWidth = legend.Sum() + 12 * Math.Max(0, legend.Count - 1);
		bool twoRows = legend.Count > 0 && plotRight - legendWidth < Left + Wide(chart.Unit) + 24;
		double header = twoRows ? 34 : 20;
		double top = header + 6 + (marked ? 16 : 0), height = top + 190, bottom = height - Bottom;
		var d = new CWikiChartDrawing(width, height);
		int x0 = chart.Points[0].Day, x1 = chart.Points[^1].Day;
		(double step, double most) = chart.ValueAxis();
		double X(int day) => Left + (plotRight - Left) * (day - x0) / Math.Max(1, x1 - x0);
		double Y(double v) => top + (bottom - top) * (1 - v / most);
		Spans(d, chart.Spans, X, x0, x1, top, bottom);
		ValueGrid(d, step, most, Y, Left, plotRight);
		TimeAxis(d, w, x0, x1, X, Left, plotRight, new[] { (top, bottom) }, bottom + 18);
		d.Line(EWikiInk.Base, 1, Left, bottom, plotRight, bottom);
		if (marked)
		{
			Marks(d, chart.Marks, X, x0, x1, top - 12, top, bottom, plotRight);
		}
		for (int line = 0; line < chart.Lines.Count; line++)
		{
			var points = new double[chart.Points.Count * 2];
			for (int i = 0; i < chart.Points.Count; i++)
			{
				long[] values = chart.Points[i].Values;
				points[2 * i] = X(chart.Points[i].Day);
				points[2 * i + 1] = Y(line < values.Length ? values[line] : 0);
			}
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = points, Ink = Ink(chart, line), Colour = Colour(chart, line), Stroke = 2.5 });
		}
		d.Text(Left, 12, chart.Unit, EWikiInk.Ink);
		double at = plotRight - legendWidth, legendY = twoRows ? 26 : 12;
		for (int line = 0; line < legend.Count; line++)
		{
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Line, Points = new[] { at, legendY - 4, at + 16, legendY - 4 }, Ink = Ink(chart, line), Colour = Colour(chart, line), Stroke = 2.5 });
			d.Text(at + 22, legendY, chart.Lines[line].Label, EWikiInk.Axis);
			at += legend[line] + 12;
		}
		// The lines' own figures may rise into the header's gap under its words, not into a marked day's symbols.
		if (chart.Labelled)
		{
			PointLabels(d, chart, X, Y, marked ? top - 2 : legendY + 5, bottom, plotRight);
		}
		// A column a point, from halfway to the one before to halfway to the next, answering with the point's figures.
		for (int i = 0; i < chart.Points.Count; i++)
		{
			double a = i == 0 ? Left : (X(chart.Points[i - 1].Day) + X(chart.Points[i].Day)) / 2;
			double b = i == chart.Points.Count - 1 ? plotRight : (X(chart.Points[i].Day) + X(chart.Points[i + 1].Day)) / 2;
			d.Hit(CWikiShape.Corners(a, top, b - a, bottom - top - 6), DefaultTip(chart, i, w));
		}
		return d;
	}

	/// <summary>
	/// A <see cref="CWikiChart.Labelled"/> chart's figures: on each line, its highest point and its last, a nought left
	/// unlabelled, a dot in the line's colour and the exact figure over it - under it where it would rise above
	/// <paramref name="ceiling"/> or meet one placed before - kept inside the plot's width; one that has room neither way is
	/// left to the point's hover. The higher points are placed first, so that of two close together the higher has its
	/// figure over it and the lower under it, never the lower's figure over the higher's dot.
	/// </summary>
	private static void PointLabels(CWikiChartDrawing d, CWikiChart chart, Func<int, double> x, Func<double, double> y, double ceiling, double bottom, double plotRight)
	{
		var placed = new List<(double Left, double Top, double Right, double Bottom)>();
		bool Free((double Left, double Top, double Right, double Bottom) box) => box.Top >= ceiling && box.Bottom <= bottom
			&& placed.All(p => box.Right + 4 < p.Left || box.Left - 4 > p.Right || box.Bottom < p.Top || box.Top > p.Bottom);
		var labelled = new List<(int Line, int Point, long Value)>();
		for (int line = 0; line < chart.Lines.Count; line++)
		{
			long Value(int i) => line < chart.Points[i].Values.Length ? chart.Points[i].Values[line] : 0;
			int peak = 0;
			for (int i = 1; i < chart.Points.Count; i++)
			{
				if (Value(i) > Value(peak))
				{
					peak = i;
				}
			}
			// A highest reached again at the end is the last's figure: labelled once, at the last - a running total's line.
			if (Value(peak) == Value(chart.Points.Count - 1))
			{
				peak = chart.Points.Count - 1;
			}
			labelled.AddRange(new[] { peak, chart.Points.Count - 1 }.Distinct().Where(i => Value(i) > 0).Select(i => (line, i, Value(i))));
		}
		foreach ((int line, int i, long value) in labelled.OrderByDescending(l => l.Value).ThenBy(l => l.Line))
		{
			double px = x(chart.Points[i].Day), py = y(value);
			string text = CWikiWords.Figure(value);
			double wide = Wide(text), left = Math.Clamp(px - wide / 2, Left, plotRight - wide);
			// Its baseline over the dot, else under it: the box from a line's height above the baseline to a little under.
			var above = (left, py - 7 - TextHeight + 3, left + wide, py - 4);
			var below = (left, py + 5, left + wide, py + 8 + TextHeight - 3);
			(double Left, double Top, double Right, double Bottom)? box = Free(above) ? above : Free(below) ? below : null;
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Polygon, Points = Ring(px, py, 3.2, 10), Ink = Ink(chart, line), Colour = Colour(chart, line) });
			if (box is { } b)
			{
				placed.Add(b);
				d.Text(left, b.Bottom - 1, text, Ink(chart, line), EWikiAnchor.Start, Colour(chart, line));
			}
		}
	}

	/// <summary>A line's ink: a colour of its own where it has one, else its side's.</summary>
	public static EWikiInk Ink(CWikiChart chart, int line) => chart.LineRgb.ContainsKey(line) ? EWikiInk.Rgb : EWikiInk.Side;

	public static int Colour(CWikiChart chart, int line) => chart.LineRgb.TryGetValue(line, out int rgb) ? rgb : line < chart.Lines.Count ? chart.Lines[line].Colour : line;
}
