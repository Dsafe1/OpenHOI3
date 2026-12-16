namespace OpenHOI3.Content.MapEdit;

/// <summary>A pixel of the map given from one province to another.</summary>
/// <param name="At">Its place, <c>y * width + x</c>, y counting north.</param>
public readonly record struct CGivenPixel(int At, int Was, int Now);
