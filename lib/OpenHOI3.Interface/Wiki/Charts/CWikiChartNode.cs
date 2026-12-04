namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>A node of a flow chart: its label, its column from the left, and its colour - a side's, by the charts' palette.</summary>
public sealed record CWikiChartNode(string Label, int Column, int Colour, string? Tip = null, CWikiAddress? Link = null);
