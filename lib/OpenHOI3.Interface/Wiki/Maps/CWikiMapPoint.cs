using OpenHOI3.Content.Map;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A place on the map, in the province raster's pixels with y counting north, and the province it stands for, 0 for a
/// point of no province. Worked out as the scene is built, so that a renderer needs no map to place it.
/// </summary>
public readonly record struct CWikiMapPoint(int X, int Y, int Province)
{
	/// <summary>A province's point: where its units stand on the game's map (<see cref="CMap.Positions"/>).</summary>
	public static CWikiMapPoint Of(CMap map, int province)
	{
		CMapPosition at = map.Positions[province];
		return new CWikiMapPoint(at.X, at.Y, province);
	}

	public static CWikiMapPoint At(int x, int y) => new(x, y, 0);
}
