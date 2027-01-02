namespace OpenHOI3.Content.MapCheck;

/// <summary>A border that counts as something else for who crosses it since a change.</summary>
/// <param name="WasOf">The name of the kind of river it was, where the mod declares kinds; null for none.</param>
public readonly record struct CCrossingChange(int Low, int High, ERiverBorder Was, ERiverBorder Now, string? WasOf = null, string? NowOf = null);
