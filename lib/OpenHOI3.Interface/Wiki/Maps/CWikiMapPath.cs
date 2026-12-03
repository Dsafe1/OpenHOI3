using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>A line through points in order - a unit's road - its shade, and whether it is drawn faint: the part gone by.</summary>
public sealed class CWikiMapPath
{
	public List<CWikiMapPoint> Points { get; } = new();

	public CWikiMapShade Shade { get; init; }

	public bool Faint { get; init; }
}
