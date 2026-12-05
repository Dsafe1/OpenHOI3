using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// A slice of a ledger pie: the whole line its legend shows, how many hundredths of the round it is - a whole number,
/// cut off and not rounded, and below one where there is nothing to draw - and its colour
/// (<c>docs/mechanics/statistics.md</c>, section 4).
/// </summary>
public sealed record CLedgerSlice(string Label, int Percent, CColor Colour);
