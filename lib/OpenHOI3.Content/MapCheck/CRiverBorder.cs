namespace OpenHOI3.Content.MapCheck;

/// <summary>The border two land provinces share, and what a river has to do with it.</summary>
/// <param name="Low">The one of the lower number.</param>
/// <param name="Length">How many pairs of their pixels lie side by side.</param>
/// <param name="Along">How many of those have a river pixel within one of them.</param>
/// <param name="Forth">The way from the lower to the higher.</param>
/// <param name="Back">The way from the higher to the lower.</param>
public sealed record CRiverBorder(int Low, int High, int Length, int Along, CProvinceWay Forth, CProvinceWay Back)
{
	/// <summary>The share of a border a river has to run along, and how long it has to be, for it to be told of where it is no crossing.</summary>
	public const double AllAlong = 0.9;
	public const int LongEnough = 8;

	public CProvinceWay From(int id) => id == Low ? Forth : Back;

	public int Other(int id) => id == Low ? High : Low;

	/// <summary>The name of the kind of river it is to cross, the same both ways; null for none, or where the mod declares no kinds.</summary>
	public string? River => Forth.River?.Name;

	public ERiverBorder Kind => (Forth.IsRiver, Back.IsRiver) switch
	{
		(true, true) => Along == 0 && Forth.Row is null ? ERiverBorder.Elsewhere : ERiverBorder.River,
		(true, false) or (false, true) => ERiverBorder.OneWay,
		// A row that makes it a strait or a wall has the last word.
		_ when Forth.Row == Map.CRiverKinds.Land => ERiverBorder.None,
		_ => Along >= AllAlong * Length && Length >= LongEnough && Forth.Kind == OpenHOI3.Sim.Provinces.EProvinceEdgeKind.Plain ? ERiverBorder.Uncounted : ERiverBorder.None,
	};
}
