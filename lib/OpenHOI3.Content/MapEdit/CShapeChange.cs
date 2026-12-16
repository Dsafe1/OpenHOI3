using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>A border moved, and with the coast the paint under it.</summary>
public sealed record CShapeChange(string Title, IReadOnlyList<CGivenPixel> Pixels, IReadOnlyList<CPaintedPixel> Terrain) : CMapChange(Title);
