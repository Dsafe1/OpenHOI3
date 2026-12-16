using System.Collections.Generic;

namespace OpenHOI3.Content.MapEdit;

/// <summary>Pixels of one picture painted: a stroke of the brush, or what Mend proposed.</summary>
public sealed record CPaintChange(string Title, EMapPicture Picture, IReadOnlyList<CPaintedPixel> Pixels) : CMapChange(Title);
