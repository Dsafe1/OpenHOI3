using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// What a country's AI keeps of its units: its agents and the flags of its hourly pass. The unit half of the original's
/// <c>CEU3AI</c>. See <c>docs/mechanics/agents.md</c>, section 2.
/// </summary>
public sealed class CUnitAi
{
	public List<CAgent> Agents { get; } = new();

	/// <summary>Whether the AI runs its units: cleared for the played country at its first pass.</summary>
	public bool RunsUnits { get; set; } = true;

	/// <summary>
	/// The game hour at which the plans that are on are known to be its own player's, who handed those headquarters to
	/// the AI, and none the AI's own: the hour of a save that says a person played it. A player who takes the country up
	/// at that hour keeps them (<see cref="Commands.CSetPlayedCommand.Take"/>). -1 for none.
	/// </summary>
	public long PlayersPlansHour { get; set; } = -1;

	/// <summary>Waiting for every theatre to have a headquarters: the original's <c>theatres_changed</c>.</summary>
	public bool Waiting { get; set; } = true;

	/// <summary>
	/// The game hour its last pass ran in. Ours: a game entered runs the entry pass twice at one hour - as its first days
	/// end and as the simulation starts - and the original's AI passes once.
	/// </summary>
	public long LastPassHour { get; set; } = -1;

	/// <summary>
	/// While its pass runs, what the pass works out once and keeps to its end (<see cref="CUnitAiPassKept"/>); null at any
	/// other time. Ours, for speed alone: never saved.
	/// </summary>
	public CUnitAiPassKept? Kept { get; internal set; }

	/// <summary>Its pass has run to its end once: the original's <c>unit_pass_done</c>, which the balancing of divisions waits for.</summary>
	public bool UnitPassDone { get; set; }

	/// <summary>A whole stance pass has run: from then on the stances are asked once a day.</summary>
	public bool StancesSettled { get; set; }

	/// <summary>The provinces its friends ask it to take, at war.</summary>
	public List<int> PriorityProvinces { get; } = new();

	/// <summary>The rebels hold a province it owns: the original's <c>provinces_in_revolt</c> above nought, at the pass's start.</summary>
	public bool InRevolt { get; set; }

	/// <summary>Its invasions.</summary>
	public List<CInvasion> Invasions { get; } = new();

	/// <summary>The areas it will not try to invade again this month.</summary>
	public List<Supply.CSupplyArea> FailedAreas { get; } = new();

	/// <summary>The areas it may invade or reinforce by sea, best first.</summary>
	public List<(Supply.CSupplyArea Area, long Score)> RankedAreas { get; } = new();

	/// <summary>
	/// Its enemies' undefended capitals and small areas' ports, best first, made again once a day: what its paradrops aim
	/// at (<c>CWeakEnemyPorts</c>). Not saved, as the original's is not.
	/// </summary>
	public List<(int Province, float Score)> WeakEnemyPorts { get; } = new();

	/// <summary>
	/// The enemy-held provinces its land units are kept out of this hour (<see cref="CQuietFronts"/>): made again every
	/// hour before the passes, and never saved.
	/// </summary>
	public HashSet<int> BarredProvinces { get; } = new();

	/// <summary>Of those, the ones whose entry limits the divisions lined up against them, with the limit; made and dropped with them.</summary>
	public Dictionary<int, int> QuietLimits { get; } = new();

	/// <summary>
	/// The provinces across its borders a mod's prepared fronts say how many divisions to line up against this hour, with
	/// the entry (<see cref="CPreparedFronts"/>): made again every hour before the passes, and never saved.
	/// </summary>
	public Dictionary<int, CPreparedFrontHeld> PreparedProvinces { get; } = new();

	/// <summary>
	/// The countries those with a least figure belong to, at peace with it: its land units are not led through them
	/// (<see cref="CPreparedFronts.ClosedTo"/>). Made and dropped with them.
	/// </summary>
	public List<CCountryTag> ClosedLands { get; } = new();

	/// <summary>
	/// The faction members at peace whose land it lines up in for a prepared front (<see cref="CHostLands"/>): made before
	/// the hour's passes and dropped after them.
	/// </summary>
	public List<CCountryTag> HostLands { get; } = new();
}
