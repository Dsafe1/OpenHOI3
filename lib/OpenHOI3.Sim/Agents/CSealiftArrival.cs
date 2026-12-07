using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// What the sealift makes of a land unit stepping into a province, in the hour it steps: its own agent, told at once, has
/// its areas looked at again in the next hour where the unit now stands in its target's area; and a unit with its way
/// done, not aboard, standing in the plan's embark port boards the first transport of the agent's lying there that can
/// take it - not at the sealift's next daily pass. The original's <c>CAIUnit::OnUnitEnteredProvince</c>, called from
/// <c>CUnit::AdvanceMovement</c>, and the boarding it calls. See <c>docs/mechanics/moving.md</c>, section 15.
/// </summary>
public static class CSealiftArrival
{
	/// <summary>Called by the march after a land unit has entered a province.</summary>
	public static void OnEntered(CGameState state, CUnit unit)
	{
		if (unit.IsRemoved || CAgentUnits.NearestAgent(unit) is not { } agent)
		{
			return;
		}
		// Come ashore from a sea zone, the agent looks at its areas again the next hour, a target or none
		// (reversing/findings/FINDINGS-moving.md, F.7a).
		if (unit.Previous > 0 && unit.Previous < state.Provinces.Count && state.Province(unit.Previous).IsSea)
		{
			agent.ReassignAreasNow = true;
		}
		if (unit.SealiftTarget <= 0)
		{
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		CSupplyArea? here = network.AreaOf(unit.Location);
		if (here is not null && ReferenceEquals(network.AreaOf(unit.SealiftTarget), here))
		{
			agent.ReassignAreasNow = true;
			return;
		}
		if (unit.IsMoving || unit.Transport is not null || agent.Unit is not { } headquarters
			|| headquarters.Plan.Embark <= 0 || unit.Location != headquarters.Plan.Embark)
		{
			return;
		}
		Board(state, agent, unit);
	}

	/// <summary>
	/// A land unit taken off a fleet, told to the first agent up the fleet's chain before the unit is off it - a unit agent
	/// or an invasion. A unit agent takes the fleet's order away at its base where this is its last passenger, clears the
	/// unit's held-back and garrison marks, hangs it under a theatre's headquarters (<see cref="CLandedUnits"/>) and looks
	/// at its areas again the next hour: the original's <c>CAIUnit::OnUnitUnloaded</c> (reversing/findings/FINDINGS-moving.md,
	/// F.7a). An invasion hangs it under one unless it came ashore in its embarkation port's area: <c>CAIInvasion</c>'s slot
	/// 70. See <c>docs/mechanics/moving.md</c>, section 15.
	/// </summary>
	/// <param name="ashore">Where the unit comes ashore.</param>
	public static void OnUnloaded(CGameState state, CUnit fleet, CUnit unit, int ashore)
	{
		// The AI's decision, made in the game's own pass as a unit gets off: recorded and played back as a step whole, the walk
		// to the agent with it, since it reads what only the AI's own steps make - its agents, their invasions and focus
		// areas, none of which a replay has (docs/replay.md, section 3). Inside an AI step being recorded - an unload the step
		// ran at once - it is that step's, kept with it; a second entry recorded in the middle of it would come out of step.
		Replay.CAiEntry.Prepare(state);
		if (state.Replay is { } replay && !(state.DoneInStep is not null && !replay.IsReplaying))
		{
			replay.RunCalledStep(state, "CSealiftArrival.OnUnloaded #" + unit.Id, s => Decide(s, fleet, unit, ashore));
		}
		else
		{
			Decide(state, fleet, unit, ashore);
		}
	}

	private static void Decide(CGameState state, CUnit fleet, CUnit unit, int ashore)
	{
		for (CUnit? at = fleet; at is not null; at = at.Parent)
		{
			if (at.Invasion is { } invasion)
			{
				CSupplyNetwork network = CSupplyNetworks.Refresh(state);
				if ((invasion.EmbarkationPort > 0 && ashore > 0
					&& ReferenceEquals(network.AreaOf(ashore), network.AreaOf(invasion.EmbarkationPort)))
					|| state.Country(invasion.Country) is not { } owner)
				{
					return;
				}
				CLandedUnits.HangUnder(state, owner, unit, ashore);
				return;
			}
			if (at.Agent is { } agent)
			{
				// The last passenger off a fleet with a base: its order taken away there, the base its destination at once
				// (CEU3AI::IssueUnitOrder(none, fleet, base); where the fleet has a home base and carries this unit alone).
				if (fleet.Base > 0 && fleet.Passengers.Count == 1 && fleet.Passengers[0] == unit)
				{
					state.Outbox.Add(new CDropOrderCommand(agent.Country, fleet.Id));
					fleet.AiBound = fleet.Base;
				}
				unit.IsHeldBack = false;
				// An enhanced game's fix garrisons_by_sea: a garrison still holding the target it was shipped with keeps its
				// mark ashore, where the original clears every unit's - the sealift looks at its areas the very next hour, a
				// day before the split may count the garrison where it landed, and fills no area with a marked one
				// (docs/mechanics/moving.md, section 7.2).
				if (!CGarrisonsBySea.KeepsItsMark(state, unit))
				{
					unit.IsGarrison = false;
				}
				if (state.Country(agent.Country) is { } country)
				{
					CLandedUnits.HangUnder(state, country, unit, ashore);
				}
				agent.ReassignAreasNow = true;
				return;
			}
		}
	}

	/// <summary>
	/// A unit standing in the embark port, with the plan's debark set too, put aboard the first fleet there - by the
	/// province's order of units - that is the agent's own, can carry it and is one of its transports; whether one took it.
	/// </summary>
	public static bool Board(CGameState state, CAgent agent, CUnit unit)
	{
		if (unit.Transport is not null || agent.Unit is not { } headquarters || headquarters.Plan.Embark < 1
			|| headquarters.Plan.Debark < 1 || unit.Location != headquarters.Plan.Embark)
		{
			return false;
		}
		foreach (CUnit fleet in state.UnitsIn(unit.Location))
		{
			if (fleet.Kind != EUnitKind.Navy || !ReferenceEquals(CAgentUnits.NearestAgent(fleet), agent)
				|| !CTransport.CanCarry(fleet, unit) || !agent.TransportFleets.Contains(fleet))
			{
				continue;
			}
			if (state.Country(unit.Owner) is { } country && state.AiTrace is { } trace && trace.Country == country.Tag)
			{
				trace.Write($"    board {unit.Name}#{unit.Id} onto {fleet.Name} at {unit.Location} on arrival");
			}
			// The AI debugger's journal (docs/aidebug.md, section 5).
			if (state.Country(unit.Owner) is { } boarding)
			{
				Journal.CAiJournal.Of(state, boarding)?.Write(new Journal.CJournalArrivalBoard(state.TotalHours, headquarters.Id, unit.Id,
					fleet.Id, unit.Location));
			}
			state.Outbox.Add(new CLoadUnitCommand(unit.Owner, unit.Id, fleet.Id));
			if (state.Country(unit.Owner) is { } owner)
			{
				CSealiftSailing.Run(state, owner, agent, fleet, new[] { unit });
			}
			return true;
		}
		return false;
	}
}
