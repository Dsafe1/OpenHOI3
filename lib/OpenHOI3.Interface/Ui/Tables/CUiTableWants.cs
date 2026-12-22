namespace OpenHOI3.Interface.Ui.Tables;

/// <summary>What a column of a table wants: the width of its longest cell at the table's own size of type and at its smaller one, and of its head.</summary>
public readonly record struct CUiTableWants(bool Figures, double Wide, double Dense, double Head);
