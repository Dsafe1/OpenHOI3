using System.Collections.Generic;

namespace OpenHOI3.Interface.Tooltips.Tables;

/// <summary>
/// A row of a tooltip's table: what it is, how many steps its first cell is set in, and its cells' texts, colour escapes
/// and all. A row with fewer cells than the table has columns leaves the rest empty; a group row has its caption alone.
/// </summary>
public sealed record CTooltipTableRow(ETooltipTableRow Kind, int Level, IReadOnlyList<string> Cells);
