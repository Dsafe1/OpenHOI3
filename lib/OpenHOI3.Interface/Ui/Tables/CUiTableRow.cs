using System.Collections.Generic;

namespace OpenHOI3.Interface.Ui.Tables;

/// <summary>A row of a <see cref="CUiTableData"/>: its cells' words, whether its screen marks it - the player's own - and whether a press of it does anything.</summary>
public sealed record CUiTableRow(IReadOnlyList<string> Cells, bool Marked = false, bool Presses = false);
