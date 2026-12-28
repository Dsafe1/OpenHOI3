using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// Copies what a country's AI keeps out of the game, for the AI debugger (<c>docs/aidebug.md</c>, section 2). Asked only
/// between the game's hours. **It reads and changes nothing**: no list is sorted in place, nothing made on first use is
/// asked for, and nothing is drawn on a generator - so a game with the debugger open plays exactly as one without.
/// </summary>
public static class CAiDebugGather
{
	/// <summary>The country's snapshot, or null where there is no such country.</summary>
	public static CAiDebugSnapshot? Gather(CGameState state, CCountryTag tag)
	{
		if (state.Country(tag) is not { } country)
		{
			return null;
		}
		List<CAgent> agents = country.UnitAi.Agents;
		var theatres = new List<CAiDebugTheatre>(agents.Count);
		foreach (CAgent agent in agents)
		{
			theatres.Add(Theatre(state, country, agent));
		}

		var units = new Dictionary<int, CAiDebugUnit>();
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.IsRemoved || !IsLand(unit))
			{
				continue;
			}
			CAgent? agent = AgentOver(unit);
			int index = agent is null ? -1 : agents.IndexOf(agent);
			CUnitShares.Of(state, unit, out long strength, out long organisation);
			units[unit.Id] = new CAiDebugUnit(unit.Id, unit.Name, unit.Kind, unit.Location, unit.Parent?.Id ?? 0, index,
				Role(state, country, unit, agent), unit.AiBound, unit.IsMoving ? unit.Path[^1] : 0, unit.Order, unit.IsFighting, strength,
				organisation, unit.AttackDelay.Raw, unit.SealiftTarget);
		}

		return new CAiDebugSnapshot
		{
			Country = tag,
			Name = country.Name,
			Hour = state.TotalHours,
			Date = state.Date,
			HourOfDay = state.Hour,
			Played = state.Played.Contains(tag),
			RunsUnits = country.UnitAi.RunsUnits,
			Waiting = country.UnitAi.Waiting,
			Theatres = theatres,
			Units = units,
		};
	}

	/// <summary>The countries the debugger offers: every one with land units, those the AI runs first, each by name.</summary>
	public static List<(CCountryTag Tag, string Name, bool Played)> Countries(CGameState state)
	{
		return state.Countries
			.Where(country => country.AllUnits().Any(unit => !unit.IsRemoved && IsLand(unit)))
			.Select(country => (country.Tag, country.Name, state.Played.Contains(country.Tag)))
			.OrderBy(entry => entry.Item3)
			.ThenBy(entry => entry.Name, System.StringComparer.CurrentCultureIgnoreCase)
			.ToList();
	}

	/// <summary>The agent at the unit or above it, the nearest first: the one whose judgements reach it.</summary>
	public static CAgent? AgentOver(CUnit unit)
	{
		for (CUnit? at = unit; at is not null; at = at.Parent)
		{
			if (at.Agent is { } agent)
			{
				return agent;
			}
		}
		return null;
	}

	private static bool IsLand(CUnit unit) => unit.Kind is not (EUnitKind.Navy or EUnitKind.Air);

	private static EAiDebugRole Role(CGameState state, CCountry country, CUnit unit, CAgent? agent)
	{
		if (unit.Kind != EUnitKind.Division)
		{
			return EAiDebugRole.Command;
		}
		if (unit.IsGarrison)
		{
			return EAiDebugRole.Garrison;
		}
		if (unit.IsHeldBack)
		{
			return EAiDebugRole.HeldBack;
		}
		if (agent is null)
		{
			return EAiDebugRole.None;
		}
		if (!agent.Committed.Contains(unit))
		{
			return EAiDebugRole.Other;
		}
		int bound = CAgentUnits.DestinationOrPlace(unit);
		bool onLine = unit.IsFighting || agent.LinePositions.Exists(position => position.Province == bound && position.Want > 0)
			|| (bound > 0 && state.Province(bound).Controller is { } holder && CCountryLists.IsEnemy(state, country, holder));
		return onLine ? EAiDebugRole.Committed : EAiDebugRole.Waiting;
	}

	private static CAiDebugTheatre Theatre(CGameState state, CCountry country, CAgent agent)
	{
		CUnit? headquarters = agent.Unit is { IsRemoved: false } bound ? bound : null;
		CUnitPlan? plan = headquarters?.Plan;
		List<int> theatreProvinces = CAgents.TheatreOf(state, country, agent) is { } theatre
			? new List<int>(theatre.Provinces)
			: new List<int>();
		var targets = new List<int>(agent.TargetProvinces);
		targets.Sort();
		return new CAiDebugTheatre
		{
			Theatre = agent.Theatre,
			HeadquartersId = headquarters?.Id ?? 0,
			HeadquartersName = headquarters?.Name ?? "",
			HeadquartersLocation = headquarters?.Location ?? 0,
			Active = plan?.Active ?? false,
			Stance = plan?.Stance ?? CUnitPlan.Defensive,
			AirStance = plan?.AirStance ?? CUnitPlan.DefensiveAirOrNaval,
			NavalStance = plan?.NavalStance ?? CUnitPlan.DefensiveAirOrNaval,
			OurPower = agent.OurPower,
			TheirPower = agent.TheirPower,
			EnemyPower = agent.EnemyPower,
			DivisionNeed = agent.DivisionNeed,
			DivisionCount = agent.DivisionCount,
			Coverage = agent.Coverage,
			FrontierAtWar = agent.FrontierAtWar,
			FrontierWarCandidate = agent.FrontierWarCandidate,
			PlanPosted = agent.PlanPosted,
			FullPassPending = agent.FullPassPending,
			AreaDirty = agent.AreaDirty,
			CommandProvince = agent.CommandProvince,
			LandUnits = agent.Land.Count,
			Fleets = agent.Fleets.Count,
			AirUnits = agent.Air.Count,
			TheatreProvinces = theatreProvinces,
			Area = new List<int>(agent.Area),
			FrontProvinces = new List<int>(agent.FrontProvinces),
			Threatened = new List<int>(agent.Threatened),
			HostileRoutes = new List<int>(agent.HostileRoutes),
			SecondRing = new List<int>(agent.SecondRing),
			TargetProvinces = targets,
			Positions = agent.Positions.ConvertAll(Position),
			HoldPositions = agent.HoldPositions.ConvertAll(Position),
			LineOnHoldPositions = plan?.Stance == CUnitPlan.Withdraw,
			PositionSum = agent.PositionSum,
			HoldProvinces = agent.HoldProvinces.ConvertAll(hold => (hold.Province, hold.Score)),
			Objectives = plan is null ? new List<CObjective>() : new List<CObjective>(plan.Objectives),
			Axis = plan is null ? new List<int>() : new List<int>(plan.Path),
			Axis2 = plan is null ? new List<int>() : new List<int>(plan.Path2),
			Nearness = new Dictionary<int, long>(agent.Nearness),
			Sectors = Sectors(headquarters, agent),
			Committed = agent.Committed.ConvertAll(unit => unit.Id),
			HeldBack = agent.HeldBack.ConvertAll(unit => unit.Id),
		};
	}

	private static List<CAiDebugSector> Sectors(CUnit? headquarters, CAgent agent)
	{
		var sectors = new List<CAiDebugSector>();
		var line = new HashSet<int>(agent.LinePositions.ConvertAll(position => position.Province));
		if (headquarters is null)
		{
			return sectors;
		}
		foreach (CUnit command in headquarters.WithAllBelow())
		{
			if (!command.IsRemoved && command.Sector is { Provinces.Count: > 0 } sector)
			{
				sectors.Add(new CAiDebugSector(command.Id, command.Name, command.Parent?.Name ?? "", new List<int>(sector.Provinces),
					sector.Provinces.FindAll(province => !line.Contains(province))));
			}
		}
		sectors.Sort((a, b) => a.Command.CompareTo(b.Command));
		return sectors;
	}

	private static CAiDebugPosition Position(CPosition position)
	{
		return new CAiDebugPosition(position.Province, position.Score, position.Want, position.Have, position.Standing, position.Cap);
	}
}
