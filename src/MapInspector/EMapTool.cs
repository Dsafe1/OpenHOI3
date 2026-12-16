namespace OpenHOI3.MapInspector;

/// <summary>What the left mouse button does on the map while it is edited (<c>docs/mapeditor.md</c>, section 2; <c>docs/mapshapes.md</c>, section 2).</summary>
public enum EMapTool
{
	/// <summary>It chooses a province, as with no editing.</summary>
	Choose,

	/// <summary>It paints terrain.bmp.</summary>
	Terrain,

	/// <summary>It paints climate.bmp.</summary>
	Climate,

	/// <summary>It drags a point of the province chosen.</summary>
	Points,

	/// <summary>It gives pixels to the province chosen, land to land and sea to sea.</summary>
	Borders,

	/// <summary>It gives pixels to the province chosen, sea made land and land sea.</summary>
	Coast,

	/// <summary>It cuts a part off the province chosen, to make it one of its own.</summary>
	Split,

	/// <summary>It chooses a province, to be taken in by one beside it.</summary>
	Merge,
}
