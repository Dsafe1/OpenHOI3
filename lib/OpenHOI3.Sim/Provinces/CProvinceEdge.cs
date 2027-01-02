namespace OpenHOI3.Sim.Provinces;

/// <summary>
/// The way from one province to a neighbour. It belongs to the province it leaves, and
/// the way back is another edge with its own figures: see
/// <c>docs/mechanics/movement.md</c>, section 2.
/// </summary>
/// <param name="To">The neighbour's id.</param>
/// <param name="Through">The province a crossing goes through, or 0.</param>
/// <param name="Distance">How far it is, which is what a unit's progress is measured against.</param>
public readonly record struct CProvinceEdge(int To, EProvinceEdgeKind Kind, int Through, CFixedPoint Distance)
{
	/// <summary>
	/// Which way the neighbour lies, in thousandths of a turn: west 0 or 1000, north 250, east 500, south 750. Only a
	/// weather front reads it (<c>docs/mechanics/weather.md</c>).
	/// </summary>
	public int Bearing { get; init; }

	/// <summary>
	/// What <see cref="Bearing"/> is off by where the way crosses the map's left and right edge, the original pointing it
	/// the long way round: nought on every other way.
	/// </summary>
	public int BearingOff { get; init; }

	/// <summary>The kind of river it crosses, where the mod declares kinds and this one is of one; null for the original's one river.</summary>
	public CRiverKind? RiverKind { get; init; }

	/// <summary>Which way the neighbour lies by the short way round the map, which the enhanced fix <c>date_line_fronts</c> reads.</summary>
	public int ShortBearing => Bearing + BearingOff;
}
