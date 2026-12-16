using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>A province taken in by another beside it, its number left without a pixel.</summary>
public sealed record CMergeChange(string Title, int Gone, int Into, IReadOnlyList<int> Pixels) : CMapChange(Title);
