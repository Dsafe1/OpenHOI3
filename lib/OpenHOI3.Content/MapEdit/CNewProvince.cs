namespace OpenHOI3.Content.MapEdit;

/// <summary>A province split off another, before its files are written (<c>docs/mapshapes.md</c>, section 2).</summary>
/// <param name="Id">Its number: one past the last, or one a merge left without a pixel.</param>
/// <param name="Reused">Whether the number has a row of definition.csv already.</param>
/// <param name="From">The province it was split off, which it takes its place in every list from.</param>
/// <param name="Colour">Its colour in provinces.bmp.</param>
public sealed record CNewProvince(int Id, bool Reused, int From, string Name, (byte Red, byte Green, byte Blue) Colour);
