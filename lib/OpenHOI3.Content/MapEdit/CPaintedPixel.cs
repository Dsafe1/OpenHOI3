namespace OpenHOI3.Content.MapEdit;

/// <summary>One pixel painted over.</summary>
/// <param name="At">Its place, <c>y * width + x</c>, y counting north.</param>
public readonly record struct CPaintedPixel(int At, byte Was, byte Now);
