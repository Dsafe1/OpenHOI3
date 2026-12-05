using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// One slice of a pie as it is drawn: a fan of triangles about the circle's middle, its points on the rim one after
/// another, measured from the middle with y down the screen (<see cref="CLedgerPieShape"/>).
/// </summary>
public sealed record CLedgerPieFan(int Slice, IReadOnlyList<Vector2> Rim);
