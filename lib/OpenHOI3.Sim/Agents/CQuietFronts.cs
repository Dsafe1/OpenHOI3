using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The quiet fronts of an enhanced game (<see cref="CQuietFront"/>): which enemy-held provinces each AI country keeps its
/// land units out of this hour. Ours. See <c>docs/mechanics/moving.md</c>, section 11.7.
/// </summary>
public static class CQuietFronts
{
	/// <summary>
	/// Every country's barred provinces worked out again, before the hour's passes: they run side by side and only read
	/// them. None for a country a person plays, nor in a faithful game.
	/// </summary>
	public static void Refresh(CGameState state)
	{
		bool any = state.Rules.Enhanced && state.QuietFronts.Count > 0;
		foreach (CCountry country in state.Countries)
		{
			HashSet<int> barred = country.UnitAi.BarredProvinces;
			barred.Clear();
			country.UnitAi.QuietLimits.Clear();
			if (!any || !country.UnitAi.RunsUnits || state.Played.Contains(country.Tag) || !state.IsAtWar(country.Tag))
			{
				continue;
			}
			foreach (CQuietFront front in state.QuietFronts)
			{
				if (EnemyHeld(state, country, front) is { Count: > 0 } held
					&& CConditions.Holds(state, front.Trigger, CEventScope.Start(country.Tag))
					&& (front.UnlessDefendersBelow <= 0 || Defenders(state, country, held) >= front.UnlessDefendersBelow))
				{
					barred.UnionWith(held);
					Limit(country, front, held);
				}
			}
		}
	}

	/// <summary>Whether the country's land units are kept out of the province this hour.</summary>
	public static bool IsBarred(CCountry country, int province)
	{
		return country.UnitAi.BarredProvinces.Contains(province);
	}

	/// <summary>Whether a way there leads the unit into a province its country is kept out of.</summary>
	public static bool Bars(CGameState state, CCountry country, CUnit unit, int province, ERouteSafety safety)
	{
		HashSet<int> barred = country.UnitAi.BarredProvinces;
		if (barred.Count == 0 || !CTheatres.IsLand(unit))
		{
			return false;
		}
		return barred.Contains(province)
			|| (CRouteFinder.Find(state, country, unit, unit.Location, province, landSafety: safety,
				avoid: CPreparedFronts.ClosedTo(country, unit)) is { } way && way.Exists(barred.Contains));
	}

	/// <summary>
	/// The country's land units on their way into a barred province, or supporting an attack on one, stood down: at the
	/// start of its pass, for the hour a front falls quiet.
	/// </summary>
	public static void CallBack(CGameState state, CCountry country)
	{
		HashSet<int> barred = country.UnitAi.BarredProvinces;
		if (barred.Count == 0)
		{
			return;
		}
		foreach (CUnit unit in country.AllUnits())
		{
			if (CTheatres.IsLand(unit) && !unit.IsRetreating && unit.Path.Exists(barred.Contains))
			{
				CAiMoves.StandDown(state, country, unit, "a quiet front");
			}
		}
	}

	/// <summary>What <see cref="LimitAt"/> answers where no quiet front limits a province.</summary>
	public const int NoLimit = int.MaxValue;

	/// <summary>Two entries over one province: the lower limit counts.</summary>
	private static void Limit(CCountry country, CQuietFront front, List<int> held)
	{
		if (front.MaxDivisions <= 0)
		{
			return;
		}
		Dictionary<int, int> limits = country.UnitAi.QuietLimits;
		foreach (int id in held)
		{
			limits[id] = System.Math.Min(limits.GetValueOrDefault(id, NoLimit), front.MaxDivisions);
		}
	}

