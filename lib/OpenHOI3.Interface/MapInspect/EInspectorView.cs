namespace OpenHOI3.Interface.MapInspect;

/// <summary>What the map inspector colours the map by (<c>docs/mapinspector.md</c>, section 4), in the order its list has them.</summary>
public enum EInspectorView
{
	/// <summary>The map alone.</summary>
	Plain,

	/// <summary>What the check found.</summary>
	Findings,

	/// <summary>Where the painted terrain is not the history file's, by how far apart the two are for the weather.</summary>
	TerrainsDiffer,

	/// <summary>The terrain each province gets of its paint.</summary>
	PaintedTerrain,

	/// <summary>The terrain each province's history file names.</summary>
	HistoryTerrain,

	/// <summary>terrain.bmp, pixel by pixel.</summary>
	TerrainPixels,

	/// <summary>terrain.bmp in the colours of its own palette, as a paint program shows it.</summary>
	TerrainPalette,

	/// <summary>The provinces as provinces.bmp has them, each in a colour of its own.</summary>
	Provinces,

	/// <summary>rivers.bmp, pixel by pixel, with the borders coloured by what they are to who crosses them.</summary>
	Rivers,

	/// <summary>The base of each province's temperature.</summary>
	Temperature,

	/// <summary>How many degrees a province is off its neighbours.</summary>
	OffNeighbours,

	/// <summary>The temperature each province's climate gives, its terrain left out.</summary>
	Climate,

	/// <summary>climate.bmp, pixel by pixel.</summary>
	ClimatePixels,

	/// <summary>The weather region of an enhanced mod's each province is in.</summary>
	WeatherRegions,

	Continents,

	/// <summary>The provinces of one region.</summary>
	Region,
}
