namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>A band of a flow chart: from a node to a node of a later column, by their places in the chart's nodes, its value, and what it is on hover.</summary>
public sealed record CWikiChartFlow(int From, int To, long Value, string Tip);
