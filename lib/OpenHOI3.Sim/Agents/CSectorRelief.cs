using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The choice <c>front_sectors</c>, once a day after an agent's divisions are placed: two of them, each nearer its command's
/// sector in the other's place, change places and duties, so the line, the garrisons and the reserve all keep their
/// numbers. Ours; see <c>docs/mechanics/sectors.md</c>, section 5.4.
/// </summary>
public static class CSectorRelief
{
	public const string DistanceDefine = "OPENHOI_SECTOR_RELIEF_DISTANCE";

	public const string GainDefine = "OPENHOI_SECTOR_RELIEF_GAIN";

	private const long Whole = 1000;

	internal const long Distance = 400 * Whole;

	private const long Gain = 100 * Whole;

	private const long HalfOrganisation = 500;

	/// <summary>What a division has to have of its strength and organisation to change duties with one held back.</summary>
	private const long FitStrength = 750;

	private const long FitOrganisation = 900;

	private sealed record CAble(CUnit Unit, int Place, long Way, long Away, int Land, bool Mobile, bool Fit, bool HomeGuard);

	public static void Run(CGameState state, CCountry country, CAgent agent, CUnit top)
	{
		bool atWar = agent.FrontierAtWar;
		// The way is short wherever the country is at war, not on the frontier alone: a front that comes and goes, as a raided
		// port's does, else had divisions cross a continent for it each time.
		bool shortWays = atWar || state.IsAtWar(country.Tag);
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		var homes = new CSectorHomes(state, top);
		var positions = new Dictionary<int, CPosition>();
		foreach (CPosition position in agent.LinePositions)
		{
			positions[position.Province] = position;
		}
		var open = new Dictionary<int, bool>();
		var able = new List<CAble>();
		foreach (CUnit unit in agent.CommittedAtFirst)
		{
			int place = CAgentUnits.DestinationOrPlace(unit);
			// One on its way leaves nobody's place empty; one at rest is asked for where it stands.
			if (!IsAble(state, country, agent, unit, place) || (atWar && place == unit.Location && !IsOpen(place)))
			{
				continue;
			}
			CUnitShares.Of(state, unit, out long strength, out long organisation);
			if (organisation >= HalfOrganisation)
			{
				able.Add(new CAble(unit, place, CMapDistance.Between(state.Province(unit.Location), state.Province(place), state.MapWidth),
					homes.Distance(unit, place), network.AreaOf(place)?.RegionGroup?.Order ?? -1,
					CTheatreBalance.HasMobile(unit), strength >= FitStrength && organisation >= FitOrganisation, IsHomeGuard(unit)));
			}
		}
		long furthest = CStickyCorps.Define(state, DistanceDefine, Distance);
		long leastGain = CStickyCorps.Define(state, GainDefine, Gain);
		var pairs = new List<(long Gain, long More, CAble A, CAble B)>();
		for (int first = 0; first < able.Count; first++)
		{
			for (int second = first + 1; second < able.Count; second++)
			{
				CAble a = able[first], b = able[second];
				long away = a.Away + b.Away;
				if (away * Whole < leastGain || a.Land != b.Land || a.Place == b.Place
					|| ReferenceEquals(a.Unit.Parent, b.Unit.Parent) || !MayChangeDuties(a, b))
				{
					continue;
				}
				long thenA = homes.Distance(a.Unit, b.Place), thenB = homes.Distance(b.Unit, a.Place);
				long gain = away - thenA - thenB;
				// Two that are both still far from the front have only marched: garrisons of a continent with one raided port.
				if (gain * Whole < leastGain || Math.Min(thenA, thenB) * Whole > furthest)
				{
					continue;
				}
				// What each marches more than it has to as it is: four times what it brings at the most, or it is not worth it.
				long moreA = CMapDistance.Between(state.Province(a.Unit.Location), state.Province(b.Place), state.MapWidth) - a.Way;
				long moreB = CMapDistance.Between(state.Province(b.Unit.Location), state.Province(a.Place), state.MapWidth) - b.Way;
				if (4 * gain >= moreA + moreB && (!shortWays || Math.Max(moreA, moreB) * Whole <= furthest))
				{
					pairs.Add(a.Unit.Id < b.Unit.Id ? (gain, moreA + moreB, a, b) : (gain, moreA + moreB, b, a));
				}
			}
		}
		pairs.Sort((x, y) => x.Gain != y.Gain ? y.Gain.CompareTo(x.Gain) : x.More != y.More ? x.More.CompareTo(y.More)
			: x.A.Unit.Id != y.A.Unit.Id ? x.A.Unit.Id.CompareTo(y.A.Unit.Id) : x.B.Unit.Id.CompareTo(y.B.Unit.Id));
		var relieved = new HashSet<CUnit>();
		var leaving = new Dictionary<int, int>();
		foreach ((long gain, long more, CAble one, CAble other) in pairs)
		{
			CUnit a = one.Unit, b = other.Unit;
			if (relieved.Contains(a) || relieved.Contains(b) || !MayLeave(one) || !MayLeave(other)
				|| WouldBeLetGo(a, other.Place) || WouldBeLetGo(b, one.Place)
				// One that takes over the mark of one held back has no place on the line: the reserve would call it back.
				|| (b.IsHeldBack && positions.ContainsKey(other.Place)) || (a.IsHeldBack && positions.ContainsKey(one.Place))
				|| !CAiMoves.ReachesByLand(state, country, a, other.Place) || !CAiMoves.ReachesByLand(state, country, b, one.Place)
				|| !CAiMoves.CanReach(state, country, b, one.Place, Movement.ERouteSafety.VerySafe)
				|| !CAiMoves.Move(state, country, a, other.Place, safe: true))
			{
				continue;
			}
			CAiMoves.Move(state, country, b, one.Place, safe: true);
			(a.IsGarrison, b.IsGarrison) = (b.IsGarrison, a.IsGarrison);
			(a.IsHeldBack, b.IsHeldBack) = (b.IsHeldBack, a.IsHeldBack);
			relieved.Add(a);
			relieved.Add(b);
			foreach (CAble gone in new[] { one, other })
			{
				if (gone.Place == gone.Unit.Location)
				{
					leaving[gone.Place] = leaving.GetValueOrDefault(gone.Place) + 1;
				}
			}
			Journal.CAiJournal.Of(state, country)?.Write(new Journal.CJournalRelief(state.TotalHours, top.Id, a.Id, other.Place, b.Id, one.Place,
				gain, more));
			if (state.AiTrace is { } trace && trace.Country == country.Tag)
			{
				trace.Write($"  relief: {a.Name} for {one.Place} and {b.Name} for {other.Place} change places, {gain} nearer home, {more} more to march");
			}
		}

		if (atWar)
		{
			CSectorTakeover.Run(state, country, agent, top, homes, relieved);
		}

		bool MayLeave(CAble able)
		{
			if (able.Place != able.Unit.Location)
			{
				return true;
			}
			int most = atWar || !positions.TryGetValue(able.Place, out CPosition? position) ? 1 : Math.Max(1, position.Standing / 2);
			return leaving.GetValueOrDefault(able.Place) < most;
		}

		bool WouldBeLetGo(CUnit unit, int province)
		{
			return positions.TryGetValue(province, out CPosition? position) && CSectorTakeover.WouldBeLetGo(state, agent, unit, position);
		}

		bool IsOpen(int province)
		{
			if (!open.TryGetValue(province, out bool answer))
			{
				open[province] = answer = MayBeRelieved(state, country, province);
			}
			return answer;
		}
	}

