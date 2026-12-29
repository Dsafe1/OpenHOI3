using System.Collections.Generic;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// One agent of a country as the AI debugger shows it: what it keeps between hours, copied out between the game's hours so
/// that the window may show it while they run (<c>docs/aidebug.md</c>, section 2; <c>docs/mechanics/agents.md</c>).
/// Powers, needs, coverage and scores are in thousandths.
/// </summary>
public sealed class CAiDebugTheatre
{
	/// <summary>The theatre's number, or 0 for an agent below a theatre.</summary>
	public required int Theatre { get; init; }

	/// <summary>Its headquarters' unit, 0 for an agent not yet bound.</summary>
	public required int HeadquartersId { get; init; }

	public required string HeadquartersName { get; init; }

	public required int HeadquartersLocation { get; init; }

	/// <summary>The plan's switches and stances (<see cref="CUnitPlan"/>), as they stand on the headquarters.</summary>
	public bool Active { get; init; }

	public int Stance { get; init; } = CUnitPlan.Defensive;

	public int AirStance { get; init; } = CUnitPlan.DefensiveAirOrNaval;

	public int NavalStance { get; init; } = CUnitPlan.DefensiveAirOrNaval;

	public long OurPower { get; init; }

	public long TheirPower { get; init; }

	public long EnemyPower { get; init; }

	public long DivisionNeed { get; init; }

	public long DivisionCount { get; init; }

	public long Coverage { get; init; }

	public bool FrontierAtWar { get; init; }

	public bool FrontierWarCandidate { get; init; }

	public bool PlanPosted { get; init; }

	public bool FullPassPending { get; init; }

	public bool AreaDirty { get; init; }

	public int CommandProvince { get; init; }

	public int LandUnits { get; init; }

	public int Fleets { get; init; }

	public int AirUnits { get; init; }

	/// <summary>The theatre's own provinces; empty for an agent below a theatre.</summary>
	public IReadOnlyList<int> TheatreProvinces { get; init; } = new List<int>();

	public IReadOnlyList<int> Area { get; init; } = new List<int>();

	public IReadOnlyList<int> FrontProvinces { get; init; } = new List<int>();

	public IReadOnlyList<int> Threatened { get; init; } = new List<int>();

	public IReadOnlyList<int> HostileRoutes { get; init; } = new List<int>();

	public IReadOnlyList<int> SecondRing { get; init; } = new List<int>();

	/// <summary>The provinces of its chosen target areas, in ascending number: the agent keeps them as a set.</summary>
	public IReadOnlyList<int> TargetProvinces { get; init; } = new List<int>();

	/// <summary>The area's scored positions, best first.</summary>
	public IReadOnlyList<CAiDebugPosition> Positions { get; init; } = new List<CAiDebugPosition>();

	/// <summary>The hold positions of the Withdraw stance, in the order made.</summary>
	public IReadOnlyList<CAiDebugPosition> HoldPositions { get; init; } = new List<CAiDebugPosition>();

	/// <summary>Whether the line is shared over the hold positions - the Withdraw stance - and not the scored ones.</summary>
	public bool LineOnHoldPositions { get; init; }

	public long PositionSum { get; init; }

	/// <summary>The provinces it wants held, best first, each with its score.</summary>
	public IReadOnlyList<(int Province, long Score)> HoldProvinces { get; init; } = new List<(int, long)>();

	public IReadOnlyList<CObjective> Objectives { get; init; } = new List<CObjective>();

	/// <summary>The plan's two ways to its objectives, the original's axis.</summary>
	public IReadOnlyList<int> Axis { get; init; } = new List<int>();

	public IReadOnlyList<int> Axis2 { get; init; } = new List<int>();

	/// <summary>Each front province's nearness to the objectives, 0 to 100.</summary>
	public IReadOnlyDictionary<int, long> Nearness { get; init; } = new Dictionary<int, long>();

	/// <summary>The sectors of the commands under it, in number's order; empty without the choice <c>front_sectors</c>.</summary>
	public IReadOnlyList<CAiDebugSector> Sectors { get; init; } = new List<CAiDebugSector>();

	/// <summary>Its divisions committed and held back, by unit, in its order.</summary>
	public IReadOnlyList<int> Committed { get; init; } = new List<int>();

	public IReadOnlyList<int> HeldBack { get; init; } = new List<int>();
}
