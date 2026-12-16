namespace OpenHOI3.Content.MapCheck;

/// <summary>A border that counts as something else for who crosses it since a change.</summary>
public readonly record struct CCrossingChange(int Low, int High, ERiverBorder Was, ERiverBorder Now);
