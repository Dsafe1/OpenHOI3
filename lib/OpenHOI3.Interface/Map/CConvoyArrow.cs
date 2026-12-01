using System.Collections.Generic;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// One arrow of a convoy's on the map: the name of the <c>arrowType</c> it is drawn with and its points in whole map
/// pixels, y counting north as the positions file has it - the first and the last only shaping the curve. See
/// <c>docs/mechanics/convoyarrows.md</c>.
/// </summary>
public sealed record CConvoyArrow(string Type, List<(int X, int Y)> Points);
