namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A unit's counter, or a mark, at a place: the unit type whose counter sprite it draws, as the game's map chooses one
/// (<c>CCounterText.TypeKey</c>; empty for a plain mark), its shade - its side's - and the words under it, a strength or a
/// name, already written. Markers at one place are drawn stacked, in their order, the first at the bottom.
/// </summary>
public sealed class CWikiMapMarker
{
	public CWikiMapPoint At { get; init; }

	public string Type { get; init; } = "";

	public CWikiMapShade Shade { get; init; }

	public string Label { get; init; } = "";
}
