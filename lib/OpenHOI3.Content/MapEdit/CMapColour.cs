using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.MapEdit;

/// <summary>One palette number of terrain.bmp: what the overview of the colours has in a row (<c>docs/mapeditor.md</c>, section 4).</summary>
/// <param name="Entry">What terrain.txt calls its entry, empty where it has none.</param>
/// <param name="Line">The entry's line.</param>
/// <param name="Terrain">The terrain it stands for, or null for none.</param>
/// <param name="Priority">Which picture of the texture sheet it is drawn with, counted along the sheet's rows; -1 where the entry says none.</param>
/// <param name="Shown">The colour a paint program shows it in.</param>
/// <param name="Pixels">How many pixels are painted with it.</param>
public sealed record CMapColour(byte Index, string Entry, int Line, CTerrain? Terrain, int Priority, (byte Red, byte Green, byte Blue) Shown, int Pixels)
{
	/// <summary>Whether it may be given another terrain with nothing on the map changed: land, drawn with a picture, and painted nowhere.</summary>
	public bool IsSpare => Pixels == 0 && Terrain is { IsWater: false } && Priority >= 0;
}
