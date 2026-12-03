namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// Words written on the map - "3,137,624" over a side's land: centred on a point, the height of a capital letter in map
/// pixels (0 the window's text) and the angle it is turned through, in degrees counter-clockwise, 0 level. A renderer that
/// cannot turn text writes it level.
/// </summary>
public sealed class CWikiMapLabel
{
	public CWikiMapPoint At { get; init; }

	public string Text { get; init; } = "";

	public int Height { get; init; }

	public int Angle { get; init; }
}
