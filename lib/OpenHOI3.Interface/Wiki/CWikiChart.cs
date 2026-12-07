using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;

namespace OpenHOI3.Interface.Wiki;

/// <summary>A chart on a page: what its values are, its lines' labels and colours (0 a side's, 1 the other's), and its points by date.</summary>
public sealed class CWikiChart
{
	public string Unit { get; init; } = "";

	public List<(string Label, int Colour)> Lines { get; } = new();

	/// <summary>Each point: its date, a day number, and a value for each line.</summary>
	public List<(int Day, long[] Values)> Points { get; } = new();

	/// <summary>
	/// The value axis, as the window and a saved page both draw it: gridlines on a round step - 1, 2, 2.5 or 5 of a power
	/// of ten, and always a whole one, the values being whole counts: never below 1, and 2.5 only from 25 - five or fewer
	/// of them to the largest value, and the top the first gridline at or above it.
	/// </summary>
	public (double Step, double Top) ValueAxis()
	{
		long most = Math.Max(1, Points.Count == 0 ? 0 : Points.Max(p => p.Values.DefaultIfEmpty(0).Max()));
		double magnitude = Math.Max(1, Math.Pow(10, Math.Floor(Math.Log10(most / 4.0))));
		double step = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * magnitude).Where(s => s % 1 == 0).First(s => most / s <= 5);
		return (step, Math.Ceiling(most / step) * step);
	}

	/// <summary>
	/// A gridline's label: thousands as <c>k</c> from ten thousand, millions as <c>M</c>, and the places a step of 2.5 or
	/// a half needs kept, so 2.5, 7.5 and 12.5 are not labelled 3, 8 and 13.
	/// </summary>
	public static string AxisLabel(double value)
	{
		CultureInfo c = CultureInfo.InvariantCulture;
		return value >= 1e6 ? (value / 1e6).ToString("0.##", c) + "M"
			: value >= 1e4 ? (value / 1e3).ToString("0.#", c) + "k"
			: value.ToString("0.##", c);
	}

	/// <summary>How it is drawn (<c>wiki.md</c>, section 5b): lines, unless a page asks for another style.</summary>
	public EWikiChartStyle Style { get; init; }

	/// <summary>
	/// What each point says on hover, by its place in <see cref="Points"/>, every figure in it exact; where a page gives none,
	/// the point's date and each line's value.
	/// </summary>
	public List<string?> Tips { get; } = new();

	/// <summary>
	/// A line chart whose lines carry their own figures: each line's highest point and its last marked with a dot and the
	/// figure, exact, where it has room - a war's casualties by month.
	/// </summary>
	public bool Labelled { get; init; }

	/// <summary>The days each bar of a bar chart spans, from its point's day.</summary>
	public int BinDays { get; init; } = 1;

	/// <summary>A bar chart's lower panel: what its running total is, its unit's words.</summary>
	public string NetUnit { get; init; } = "";

	/// <summary>Spans of days shaded behind a time chart's lines: battles.</summary>
	public List<CWikiChartSpan> Spans { get; } = new();

	/// <summary>Days marked on a time chart: pockets, surrenders.</summary>
	public List<CWikiChartMark> Marks { get; } = new();

	/// <summary>
	/// A calendar's printed rule: each step's least value and its words in the legend, the first step's nothing, at most
	/// five; a day takes the last step whose least value it reaches.
	/// </summary>
	public List<(long From, string Label)> Bins { get; } = new();

	/// <summary>A line's colour of its own, <c>0xRRGGBB</c>, by its place in <see cref="Lines"/>: a country's.</summary>
	public Dictionary<int, int> LineRgb { get; } = new();

	/// <summary>A flow chart's nodes, and its bands between them.</summary>
	public List<CWikiChartNode> Nodes { get; } = new();

	public List<CWikiChartFlow> Flows { get; } = new();

	/// <summary>A tree's top box, with everything under it (<see cref="EWikiChartStyle.Tree"/>).</summary>
	public CWikiTreeNode? Tree { get; init; }
}