	/// <summary>
	/// The most divisions the country lines up in a province: the highest limit of the quiet provinces it faces, where every
	/// enemy-held province beside it has one and no land battle is on in it or in a province beside it; else
	/// <see cref="NoLimit"/>. A country it is not at war with does not lift it: the line would pile up on the one province
	/// that borders a neutral.
	/// </summary>
	public static int LimitAt(CGameState state, CCountry country, CProvince province)
	{
		Dictionary<int, int> limits = country.UnitAi.QuietLimits;
		if (limits.Count == 0)
		{
			return NoLimit;
		}
		int most = 0;
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable || !CLineFill.IsEnemyHeld(state, country, edge.To))
			{
				continue;
			}
			if (!limits.TryGetValue(edge.To, out int limit))
			{
				return NoLimit;
			}
			most = System.Math.Max(most, limit);
		}
		if (most == 0 || CLineFill.HasLandBattle(state, province.Id))
		{
			return NoLimit;
		}
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (CLineFill.HasLandBattle(state, edge.To))
			{
				return NoLimit;
			}
		}
		return most;
	}

	/// <summary>
	/// The divisions the agent's line has no room for because of the limits: those that are no garrison, committed or held
	/// back, over what its positions take together. Nought where no position is limited.
	/// </summary>
	public static int Surplus(CGameState state, CCountry country, CAgent agent)
	{
		if (country.UnitAi.QuietLimits.Count == 0)
		{
			return 0;
		}
		int stack = CPositionCap.Stack(state);
		bool limited = false;
		int room = 0;
		foreach (CPosition position in agent.LinePositions)
		{
			CProvince province = state.Province(position.Province);
			if (position.Score < CFixedPoint.Scale || !CApproaches.IsFriendly(state, country, province.Controller))
			{
				continue;
			}
			int cap = CPositionCap.Of(state, country, agent, province, stack);
			int limit = LimitAt(state, country, province);
			limited |= limit < cap;
			room += System.Math.Min(cap, limit);
		}
		if (!limited)
		{
			return 0;
		}
		int divisions = agent.Committed.FindAll(unit => !unit.IsGarrison).Count + agent.HeldBack.FindAll(unit => !unit.IsGarrison).Count;
		return System.Math.Max(0, divisions - room);
	}

	/// <summary>
	/// The committed division to hold back next for the limits: of the limited province with the most over its limit, the
	/// first of equals, the one most worn - with the choice <c>front_sectors</c> the one furthest from its corps' sector
	/// before that. Null where none is over.
	/// </summary>
	public static CUnit? NextOverLimit(CGameState state, CCountry country, CAgent agent)
	{
		var there = new Dictionary<int, List<CUnit>>();
		foreach (CUnit unit in agent.Committed)
		{
			if (!unit.IsGarrison && !unit.IsRetreating && !unit.IsFighting && unit.Location > 0)
			{
				int place = CAgentUnits.MovementDestinationOrPlace(unit);
				(there.TryGetValue(place, out List<CUnit>? units) ? units : there[place] = new List<CUnit>()).Add(unit);
			}
		}
		List<CUnit>? fullest = null;
		int over = 0;
		foreach (CPosition position in agent.LinePositions)
		{
			if (there.TryGetValue(position.Province, out List<CUnit>? units)
				&& LimitAt(state, country, state.Province(position.Province)) is var limit && limit != NoLimit
				&& units.Count - limit > over)
			{
				over = units.Count - limit;
				fullest = units;
			}
		}
		CUnit? worn = null;
		long least = long.MaxValue;
		long furthest = 0;
		CSectorHomes? homes = CStickyCorps.IsOn(state) && agent.Unit is { } top ? new CSectorHomes(state, top) : null;
		foreach (CUnit unit in fullest ?? new List<CUnit>())
		{
			CUnitShares.Of(state, unit, out long strength, out long organisation);
			long away = homes?.Distance(unit, CAgentUnits.MovementDestinationOrPlace(unit)) ?? 0;
			if (away > furthest || (away == furthest && strength + organisation < least))
			{
				furthest = away;
				least = strength + organisation;
				worn = unit;
			}
		}
		return worn;
	}

	/// <summary>
	/// Whether a held-back division need not stay to hold the province it stands in: a quiet front limits it, and as many
	/// of the country's other divisions as the limit stand there in the line.
	/// </summary>
	public static bool IsHeldWithout(CGameState state, CCountry country, CUnit unit)
	{
		int limit = LimitAt(state, country, state.Province(unit.Location));
		if (limit == NoLimit)
		{
			return false;
		}
		int others = 0;
		foreach (CUnit other in state.Positions.Of(unit.Location))
		{
			if (other.Kind == EUnitKind.Division && other.Owner == country.Tag && !other.IsHeldBack)
			{
				others++;
			}
		}
		return others >= limit;
	}

	private static List<int> EnemyHeld(CGameState state, CCountry country, CQuietFront front)
	{
		var held = new List<int>();
		foreach (int id in front.Provinces)
		{
			if (state.Province(id).Controller is { } holder && CCountryLists.IsEnemy(state, country, holder))
			{
				held.Add(id);
			}
		}
		return held;
	}

	private static int Defenders(CGameState state, CCountry country, List<int> provinces)
	{
		int count = 0;
		foreach (int id in provinces)
		{
			foreach (CUnit unit in state.Positions.Of(id))
			{
				if (unit.Kind == EUnitKind.Division && CCountryLists.IsEnemy(state, country, unit.Owner))
				{
					count++;
				}
			}
		}
		return count;
	}
}
