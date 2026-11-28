using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Agreements;

/// <summary>
/// A warning, <see cref="First"/>'s to <see cref="Second"/>, as a save holds one. Nothing makes one in play and it does
/// nothing: it is kept as it was read and written back, and never ends - a save is the original's only source of one,
/// and it hangs on no pair of countries for anything to find (<c>docs/mechanics/agreements.md</c>, section 12).
/// </summary>
public sealed record CWarning(CCountryTag First, CCountryTag Second)
{
	/// <summary>Its number among the pacts (<see cref="CGameState.NextPact"/>).</summary>
	public long Made { get; init; }

	/// <summary>The hour it began, which a save writes.</summary>
	public long Start { get; init; }

	/// <summary>The end a save gave it, which nothing acts on and the writer gives back.</summary>
	public long? End { get; init; }
}
