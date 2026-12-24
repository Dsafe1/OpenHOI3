namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// A column of a ledger table: what its header says, or the name of the icon it shows instead; and its name in full, for a
/// declared window's tooltip, where the header is a picture or an abbreviation.
/// </summary>
public sealed record CLedgerColumn(string Header, string? Icon = null, string Name = "");
