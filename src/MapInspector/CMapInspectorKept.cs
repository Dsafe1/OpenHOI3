using Godot;
using OpenHOI3.Interface.MapInspect;

namespace OpenHOI3.MapInspector;

/// <summary>What a reload of the map inspector keeps: where the map was looked at, and what was chosen in its window.</summary>
/// <param name="Folder">The folder the mod's map is read from and edited in, where another than the mod's own was chosen; else null.</param>
/// <param name="Editing">Whether the map was being edited.</param>
public sealed record CMapInspectorKept(Vector2 Centre, float Zoom, int Province, EInspectorView View, string Region, bool ShowsOld, bool ShowsSilenced, bool Points, bool ListInFront,
	string? Folder = null, bool Editing = false, EMapTool Tool = EMapTool.Choose, byte Terrain = 0, byte Climate = 0, int Brush = 3, bool Hold = true, bool EditInFront = false);
