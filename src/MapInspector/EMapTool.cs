namespace OpenHOI3.MapInspector;

/// <summary>What the left mouse button does on the map while it is edited (<c>docs/mapeditor.md</c>, section 2).</summary>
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
}
