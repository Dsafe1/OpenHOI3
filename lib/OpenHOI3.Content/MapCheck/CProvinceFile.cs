using System.Collections.Generic;

namespace OpenHOI3.Content.MapCheck;

/// <summary>What a province's history file says of it at the start, each with its line, 0 where it says nothing.</summary>
/// <param name="Path">The file, whole.</param>
/// <param name="Relative">The file below the game's folder: <c>history/provinces/...</c>.</param>
/// <param name="Others">The other files of the same province, below the game's folder, which the game reads too.</param>
public sealed record CProvinceFile(string Path, string Relative, string? Terrain, int TerrainLine, string? Owner, int OwnerLine,
	string? Controller, int ControllerLine, IReadOnlyList<string> Others)
{
	/// <summary>The file's name without its folder and its extension: <c>2046 - Malkowicze</c>.</summary>
	public string Title => System.IO.Path.GetFileNameWithoutExtension(Relative);
}
