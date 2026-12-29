using System.Collections.Generic;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The AI's land units left in other countries' land it may not widen its fronts into, walked home: to the nearest of
/// its own provinces it can reach - a quarter of the way in its capital's area - else the nearest of a neighbouring
/// area it may use, else a division to its own area's nearest port, else the capital; with nowhere at all, disbanded.
/// A trespasser holding a sealift target goes only where that place is a friend's, and loses the target. The
/// original's <c>CEU3AI_RecallStrandedLandUnits</c>. An enhanced game's fix <c>recall_spares_shipped</c> leaves alone a
/// unit the AI is moving by sea. See <c>docs/mechanics/moving.md</c>, section 13.
/// </summary>
public static class CStrandedRecall
{
	private const long Whole = 1000;

	private const long Controlled = 10_000;

	public static void Run(CGameState state, CCountry country)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		// The fix recall_spares_shipped, and what it asks once for the country: the sealift runs, and so keeps or releases
		// every target each day, only where the country's units can carry a whole unit of troops (CSealift.Run).
		bool spares = state.Rules.Has(Rules.EFix.RecallSparesShipped);
		bool carries = spares && CSealift.SumCapacity(country) >= 1;
		foreach (CUnit unit in country.UnitsInOrder())
		{
			if (!IsStranded(state, country, network, unit))
			{
				continue;
			}
			bool trespasses = CTrespassing.Is(state, country, unit);
			if (spares && !trespasses && IsMovedBySea(country, unit, carries))
			{
				if (state.AiTrace is { } trace && trace.Country == country.Tag)
				{
					trace.Write($"    recall passes over {unit.Name}#{unit.Id} at {unit.Location}: moved by sea, target {unit.SealiftTarget}");
				}
				continue;
			}
			int where = HomeFor(state, country, network, unit);
			// A trespasser holding a sealift target goes only where the place found is a friend's, and its target is taken
			// away as it is sent - by no command in the original, here by the sealift's own, which writes it at once; any
			// other is left where it stands, and not disbanded with nowhere to go (FINDINGS-moving.md, F.8).
			if (trespasses && unit.SealiftTarget > 0)
			{
				if (!IsAFriends(state, country, where))
				{
					continue;
				}
				CSealift.SetTarget(state, country, unit, 0, "a trespasser recalled");
			}
			if (where > 0)
			{
				CAiMoves.Move(state, country, unit, where, safe: true);
			}
			else
			{
				state.Outbox.Add(new CDisbandCommand(unit.Id));
			}
		}
	}

	/// <summary>
	/// The fix <c>recall_spares_shipped</c>: whether another part of the AI is moving the unit by sea, so that the recall
	/// leaves it alone - one holding a sealift target, where the country's units can carry troops at all and the sealift
	/// so looks at every target each day; and one in the land force of an invasion still under way.
	/// </summary>
	/// <param name="carries">Whether the country's units can carry a whole unit of troops between them.</param>
	public static bool IsMovedBySea(CCountry country, CUnit unit, bool carries)
	{
		if (carries && unit.SealiftTarget > 0)
		{
			return true;
		}
		foreach (CInvasion invasion in country.UnitAi.Invasions)
		{
			if (!invasion.IsFinished && invasion.LandForce.Contains(unit))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Whether the place a trespasser would be sent is held by a friend of its country's, as the holder sees it and with
	/// leave to pass counting: the country's own ground too. Nowhere is nobody's.
	/// </summary>
	public static bool IsAFriends(CGameState state, CCountry country, int province)
	{
		return province > 0 && state.Province(province).Controller is { } holder && state.Country(holder) is { } holding
			&& CCountryLists.IsFriend(state, holding, country.Tag, withAccess: true);
	}

	private static bool IsStranded(CGameState state, CCountry country, CSupplyNetwork network, CUnit unit)
	{
		if (unit.IsRemoved || !CTheatres.IsLand(unit) || unit.Location <= 0 || unit.Transport is not null || unit.Plane is not null
			|| unit.IsFighting || unit.IsRetreating)
		{
			return false;
		}
		CProvince here = state.Province(unit.Location);
		if (here.IsSea || here.Controller is not { } holder || holder == country.Tag || CCountryLists.IsEnemy(state, country, holder)
			|| MayStay(state, country, network.AreaOf(here.Id)))
		{
			return false;
		}
		int bound = CAgentUnits.Destination(unit);
		if (bound > 0 && bound != here.Id && network.AreaOf(bound) is { } area)
		{
			CProvince there = state.Province(bound);
			if (there.Controller is { } other && (other == country.Tag || CCountryLists.IsEnemy(state, country, other)
				|| MayStay(state, country, area)))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>An area the country may widen its fronts into (<see cref="CFrontSearch"/>).</summary>
	internal static bool MayStay(CGameState state, CCountry country, CSupplyArea? area)
	{
		return area is not null && CFrontSearch.Allows(state, country, area, anyUnplayed: false, out _);
	}

	private static int HomeFor(CGameState state, CCountry country, CSupplyNetwork network, CUnit unit)
	{
		CProvince here = state.Province(unit.Location);
		CSupplyArea? capitalArea = network.AreaOf(country.ActingCapital);
		var ours = new List<(int Province, long Score)>();
		foreach (CSupplyArea area in network.Areas)
		{
			if (area.Controller != country.Tag)
			{
				continue;
			}
			foreach (int id in area.Provinces)
			{
				long distance = CMapDistance.Between(here, state.Province(id), state.MapWidth) * Whole;
				if (ReferenceEquals(area, capitalArea))
				{
					distance /= 4;
				}
				Insert(ours, id, distance);
			}
		}
		// The nearest it has a way to: one walk of what it can reach, the same answer as a search for each in turn.
		bool[] reachable = CRouteFinder.Reachable(state, country, unit, unit.Location);
		foreach ((int id, long _) in ours)
		{
			if (reachable[id] && CMovementRules.MayStandIn(state, country, unit, state.Province(id)))
			{
				return id;
			}
		}
		int best = 0;
		long least = long.MaxValue;
		if (network.AreaOf(here.Id) is { } own)
		{
			foreach (CSupplyArea beside in own.Neighbours)
			{
				if (!CApproaches.IsFriendly(state, country, beside.Controller) || CAreaHostility.TouchesHostileArea(state, beside))
				{
					continue;
				}
				foreach (int id in beside.Provinces)
				{
					long score = CMapDistance.Between(here, state.Province(id), state.MapWidth) * Whole
						- (state.Province(id).Controller == country.Tag ? Controlled * Whole : 0);
					if (score < least)
					{
						least = score;
						best = id;
					}
				}
			}
			if (best == 0 && unit.Kind == EUnitKind.Division && CTheatreFigures.NavalBase(state) is { } naval)
			{
				foreach (int id in own.Ports)
				{
					if (state.Province(id).BuildingMaxLevel(naval).Raw < Whole)
					{
						continue;
					}
					long score = CMapDistance.Between(here, state.Province(id), state.MapWidth);
					if (score < least)
					{
						least = score;
						best = id;
					}
				}
			}
		}
		return best > 0 ? best : country.ActingCapital;
	}

	private static void Insert(List<(int Province, long Score)> list, int province, long score)
	{
		int at = list.Count;
		while (at > 0 && list[at - 1].Score > score)
		{
			at--;
		}
		list.Insert(at, (province, score));
	}
}
