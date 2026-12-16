using System.Collections.Generic;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Content.MapEdit;

/// <summary>The rows adjacencies.csv has for two provinces, others put in their place.</summary>
public sealed record CWayChange(string Title, int A, int B, IReadOnlyList<CExplicitAdjacency> Was, IReadOnlyList<CExplicitAdjacency> Now) : CMapChange(Title);
