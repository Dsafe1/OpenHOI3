namespace OpenHOI3.Content.MapCheck;

/// <summary>A line of a province's sheet: what it is, its value, and where in the files that is said.</summary>
/// <param name="Goes">A province the line speaks of, which a click on it goes to; 0 for none.</param>
/// <param name="Amiss">Whether the line tells of something to look at.</param>
public sealed record CSheetRow(string Label, string Value, CFilePlace? Place = null, int Goes = 0, bool Amiss = false);
