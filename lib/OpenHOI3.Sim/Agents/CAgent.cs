using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// One of the AI's unit agents: one a theatre, bound to the theatre's headquarters, keeping what it works out between
/// hours. The original's <c>CAIUnit</c>. See <c>docs/mechanics/agents.md</c>, sections 1 and 3.
/// </summary>
public sealed class CAgent
{
	public CAgent(CCountryTag country, int theatre)
	{
		Country = country;
		Theatre = theatre;
	}

	public CCountryTag Country { get; }

	/// <summary>The theatre it works in, by number.</summary>
	public int Theatre { get; set; }

	/// <summary>The theatre's headquarters it is bound to, or null.</summary>
	public CUnit? Unit { get; set; }

	/// <summary>Its area of operations is to be set again at its next hour.</summary>
	public bool AreaDirty { get; set; } = true;

	/// <summary>
	/// Its divisions' areas and sealift are worked out at its next hour and not only at its daily one: the original's
	/// <c>reassign_areas_now</c>, set as an agent is made (FINDINGS-liveread.md, section 43).
	/// </summary>
	public bool ReassignAreasNow { get; set; } = true;

	/// <summary>It has posted its plan once: the original's <c>stance_set</c>.</summary>
	public bool PlanPosted { get; set; }

	/// <summary>Its next hour runs the full pass, whatever the hour.</summary>
	public bool FullPassPending { get; set; } = true;

	/// <summary>
	/// Whether an agent below a theatre is to have its area made again by <see cref="CPlanBuilder"/> in the AI's next pass:
	/// set where it is made, an objective is set or a path drawn for its unit, and its country's theatres are made again.
	/// </summary>
	public bool PlanBuildPending { get; set; }

	/// <summary>Its subordinates are sorted again at its next hour.</summary>
	public bool ReplanSubordinates { get; set; } = true;

	/// <summary>Its fleets are looked at in its next hour.</summary>
	public bool ReplanNaval { get; set; } = true;

	/// <summary>Its air groups are looked at again in its next hour.</summary>
	public bool RegroupAirPending { get; set; } = true;

	/// <summary>A province of its area has a neighbour whose controller its country is at war with.</summary>
	public bool FrontierAtWar { get; set; }

	/// <summary>A province of its area has a neighbour whose controller is a war candidate of its country's, or at war with it.</summary>
	public bool FrontierWarCandidate { get; set; }

	/// <summary>Its land units, of every level.</summary>
	public List<CUnit> Land { get; } = new();

	/// <summary>Its land units above a division.</summary>
	public List<CUnit> NonDivisions { get; } = new();

	public List<CUnit> Fleets { get; } = new();

	/// <summary>Its fleets that carry troops and either carry something or need no port.</summary>
	public List<CUnit> TransportFleets { get; } = new();

	/// <summary>Its air units, kept in order by range.</summary>
	public List<CUnit> Air { get; } = new();

	/// <summary>Its air units that carry troops.</summary>
	public List<CUnit> AirTransports { get; } = new();

	/// <summary>Its airborne land units, of every level, in the order of its land units: what its paradrops fly.</summary>
	public List<CUnit> Airborne { get; } = new();

	/// <summary>Its area of operations as it last set it.</summary>
	public List<int> Area { get; } = new();

	/// <summary>The front-worthy enemy's provinces beside its area with infrastructure enough.</summary>
	public List<int> FrontProvinces { get; } = new();

	/// <summary>The other countries' areas its theatre borders most.</summary>
	public List<CSupplyArea> FocusAreas { get; } = new();

	/// <summary>
	/// The transports its invasions were short in its last planning: only the played country's agents are planned with, so
	/// nought on every AI country's (<c>docs/mechanics/moving.md</c>, section 16).
	/// </summary>
	public int InvasionTransportNeed { get; set; }

	/// <summary>The divisions its invasions were short in its last planning, added to the brigades its plan calls for.</summary>
	public int InvasionBrigadeNeed { get; set; }

	/// <summary>Where its headquarters is wanted, or 0.</summary>
	public int CommandProvince { get; set; }

	/// <summary>The share of its exposed positions its units cover, in thousandths.</summary>
	public long Coverage { get; set; }

	/// <summary>Its last powers and division counts.</summary>
	public long DivisionNeed { get; set; }

	public long DivisionCount { get; set; }

	public long OurPower { get; set; }

	public long TheirPower { get; set; }

	/// <summary>The stance pass's figure: the their power of its distinct enemies at war.</summary>
	public long EnemyPower { get; set; }

	// ---- the third piece: docs/mechanics/moving.md

	/// <summary>Its divisions committed to the line.</summary>
	public List<CUnit> Committed { get; } = new();

	/// <summary>
	/// Every division that passed through the commitment, held back by the test or committed, before the reserve is taken
	/// out and recalled: what the garrison and line are split from and the allied-soil budget is counted on (<c>docs/mechanics/moving.md</c>, section 2).
	/// </summary>
	public List<CUnit> CommittedAtFirst { get; } = new();

	/// <summary>Its divisions held back.</summary>
	public List<CUnit> HeldBack { get; } = new();

	/// <summary>Its committed divisions on a friend's soil within its capital's land.</summary>
	public int OnAlliedSoil { get; set; }

	/// <summary>Its area's provinces with their scores, best first.</summary>
	public List<CPosition> Positions { get; } = new();

