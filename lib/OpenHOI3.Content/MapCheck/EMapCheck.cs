namespace OpenHOI3.Content.MapCheck;

/// <summary>The kinds of thing the map check looks for (<c>docs/mapinspector.md</c>, section 5), in the order they are listed.</summary>
public enum EMapCheck
{
	/// <summary>The painted terrain makes the province much colder or warmer than its neighbours, where its history's would not.</summary>
	PaintedTemperature,

	/// <summary>Its history names a terrain that terrain.txt does not declare.</summary>
	UnknownTerrain,

	/// <summary>A building's picture stands far from the province.</summary>
	BuildingFarAway,

	/// <summary>Its units stand outside it.</summary>
	UnitsOutside,

	/// <summary>Its name is written from a point outside it, which its terrain is counted around.</summary>
	NameOutside,

	/// <summary>A few pixels of it lie apart from the rest.</summary>
	StrayPixels,

	/// <summary>No pixel of the map is its.</summary>
	NoPixels,

	/// <summary>Land that no region lists.</summary>
	NoRegion,

	/// <summary>Land that no continent lists.</summary>
	NoContinent,

	/// <summary>Land with no history file the game reads.</summary>
	NoHistory,

	/// <summary>More than one history file, all of which the game reads.</summary>
	SeveralHistories,

	/// <summary>A sea province painted as land.</summary>
	SeaPaintedAsLand,

	/// <summary>Land painted as water, or water as land: the two pictures' coasts apart.</summary>
	CoastDiffers,

	/// <summary>A port that stands on land, and so opens onto no sea.</summary>
	PortOnLand,

	/// <summary>A river painted so that it is not drawn, or not joined, or never ends.</summary>
	RiverPaint,

	/// <summary>Units that stand on a river, so that every way out of the province is a crossing.</summary>
	UnitsOnRiver,

	/// <summary>A border that is a crossing one way and none the other.</summary>
	RiverOneWay,

	/// <summary>A border that is a crossing with no river anywhere on it.</summary>
	RiverElsewhere,

	/// <summary>A river all along a border that is no crossing.</summary>
	RiverUncounted,

	/// <summary>What the map's loader said of the files themselves.</summary>
	MapFiles,
}
