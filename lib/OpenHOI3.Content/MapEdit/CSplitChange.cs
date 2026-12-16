using System.Collections.Generic;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>A province split off another.</summary>
/// <param name="Pixels">The places that become the new one's.</param>
/// <param name="Name">Where its name is written.</param>
/// <param name="Buildings">Where its buildings would stand.</param>
/// <param name="Moved">The old one's points that lay in the new part, brought back.</param>
public sealed record CSplitChange(string Title, CNewProvince Province, IReadOnlyList<int> Pixels, (int X, int Y) Name, IReadOnlyList<CBuildingPosition> Buildings,
	IReadOnlyList<(EMapPoint Kind, int Nth, (double X, double Y) Was, (double X, double Y) Now)> Moved) : CMapChange(Title);
