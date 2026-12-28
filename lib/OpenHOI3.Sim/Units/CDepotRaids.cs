using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// Port strikes on ships in the stockpile of units: they are among the bombers' targets as a fleet in the port is, fire at
/// nobody, and sink at the strength a ship on the map does. The country is told by the event its depot names once the
/// bombing is over. See <c>docs/mechanics/unitstockpile.md</c>, section 7.1.
/// </summary>
public static class CDepotRaids
{
	/// <summary>The ships an enemy of the attacker has stored in a province, in the order they were stored; none of a country not at war with it.</summary>
	public static IEnumerable<CUnit> Ships(CGameState state, int province, CCountryTag attacker)
	{
		if (!state.UnitDepots.TryGetValue(province, out CCountryTag made)
			|| state.Country(made) is not { StoredUnits.Count: > 0 } country
			|| !CMovementRules.IsEnemyIn(state, attacker, made, province))
		{
			yield break;
		}
		foreach (CUnit unit in country.StoredUnits)
		{
			if (unit.Kind == EUnitKind.Navy && unit.Location == province)
			{
				yield return unit;
			}
		}
	}

	/// <summary>How many ships <see cref="Ships"/> gives.</summary>
	public static int Count(CGameState state, int province, CCountryTag attacker)
	{
		int count = 0;
		foreach (CUnit ship in Ships(state, province, attacker))
		{
			count += ship.SubUnits.Count;
		}
		return count;
	}

	/// <summary>
	/// The end of a bombing's hour for the stored ships: what was rolled against each is taken off it, noted for the report,
	/// and one left with less than keeps a ship afloat is sunk and out of the stockpile.
	/// </summary>
	public static void Settle(CGameState state, CCombat bombing)
	{
		if (!state.UnitDepots.TryGetValue(bombing.Province, out CCountryTag made)
			|| state.Country(made) is not { StoredUnits.Count: > 0 } country)
		{
			return;
		}
		CCombatSide side = bombing.Defender;
		foreach (CUnit unit in country.StoredUnits.ToArray())
		{
			if (unit.Kind != EUnitKind.Navy || unit.Location != bombing.Province)
			{
				continue;
			}
			foreach (CSubUnit ship in unit.SubUnits.ToArray())
			{
				long strength = System.Math.Min(ship.PendingStrengthDamage, ship.Strength.Raw);
				ship.PendingStrengthDamage = 0;
				ship.PendingOrganisationDamage = 0;
				if (strength <= 0)
				{
					continue;
				}
				CDepotRaidHit hit = Note(state, bombing, made, ship);
				ship.Strength = new CFixedPoint(ship.Strength.Raw - strength);
				hit.After = ship.Strength;
				CStrengthTrace.Lost(state, ship, strength, ELossCause.Bombing, bombing);
				side.NoteShip(ship, strength, hit.IsSunk);
				if (hit.IsSunk)
				{
					CUnitStockpile.Remove(country, ship);
					side.Sunk.Add(ship);
					side.Losses += CFixedPoint.One;
					CSunkShips.Add(state, made, ship);
				}
			}
		}
	}

	/// <summary>What is known of a ship hit in the raid going on there, begun with the strength it has now.</summary>
	private static CDepotRaidHit Note(CGameState state, CCombat bombing, CCountryTag country, CSubUnit ship)
	{
		CDepotRaid? raid = state.DepotRaids.Find(each => !each.IsOver && each.Country == country && each.Province == bombing.Province);
		if (raid is null)
		{
			raid = new CDepotRaid(country, bombing.Province);
			state.DepotRaids.Add(raid);
		}
		foreach (CCountryTag attacker in bombing.Attacker.Countries)
		{
			if (!raid.Attackers.Contains(attacker))
			{
				raid.Attackers.Add(attacker);
			}
		}
		CDepotRaidHit? hit = raid.Hits.Find(each => each.Ship == ship);
		if (hit is null)
		{
			hit = new CDepotRaidHit(ship, ship.Strength);
			raid.Hits.Add(hit);
		}
		return hit;
	}

	/// <summary>Every raid whose bombing has gone off the list of battles is over, and its country told.</summary>
	public static void RunHourly(CGameState state)
	{
		if (state.DepotRaids.Count == 0)
		{
			return;
		}
		foreach (CDepotRaid raid in state.DepotRaids.ToArray())
		{
			if (!raid.IsOver && CBombing.In(state, raid.Province) is null)
			{
				End(state, raid);
			}
		}
	}

	/// <summary>
	/// A raid over. What was told before goes, unless the country still has that event before it unanswered: then the event is
	/// opened anew and tells of both, two raids on one depot as one.
	/// </summary>
	private static void End(CGameState state, CDepotRaid raid)
	{
		raid.IsOver = true;
		CEvent? report = Report(state, raid.Province);
		COpenEvent? open = report is null ? null : state.OpenEvents.Find(each => each.Event == report && each.Country == raid.Country);
		if (open is null)
		{
			state.DepotRaids.RemoveAll(each => each != raid && each.IsOver && each.Country == raid.Country);
		}
		else
		{
			state.OpenEvents.Remove(open);
			if (state.DepotRaids.Find(each => each != raid && each.IsOver && each.Country == raid.Country && each.Province == raid.Province)
				is { } earlier)
			{
				Join(earlier, raid);
				state.DepotRaids.Remove(raid);
			}
		}
		if (report is null)
		{
			return;
		}
		CEventScope scope = CEventScope.Start(raid.Country, fromCountry: raid.Attackers.Count > 0 ? raid.Attackers[0] : null,
			randomState: (uint)state.Random.Next());
		if (CConditions.Holds(state, report.Trigger, scope))
		{
			CEventFiring.Fire(state, report, scope);
		}
	}

	private static void Join(CDepotRaid earlier, CDepotRaid later)
	{
		foreach (CCountryTag attacker in later.Attackers)
		{
			if (!earlier.Attackers.Contains(attacker))
			{
				earlier.Attackers.Add(attacker);
			}
		}
		foreach (CDepotRaidHit hit in later.Hits)
		{
			if (earlier.Hits.Find(each => each.Ship == hit.Ship) is { } known)
			{
				known.After = hit.After;
			}
			else
			{
				earlier.Hits.Add(hit);
			}
		}
	}

	/// <summary>The event the naval depot of a province names for its raids (<see cref="CBuilding.RaidEvent"/>), or none.</summary>
	private static CEvent? Report(CGameState state, int province)
	{
		foreach (CBuilding building in state.Buildings)
		{
			if (building.Stores == EUnitBranch.Naval && building.RaidEvent != 0
				&& state.Province(province).BuildingMaxLevel(building) > CFixedPoint.Zero)
			{
				return state.Events.FirstOrDefault(each => each.Id == building.RaidEvent);
			}
		}
		return null;
	}

	/// <summary>The raids a country has been told of last, for the event's text.</summary>
	public static List<CDepotRaid> Told(CGameState state, CCountryTag country)
	{
		return state.DepotRaids.FindAll(raid => raid.IsOver && raid.Country == country);
	}
}