	/// <summary>
	/// Whether two divisions may take each other's place: any two of one duty; of two, both fast or neither, neither a
	/// militia or police division, and both fit where one is held back.
	/// </summary>
	private static bool MayChangeDuties(CAble a, CAble b)
	{
		if (a.Unit.IsGarrison == b.Unit.IsGarrison && a.Unit.IsHeldBack == b.Unit.IsHeldBack)
		{
			return true;
		}
		return a.Mobile == b.Mobile && !a.HomeGuard && !b.HomeGuard && (a.Unit.IsHeldBack == b.Unit.IsHeldBack || (a.Fit && b.Fit));
	}

	/// <summary>
	/// Whether one may come into another's place on the line and hand it its own duty: no militia or police division from a
	/// garrison, no armour left on guard for foot, and one from the reserve fit.
	/// </summary>
	internal static bool MayHandOver(CGameState state, CUnit comes, CUnit goes)
	{
		CUnitShares.Of(state, comes, out long strength, out long organisation);
		if (organisation < HalfOrganisation || (comes.IsHeldBack && (strength < FitStrength || organisation < FitOrganisation)))
		{
			return false;
		}
		return comes.IsGarrison == goes.IsGarrison
			|| (!IsHomeGuard(comes) && (goes.IsGarrison ? !CTheatreBalance.HasMobile(comes) || CTheatreBalance.HasMobile(goes)
				: CTheatreBalance.HasMobile(comes) || !CTheatreBalance.HasMobile(goes)));
	}

