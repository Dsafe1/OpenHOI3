namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A day marked on a time chart: a thin line down the chart and a symbol at its top - a pocket's forming, a country's
/// surrender - with a short label where there is room, what it is on hover, and the page it links to.
/// </summary>
public sealed record CWikiChartMark(int Day, EWikiMarkSymbol Symbol, string Label, string Tip, CWikiAddress? Link = null);
