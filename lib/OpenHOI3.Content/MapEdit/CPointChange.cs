using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>A point of a province moved.</summary>
/// <param name="Nth">Which of its buildings, for a building; nought otherwise.</param>
/// <param name="WasGiven">Whether positions.txt gave it before; where not, undoing takes it out again.</param>
public sealed record CPointChange(string Title, int Province, EMapPoint Kind, int Nth, (double X, double Y) Was, bool WasGiven,
	(double X, double Y) Now) : CMapChange(Title);
