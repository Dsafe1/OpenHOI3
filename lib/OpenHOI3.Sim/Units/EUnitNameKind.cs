namespace OpenHOI3.Sim.Units;

/// <summary>
/// The names the game makes up by counting, each of which has a pattern of its own
/// (<c>docs/mechanics/builders.md</c>, sections 8 and 13).
/// </summary>
public enum EUnitNameKind
{
	Division,

	/// <summary>A land brigade's.</summary>
	Brigade,

	/// <summary>A ship's or a wing's.</summary>
	SubUnit,

	/// <summary>A theatre headquarters' numbered.</summary>
	Theatre,

	/// <summary>A theatre headquarters' first try, after a province.</summary>
	NamedTheatre,
	ArmyGroup,
	Army,
	Corps,
	Navy,
	Air,
}
