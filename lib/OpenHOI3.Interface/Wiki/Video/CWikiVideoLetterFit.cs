namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// Where a line of letters fits in an army's land (<see cref="CWikiVideoLetterFitter"/>): its middle in cells, its angle in
/// degrees turned counter-clockwise from level, and its capitals' height in cells.
/// </summary>
public sealed record CWikiVideoLetterFit(double X, double Y, double Angle, double Height);
