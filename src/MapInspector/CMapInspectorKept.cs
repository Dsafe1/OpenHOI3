using Godot;
using OpenHOI3.Interface.MapInspect;

namespace OpenHOI3.MapInspector;

/// <summary>What a reload of the map inspector keeps: where the map was looked at, and what was chosen in its window.</summary>
public sealed record CMapInspectorKept(Vector2 Centre, float Zoom, int Province, EInspectorView View, string Region, bool ShowsOld, bool ShowsSilenced, bool Points, bool ListInFront);
