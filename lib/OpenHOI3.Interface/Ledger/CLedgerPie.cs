using System.Collections.Generic;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// One of a page's four pies: its heading and its slices in the order they are drawn. With no slices at all it shows
/// the file's "no data" window in the circle's place. Its kind is what its figures are of, for a declared window to word its heading
/// itself: <c>units</c>, <c>supplies</c>, <c>fuel</c>, <c>reinforcement</c>.
/// </summary>
public sealed record CLedgerPie(string Heading, IReadOnlyList<CLedgerSlice> Slices, string Kind = "");
