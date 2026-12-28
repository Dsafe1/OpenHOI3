using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The choice <c>front_sectors</c>, on a frontier at war: a corps takes over the places of its sector that others hold. One
/// of its divisions off the line marches in first, and one of the others is let go once it stands there - where the exchange
/// of <see cref="CSectorRelief"/>, both leaving at once, may take nobody from beside the enemy. Ours; see
/// <c>docs/mechanics/sectors.md</c>, section 5.8.
/// </summary>
public static class CSectorTakeover
{
	private const long Whole = 1000;

	/// <summary>Once a day: into each quiet place of the line at the most one division, while none is on its way there and none waits to be let go.</summary>
	/// <param name="taken">Those that already changed places today.</param>
	public static void Run(CGameState state, CCountry country, CAgent agent, CUnit top, CSectorHomes homes, HashSet<CUnit> taken)
	{
		var wants = new Dictionary<int, int>();
		var holding = new Dictionary<int, int>();
		var resting = new Dictionary<int, int>();
		foreach (CPosition position in agent.LinePositions)
		{
			wants[position.Province] = position.Want;
		}
		foreach (CUnit unit in agent.CommittedAtFirst)
		{
			int place = CAgentUnits.DestinationOrPlace(unit);
			holding[place] = holding.GetValueOrDefault(place) + 1;
			if (CAgentUnits.Destination(unit) <= 0)
			{
				resting[place] = resting.GetValueOrDefault(place) + 1;
			}
		}
		long furthest = CStickyCorps.Define(state, CSectorRelief.DistanceDefine, CSectorRelief.Distance);
		foreach (CPosition position in agent.LinePositions)
		{
			int id = position.Province;
			if (position.Want <= 0 || !CSectorRelief.IsQuiet(state, id))
			{
				continue;
			}
			// One of the sector's own on its way, or come and the others not gone yet: enough for now.
			if (agent.CommittedAtFirst.Exists(unit => IsOfSector(unit, id) && CAgentUnits.DestinationOrPlace(unit) == id
				&& (unit.Location != id || holding[id] > position.Want)))
			{
				continue;
			}
			// Whom it lets go: the one furthest from its own sector.
			CUnit? goes = null;
			foreach (CUnit unit in agent.CommittedAtFirst)
			{
				if (IsStranger(state, unit, id) && !unit.IsRetreating && !unit.IsFighting && !taken.Contains(unit)
					&& CArmyRole.Of(unit) != CArmyRole.Garrison
					&& (goes is null || homes.Distance(unit, id) > homes.Distance(goes, id)
						|| (homes.Distance(unit, id) == homes.Distance(goes, id) && unit.Id < goes.Id)))
				{
					goes = unit;
				}
			}
			if (goes is null)
			{
				continue;
			}
			var able = new List<(long Way, int Id, CUnit Unit)>();
			foreach (CUnit unit in agent.CommittedAtFirst)
			{
				int place = CAgentUnits.DestinationOrPlace(unit);
				if (!IsOfSector(unit, id) || IsOfSector(unit, place) || taken.Contains(unit) || !CSectorRelief.IsFree(state, country, agent, unit, place)
					|| !CSectorRelief.MayHandOver(state, unit, goes))
				{
					continue;
				}
				// One that holds a place of the line somewhere else goes only once those at rest there are enough without it.
				bool atRest = CAgentUnits.Destination(unit) <= 0;
				if (wants.GetValueOrDefault(place) > 0 && (atRest ? resting : holding).GetValueOrDefault(place) <= wants[place])
				{
					continue;
				}
				long way = CMapDistance.Between(state.Province(unit.Location), state.Province(id), state.MapWidth);
				if (way * Whole <= furthest && CUnitMayLeave.Allows(state, country, unit, null, strict: false, notDefending: true))
				{
					able.Add((way, unit.Id, unit));
				}
			}
			able.Sort((a, b) => a.Way != b.Way ? a.Way.CompareTo(b.Way) : a.Id.CompareTo(b.Id));
			foreach ((long way, _, CUnit comes) in able)
			{
				int from = CAgentUnits.DestinationOrPlace(comes);
				if (!CAiMoves.ReachesByLand(state, country, comes, id) || !CAiMoves.Move(state, country, comes, id, safe: true))
				{
					continue;
				}
				(comes.IsGarrison, goes.IsGarrison) = (goes.IsGarrison, comes.IsGarrison);
				(comes.IsHeldBack, goes.IsHeldBack) = (goes.IsHeldBack, comes.IsHeldBack);
				taken.Add(comes);
				taken.Add(goes);
				holding[from] = holding.GetValueOrDefault(from) - 1;
				if (from == comes.Location)
				{
					resting[from] = resting.GetValueOrDefault(from) - 1;
				}
				holding[id] = holding.GetValueOrDefault(id) + 1;
				long gain = homes.Distance(comes, from) + homes.Distance(goes, id);
				Journal.CAiJournal.Of(state, country)?.Write(new Journal.CJournalRelief(state.TotalHours, top.Id, comes.Id, id, goes.Id, 0, gain, way));
				if (state.AiTrace is { } trace && trace.Country == country.Tag)
				{
					trace.Write($"  takeover: {comes.Name} from {from} into {id}, for {goes.Name} to leave, {way} to march");
				}
				break;
			}
		}
	}

	/// <summary>
	/// Whether a division may leave the place of the line it stands in although it is wanted there: another corps' ground, one
	/// of whose own divisions has come, with more at rest there than it wants.
	/// </summary>
	public static bool IsLetGo(CGameState state, CAgent agent, CUnit unit, CPosition place)
	{
		if (!agent.FrontierAtWar || !IsStranger(state, unit, place.Province) || !CSectorRelief.IsQuiet(state, place.Province))
		{
			return false;
		}
		(int own, int others) = AtRest(state, unit, place.Province);
		return own > 0 && own + others > place.Want;
	}

	/// <summary>Whether a division stays in its own corps' place although that holds more than it has room for: others are there to go.</summary>
	public static bool KeepsItsPlace(CGameState state, CAgent agent, CUnit unit, CPosition place)
	{
		if (!agent.FrontierAtWar || unit.Location != place.Province || !IsOfSector(unit, place.Province))
		{
			return false;
		}
		(int own, int others) = AtRest(state, unit, place.Province);
		return others > 0 && others >= own + others - place.Cap;
	}

	private static bool IsOfSector(CUnit unit, int province)
	{
		return unit.Parent?.Sector is { } sector && sector.Provinces.Contains(province);
	}

	/// <summary>At rest in the province, which is of another corps' sector.</summary>
	private static bool IsStranger(CGameState state, CUnit unit, int province)
	{
		return unit.Location == province && CAgentUnits.Destination(unit) <= 0 && !IsOfSector(unit, province);
	}

	/// <summary>The country's divisions at rest in the province: of the corps whose sector it is, and the others.</summary>
	private static (int Own, int Others) AtRest(CGameState state, CUnit asked, int province)
	{
		int own = 0, others = 0;
		foreach (CUnit unit in state.Positions.Of(province))
		{
			if (unit.Kind == EUnitKind.Division && unit.Owner == asked.Owner && !unit.IsRetreating && CAgentUnits.Destination(unit) <= 0)
			{
				_ = IsOfSector(unit, province) ? own++ : others++;
			}
		}
		return (own, others);
	}
}