	/// <summary>The scores' sum, in thousandths.</summary>
	public long PositionSum { get; set; }

	/// <summary>
	/// The hold positions of a plan at the Withdraw stance, in the order made: a depot weighted 100, any other 50, each
	/// province once (<see cref="CHoldPositions"/>). Made only while the plan withdraws, and kept as it was otherwise.
	/// </summary>
	public List<CPosition> HoldPositions { get; } = new();

	/// <summary>
	/// The positions the line is shared over and the front's coverage counted on: the hold positions at the Withdraw stance,
	/// the scored ones at any other or with no unit.
	/// </summary>
	public List<CPosition> LinePositions => Unit?.Plan.Stance == CUnitPlan.Withdraw ? HoldPositions : Positions;

	/// <summary>
	/// An enhanced game's fix <c>sealift_line_need</c>: the divisions the line counted at a short position of an area they
	/// are on their way to by sea, at its last count - which the sealift does not release as surplus. Made again at each
	/// count, and empty after a load until the line's next (docs/mechanics/moving.md, section 7.3).
	/// </summary>
	public HashSet<int> LineShipped { get; } = new();

	/// <summary>Friendly land two steps out from its area.</summary>
	public List<int> SecondRing { get; } = new();

	/// <summary>Every province of the areas it has chosen as targets.</summary>
	public HashSet<int> TargetProvinces { get; } = new();

	/// <summary>The enemy provinces on its ways to its target areas.</summary>
	public List<int> HostileRoutes { get; } = new();

	/// <summary>Each front province's nearness to the plan's objectives, 0 to 100.</summary>
	public Dictionary<int, long> Nearness { get; } = new();

	/// <summary>The provinces it wants held, best first - the original's <c>RebuildHoldProvinces</c>.</summary>
	public List<CHoldProvince> HoldProvinces { get; } = new();

	/// <summary>The hold provinces have been made.</summary>
	public bool HoldProvincesMade { get; set; }

	/// <summary>Its provinces an enemy is bound for from the sea.</summary>
	public List<int> Threatened { get; } = new();

	/// <summary>The province of every fleet of its country under an invasion order.</summary>
	public List<int> InvasionTargets { get; } = new();

	/// <summary>
	/// Where the enemy's fleets handed to it stood at the last count of the aircraft wanted, and the depots of an enhanced
	/// game that the enemy has ships stored in. Its naval bombers go to the airfields nearest them.
	/// </summary>
	public List<int> EnemySightings { get; } = new();

	/// <summary>The air bases its air groups may go to, nearest the targets first, by role.</summary>
	public List<(int Province, float Score)> AirBasesDefault { get; } = new();

	public List<(int Province, float Score)> AirBasesStrategic { get; } = new();

	public List<(int Province, float Score)> AirBasesNaval { get; } = new();

	public List<(int Province, float Score)> AirBasesTransport { get; } = new();

	/// <summary>The four air base lists have been made since the last replan.</summary>
	public bool AirBasesMade { get; set; }

	/// <summary>The enemy's fleets handed to it, nearest by its ports.</summary>
	public List<CUnit> EnemyFleets { get; } = new();

	/// <summary>
	/// An enhanced game's own: the depots handed to it that the enemy has ships stored in, for its port strikes and the
	/// airfields these are flown from alone, since those ships cannot sail (<c>docs/mechanics/unitstockpile.md</c>, section 7.1).
	/// </summary>
	public List<int> EnemyDepots { get; } = new();

	/// <summary>Counts <see cref="EnemySightings"/> anew: the fleets, then the depots.</summary>
	public void CountSightings()
	{
		EnemySightings.Clear();
		foreach (CUnit fleet in EnemyFleets)
		{
			EnemySightings.Add(fleet.Location);
		}
		EnemySightings.AddRange(EnemyDepots);
	}

	/// <summary>
	/// The power of the enemy's fleets within reach of its theatre's ports, in thousandths, as the naval body's survey last
	/// summed it: what a transport bound for an enemy's coast weighs its escort against (<c>moving.md</c>, section 15).
	/// </summary>
	public long EnemyNavalPowerNear { get; set; }

	/// <summary>
	/// The provinces of the enemy's war industry handed to it, nearest by its air bases, in the order they were handed: what
	/// its strategic bombers fly at (<c>docs/mechanics/moving.md</c>, section 12).
	/// </summary>
	public List<int> StrategicTargets { get; } = new();

	/// <summary>Its own country's and its fellow fighters' fleets handed to it.</summary>
	public List<CUnit> FriendlyFleets { get; } = new();

	/// <summary>The enemy's convoys its ports cover.</summary>
	public List<Convoys.CConvoy> EnemyConvoys { get; } = new();

	/// <summary>The sea provinces where its side's convoys were raided in the last month.</summary>
	public List<int> RaidedWaters { get; } = new();

	/// <summary>The transports of the enemy's convoys it is to hunt, over twenty.</summary>
	public int SubmarineWant { get; set; }

	/// <summary>Where its transports gather: its theatre's largest area's largest naval base, with troops for the sea.</summary>
	public int SealiftPort { get; set; }

	/// <summary>The weight of its troops listed for the sea.</summary>
	public long SealiftWeight { get; set; }

	public override string ToString()
	{
		return $"agent {Country} theatre {Theatre} ({Unit?.Name ?? "unbound"})";
	}
}