	private static bool IsHomeGuard(CUnit unit)
	{
		return unit.SubUnits.Exists(brigade => brigade.Type.Named is ENamedType.MilitiaBrigade or ENamedType.PoliceBrigade);
	}

	/// <summary>At rest or marching to a place no enemy holds, of no garrison brigade, not the sealift's or a drop's, and free to go.</summary>
	private static bool IsAble(CGameState state, CCountry country, CAgent agent, CUnit unit, int place)
	{
		return IsFree(state, country, agent, unit, place)
			&& (!agent.FrontierAtWar || place != unit.Location || CUnitMayLeave.Allows(state, country, unit, null, strict: true, notDefending: true));
	}

	/// <summary>The same, but for whether it may leave where it stands.</summary>
	internal static bool IsFree(CGameState state, CCountry country, CAgent agent, CUnit unit, int place)
	{
		if (unit.IsRetreating || unit.IsFighting || unit.SealiftTarget > 0 || unit.Location <= 0 || unit.Transport is not null
			|| unit.Order is not (EUnitOrder.None or EUnitOrder.Move or EUnitOrder.StrategicRedeployment) || place <= 0
			|| CLineFill.IsEnemyHeld(state, country, place))
		{
			return false;
		}
		int role = CArmyRole.Of(unit);
		return role != CArmyRole.Garrison && (role != CArmyRole.Airborne || agent.AirTransports.Count == 0);
	}

	/// <summary>No land battle in the province or beside it.</summary>
	internal static bool IsQuiet(CGameState state, int province)
	{
		if (CLineFill.HasLandBattle(state, province))
		{
			return false;
		}
		foreach (CProvinceEdge edge in state.Province(province).Edges)
		{
			if (CLineFill.HasLandBattle(state, edge.To))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// With the frontier at war: no land battle in the province or beside it, and two or more standing in it where land an enemy
	/// holds is beside it.
	/// </summary>
	private static bool MayBeRelieved(CGameState state, CCountry country, int province)
	{
		if (!IsQuiet(state, province))
		{
			return false;
		}
		bool enemyLand = false;
		foreach (CProvinceEdge edge in state.Province(province).Edges)
		{
			enemyLand |= edge.Kind != EProvinceEdgeKind.Impassable && !state.Province(edge.To).IsSea && CLineFill.IsEnemyHeld(state, country, edge.To);
		}
		if (!enemyLand)
		{
			return true;
		}
		int standing = 0;
		foreach (CUnit unit in state.Positions.Of(province))
		{
			standing += unit.Kind == EUnitKind.Division && unit.Owner == country.Tag && CAgentUnits.Destination(unit) <= 0 ? 1 : 0;
		}
		return standing >= 2;
	}

	/// <summary>Whether an enemy's land unit stands beside the province across an edge that is not impassable.</summary>
	public static bool HasEnemyBeside(CGameState state, CCountry country, int province)
	{
		foreach (CProvinceEdge edge in state.Province(province).Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable || state.Province(edge.To).IsSea)
			{
				continue;
			}
			foreach (CUnit other in state.Positions.Of(edge.To))
			{
				if (CTheatres.IsLand(other) && CCountryLists.IsEnemy(state, country, other.Owner))
				{
					return true;
				}
			}
		}
		return false;
	}
}
