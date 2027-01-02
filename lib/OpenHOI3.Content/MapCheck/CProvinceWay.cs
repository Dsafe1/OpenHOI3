using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.MapCheck;

/// <summary>What the way from one province to another is, and why (<c>docs/maprivers.md</c>, section 1).</summary>
/// <param name="Through">The province a row of adjacencies.csv says it goes through, or 0.</param>
/// <param name="Row">The type that row gives it, as written; null where no row names the two.</param>
/// <param name="Met">The first river pixel the walk between their points meets, y counting north; null for none, or where a row decides.</param>
public readonly record struct CProvinceWay(EProvinceEdgeKind Kind, int Through, string? Row, (int X, int Y)? Met)
{
	/// <summary>The kind of river, where the mod declares kinds and it is of one.</summary>
	public CRiverKind? River { get; init; }

	public bool IsRiver => Kind == EProvinceEdgeKind.River;
}
