namespace OpenHOI3.Interface.Map;

/// <summary>The colours' part of the map's distance fields as it once stood (<see cref="CMapDistanceFields.KeepColours"/>), its squares shared with the fields' own where they are the same.</summary>
public sealed record CMapKeptColours(CMapTiles Distances, byte[] Classes, uint[]? Colours);
