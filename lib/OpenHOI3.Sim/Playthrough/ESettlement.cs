namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// How a country left a war, a war ended or a province changed owner, as the playthrough record tells it - by what the game
/// was doing as it happened (<see cref="CPlaythrough.Settling"/>; <c>docs/mechanics/playthrough.md</c>, section 2). The
/// innermost wins - a capitulation whose war goal annexes is an annexation - but a script's effect run inside another is
/// that other's: an <c>on_surrender</c> event's <c>end_war</c> is the capitulation.
/// </summary>
public enum ESettlement
{
	/// <summary>None of the others: a way the record is not told of, or none.</summary>
	Unknown,

	/// <summary>A peace offer accepted (<c>CPeace.Apply</c>).</summary>
	Peace,

	/// <summary>
	/// A surrender: its <c>on_surrender</c> events and the war goals enforced on the capitulating country
	/// (<c>CSurrender.RunDaily</c>, <c>CCapitulation.Capitulate</c>).
	/// </summary>
	Capitulation,

	/// <summary>An annexation (<c>CAnnexation.Annex</c>), by a war goal, an effect or the console.</summary>
	Annexation,

	/// <summary>Made another's puppet (<c>CPuppets.Make</c>), by a war goal, an effect or an exile's return.</summary>
	Puppet,

	/// <summary>Land given to a released country (<c>CRelease.Release</c>).</summary>
	Release,

	/// <summary>An effect of a script's: <c>end_war</c>, <c>leave_faction</c>, a province's <c>secede_province</c>.</summary>
	Script,
}
