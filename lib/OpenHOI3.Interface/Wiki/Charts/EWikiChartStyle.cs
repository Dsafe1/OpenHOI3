namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>How a chart is drawn (<c>docs/mechanics/wiki.md</c>, section 5b). New styles go at the end.</summary>
public enum EWikiChartStyle
{
	/// <summary>A line a series over time, on a value axis from nought: the Wiki's first charts.</summary>
	Lines,

	/// <summary>
	/// Two series as bars about a middle line - the first up, the second down, a bar a span of <c>BinDays</c> days - and
	/// under them, on a panel of its own, the first's running total less the second's: a cricket score's Manhattan and worm.
	/// </summary>
	Bars,

	/// <summary>
	/// One square a day, a row a month and a block a year, each square shaded by the bin of <c>Bins</c> its value falls in;
	/// a square links to its day's page.
	/// </summary>
	Calendar,

	/// <summary>The series stacked about a middle line, each its own colour, smoothed between its points: a streamgraph.</summary>
	Stream,

	/// <summary>
	/// A polar chart a year, a wedge a month whose area is its value, the series stacked out from the middle: Nightingale's
	/// rose. The points are months.
	/// </summary>
	Rose,

	/// <summary>Columns of nodes, and bands between them as wide as their values: a Sankey diagram.</summary>
	Flow,

	/// <summary>
	/// An order of battle as a tree of boxes, top down, after Niehorster's charts (<see cref="CWikiTreeLayout"/>): laid out
	/// at its own width, wider than the page where it must be, its headquarters opened and shut.
	/// </summary>
	Tree,
}
