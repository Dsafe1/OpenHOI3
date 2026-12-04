using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A calendar (<see cref="EWikiChartStyle.Calendar"/>), as a contributions calendar is drawn: a band a year, one under
/// another, a column a week from the year's first day and a square a day down it - the game's years having no weekdays,
/// a week is seven days from 1 January - the months named over the columns they begin in; a span of a year or less one
/// band from its own first day, named for its year or years ("1939–40"). Each square is shaded by the
/// step of the chart's printed rule (<see cref="CWikiChart.Bins"/>) its day's value reaches, says its point's words on
/// hover and opens its day's page on a click. A day outside the chart's points is left blank. Under the bands, the rule's
/// steps as a legend.
/// </summary>
public static class CWikiCalendarLayout
{
	public static CWikiChartDrawing Lay(CWikiChart chart, double width, CWikiWords w)
	{
		const double Label = 52, Header = 16, Between = 10, LegendHeight = 26;
		var days = new Dictionary<int, int>();
		for (int i = 0; i < chart.Points.Count; i++)
		{
			days[chart.Points[i].Day] = i;
		}
		int firstDay = chart.Points.Min(p => p.Day), lastDay = chart.Points.Max(p => p.Day);
		int firstYear = CDate.FromDayNumber(firstDay).Year, lastYear = CDate.FromDayNumber(lastDay).Year;
		const int Weeks = (CDate.DaysPerYear + 6) / 7;
		double cell = Math.Min(15, (width - Label - 4) / Weeks), band = Header + 7 * cell;
		var d = new CWikiChartDrawing(width, 0);
		double top = 0;
		// One band from a first day to a last: a column a week from the first, the months named over the columns they
		// begin in where they leave room for the name before.
		void Band(string label, int start, int end)
		{
			double gridTop = top + Header, free = double.MinValue;
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Text, Points = new[] { 0.0, gridTop + 12 }, Text = label, Ink = EWikiInk.Ink, Bold = true });
			for (var month = new CDate(CDate.FromDayNumber(start).Year, CDate.FromDayNumber(start).Month, 1); month.DayNumber <= end; month = month.AddMonths(1))
			{
				double x = Label + Math.Max(0, month.DayNumber - start) / 7 * cell;
				string name = CWikiChartLayout.ShortMonth(w, month.Month);
				if (x >= free)
				{
					d.Text(x, top + 12, name, EWikiInk.Axis);
					free = x + CWikiChartLayout.Wide(name) + 4;
				}
			}
			for (int day = start; day <= end; day++)
			{
				if (!days.TryGetValue(day, out int point))
				{
					continue;
				}
				double x = Label + (day - start) / 7 * cell, y = gridTop + (day - start) % 7 * cell, gap = cell >= 10 ? 2 : 1;
				d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(x + gap / 2, y + gap / 2, cell - gap, cell - gap),
					Ink = EWikiInk.Level, Colour = Step(chart, chart.Points[point].Values.ElementAtOrDefault(0)),
					Tip = CWikiChartLayout.DefaultTip(chart, point, w), Link = CWikiDayPage.AddressOf(day) });
			}
			top += band + Between;
		}
		// A span of a year or less is one band from its first day; a longer one a band a year, from 1 January.
		if (lastDay - firstDay < CDate.DaysPerYear)
		{
			Band(firstYear == lastYear ? firstYear.ToString() : $"{firstYear}–{lastYear % 100:00}", firstDay, lastDay);
		}
		else
		{
			for (int year = firstYear; year <= lastYear; year++)
			{
				Band(year.ToString(), new CDate(year, 1, 1).DayNumber, new CDate(year, 12, 31).DayNumber);
			}
		}
		// The rule, step by step: a square of each and its words.
		double at = Label;
		double size = Math.Max(9, cell - 2);
		for (int step = 0; step < chart.Bins.Count; step++)
		{
			d.Shapes.Add(new CWikiShape { Kind = EWikiShapeKind.Rect, Points = CWikiShape.Box(at, top + 4, size, size), Ink = EWikiInk.Level, Colour = Level(chart, step) });
			d.Text(at + size + 5, top + 4 + size - 1, chart.Bins[step].Label, EWikiInk.Axis);
			at += size + 5 + CWikiChartLayout.Wide(chart.Bins[step].Label) + 16;
		}
		d.Height = top + LegendHeight;
		return d;
	}

	/// <summary>The shade of the printed rule's step a value reaches: the last step whose least value it is at or above.</summary>
	public static int Step(CWikiChart chart, long value)
	{
		int step = 0;
		for (int i = 0; i < chart.Bins.Count; i++)
		{
			if (value >= chart.Bins[i].From)
			{
				step = i;
			}
		}
		return Level(chart, step);
	}

	/// <summary>A step's shade, nought to four: the steps spread over the scale, the first always nought.</summary>
	private static int Level(CWikiChart chart, int step) => chart.Bins.Count <= 1 ? 0 : (int)Math.Round(4.0 * step / (chart.Bins.Count - 1));
}
