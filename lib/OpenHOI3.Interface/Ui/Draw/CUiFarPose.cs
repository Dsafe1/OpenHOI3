namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>How a part of a marker stands between its two views (<see cref="CUiFarView"/>): moved, scaled, narrowed at each side by so much, so clear.</summary>
public readonly record struct CUiFarPose(double Dx, double Dy, double Scale, double NarrowX, double NarrowY, double Alpha);
