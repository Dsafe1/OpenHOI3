namespace OpenHOI3.Content.MapCheck;

/// <summary>Something painted wrongly in rivers.bmp.</summary>
/// <param name="At">Where, <c>y * width + x</c>.</param>
public readonly record struct CRiverFault(ERiverFault Kind, int At, int Pixels = 1);
