using System.Collections.Generic;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// One of a page's four pies: its heading and its slices in the order they are drawn. With no slices at all it shows
/// the file's "no data" window in the circle's place.
/// </summary>
public sealed record CLedgerPie(string Heading, IReadOnlyList<CLedgerSlice> Slices);
