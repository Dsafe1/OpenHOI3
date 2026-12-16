namespace OpenHOI3.Content.MapEdit;

/// <summary>A painted picture of the map's the editor paints on.</summary>
public enum EMapPicture
{
	/// <summary><c>terrain.bmp</c>: each pixel a number terrain.txt gives a terrain and a look.</summary>
	Terrain,

	/// <summary><c>climate.bmp</c>: each pixel a number the temperature is worked out of.</summary>
	Climate,

	/// <summary><c>rivers.bmp</c>: each pixel no river, a source, a junction or a river of a width.</summary>
	Rivers,
}
