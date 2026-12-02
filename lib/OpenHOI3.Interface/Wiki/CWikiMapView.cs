namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The part of the map a picture of it shows, in the province raster's pixels: its corner nearest the map's origin, y
/// counting north as the raster does, and its size.
/// </summary>
public readonly record struct CWikiMapView(int X, int Y, int Width, int Height)
{
	public bool Overlaps(int minX, int minY, int maxX, int maxY) => maxX >= X && minX < X + Width && maxY >= Y && minY < Y + Height;
}
