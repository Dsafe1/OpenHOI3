using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Missions;
using OpenHOI3.Sim.Movement;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// An enhanced game's stockpile of units: brigades, ships and wings a country has taken out of service, whose men are
/// back in its pool and whose equipment wears slowly, until they are deployed again. Each waits as a unit of its own in
/// <see cref="CCountry.StoredUnits"/>, its <see cref="CUnit.Location"/> the province of the depot it is in
/// (<see cref="CUnitDepots"/>) and its <see cref="CSubUnit.Strength"/> what is left of its equipment. Taken out, it stands in
/// that province with that strength at once, its men from the pool (<see cref="Man"/>). See
/// <c>docs/mechanics/unitstockpile.md</c>.
/// </summary>
public static class CUnitStockpile
{
	/// <summary>
	/// The variables of a country by which its script sets what a stored brigade loses each month, so that a mod may offer
	/// levels of difficulty: the experience, and the per cent of its full strength.
	/// </summary>
	public const string ExperienceVariable = "openhoi_stockpile_experience_loss";
	public const string StrengthVariable = "openhoi_stockpile_strength_loss";

	/// <summary>What it loses where the country's script has set neither.</summary>
	private static readonly CFixedPoint DefaultExperienceLost = CFixedPoint.FromInt(2);
	private static readonly CFixedPoint DefaultStrengthLost = CFixedPoint.FromInt(4);

	/// <summary>The share of its full strength the months do not take it below, in thousandths.</summary>
	public const long LeastStrength = 500;

	/// <summary>The experience a country's stored brigades lose each month, not below nought.</summary>
	public static CFixedPoint ExperienceLost(CCountry country) => Lost(country, ExperienceVariable, DefaultExperienceLost);

	/// <summary>The per cent of their full strength they lose each month, not below nought.</summary>
	public static CFixedPoint StrengthLost(CCountry country) => Lost(country, StrengthVariable, DefaultStrengthLost);

	private static CFixedPoint Lost(CCountry country, string variable, CFixedPoint otherwise)
	{
		return country.Variables.TryGetValue(variable, out CFixedPoint lost) ? CFixedPoint.Max(CFixedPoint.Zero, lost) : otherwise;
	}

	/// <summary>Why a unit may not be stored now, the first reason of the enum's order; none where it may.</summary>
	public static EStockpileRefusal WhyNot(CUnit unit, CGameState state)
	{
		if (unit.IsRemoved || unit.Lender is not null || unit.SubUnits.Count == 0)
		{
			return EStockpileRefusal.Kind;
		}
		if (unit.Kind == EUnitKind.Theatre)
		{
			return EStockpileRefusal.Theatre;
		}
		if (CUnitDepots.Refused(state, unit) is not null)
		{
			return EStockpileRefusal.Type;
		}
		if (unit.IsFighting || unit.Bombing is not null || unit.IsRetreating)
		{
			return EStockpileRefusal.Fighting;
		}
		if (unit.Transport is not null || unit.Plane is not null)
		{
			return EStockpileRefusal.Aboard;
		}
		if (unit.Passengers.Count > 0)
		{
			return EStockpileRefusal.Carrying;
		}
		if (CUnitMerge.HasAgentAbove(new[] { unit }))
		{
			return EStockpileRefusal.Agent;
		}
		// Aircraft are on the ground at their base and not on a mission; those of a carrier are aboard her in port.
		if (state.Country(unit.Owner) is not { } country || unit.Kind == EUnitKind.Air && !IsOnTheGround(unit)
			|| !CUnitDepots.MayUse(state, country, unit.Location, CUnitDepots.Service(unit.Kind)))
		{
			return EStockpileRefusal.Place;
		}
		foreach (CSubUnit ship in unit.SubUnits)
		{
			if (ship.Carried.Count > 0)
			{
				return EStockpileRefusal.AirGroups;
			}
		}
		return EStockpileRefusal.None;
	}

	private static bool IsOnTheGround(CUnit air)
	{
		return CAirMissions.IsAtOwnBase(air) && !air.IsMoving;
	}

	/// <summary>
	/// The men a brigade holds, which go back to the pool: its strength's share of the men it costs to build, as a
	/// disbanded unit's are.
	/// </summary>
	public static CFixedPoint Men(CSubUnit brigade)
	{
		long full = brigade.Stats[CSubUnitType.MaxStrength].Raw;
		return full <= 0 ? CFixedPoint.Zero
			: new CFixedPoint(brigade.Strength.Raw * brigade.Stats[CSubUnitStats.BuildCostManpower].Raw / full);
	}

	/// <summary>
	/// Stores a unit in the province it stands in: its men to the pool, each of its brigades, ships or wings a unit of its
	/// own in the stockpile, and the unit out of the game, its leader free. The first brigade of a headquarters is that
	/// headquarters still, of its level and with its name; its others are brigades like any. What it commanded goes under the
	/// headquarters above it, as far as that has room, and is under none otherwise. Nothing is tested here: no ship of it
	/// may have an air group aboard (<see cref="WhyNot"/>).
	/// </summary>
	public static void Store(CGameState state, CCountry country, CUnit unit)
	{
		int depot = unit.Location;
		CUnit? above = unit.Parent;
		var commanded = new List<CUnit>(unit.Children);
		var brigades = new List<CSubUnit>(unit.SubUnits);
		foreach (CSubUnit brigade in brigades)
		{
			country.Manpower += Men(brigade);
			state.Playthrough.BrigadeRemoved(state, unit, brigade, EUnitRemoval.Disbanded);
		}
		// Emptied first: a fleet that goes with ships in it has them counted as sunk.
		unit.SubUnits.Clear();
		CCombatRetreat.RemoveFromGame(state, unit, EUnitRemoval.Disbanded);
		if (IsHeadquarters(unit) && above is not null)
		{
			foreach (CUnit left in commanded)
			{
				if (CDeployment.MayTakeSubordinate(state, above, left))
				{
					Agents.CAgentUnits.Attach(state, left, above);
				}
			}
		}
		foreach (CSubUnit brigade in brigades)
		{
			bool leads = IsHeadquarters(unit) && ReferenceEquals(brigade, brigades[0]);
			var stored = new CUnit(IsHeadquarters(unit) && !leads ? EUnitKind.Division : unit.Kind, country.Tag)
			{
				Id = ++state.LastUnitId, Location = depot, Name = leads ? unit.Name : "",
			};
			brigade.Unit = stored;
			brigade.Strength = CFixedPoint.Min(brigade.Strength + brigade.Equipment, brigade.Stats[CSubUnitType.MaxStrength]);
			brigade.Equipment = CFixedPoint.Zero;
			brigade.Organisation = CFixedPoint.Zero;
			brigade.IsPride = false;
			stored.AddSubUnit(brigade);
			country.StoredUnits.Add(stored);
		}
	}

	/// <summary>
	/// Whether a unit commands others: of a level above a division's. A stored one is what its first brigade was
	/// (<see cref="Store"/>).
	/// </summary>
	public static bool IsHeadquarters(CUnit unit) => unit.Kind < EUnitKind.Division;

	/// <summary>
	/// Whether so many stored units may be deployed as one: land brigades, two or more, and no more than the country may put
	/// in a division - with one headquarters among them at most, whose brigades the others are then.
	/// </summary>
	public static bool MayFormDivision(CGameState state, CCountry country, IReadOnlyList<CUnit> units)
	{
		if (units.Count < CUnitAvailability.FewestBrigades || units.Count > CUnitAvailability.MostBrigades(state, country))
		{
			return false;
		}
		return units.All(CMovementRules.IsLandUnit) && units.Count(IsHeadquarters) <= 1;
	}

	/// <summary>
	/// Whether stored units may be taken out together now: all of one service in one depot its country may use, with the
	/// base there in working order that ships and aircraft need.
	/// </summary>
	public static bool MayTakeOut(CGameState state, CCountry country, IReadOnlyList<CUnit> units)
	{
		if (units.Count == 0)
		{
			return false;
		}
		CUnit first = units[0];
		foreach (CUnit unit in units)
		{
			if (unit.Location != first.Location || CUnitDepots.Service(unit.Kind) != CUnitDepots.Service(first.Kind))
			{
				return false;
			}
		}
		return CUnitDepots.MayUse(state, country, first.Location, CUnitDepots.Service(first.Kind))
			&& CDeployment.HasBaseFor(state, first.Kind, state.Province(first.Location));
	}

	/// <summary>
	/// Stored units put on the map in the province of their depot, each on its own or all as one division, in service again
	/// as a unit newly placed is and manned from the pool (<see cref="Man"/>). With a headquarters among those that come as
	/// one, it is that headquarters with its brigades.
	/// </summary>
	public static void TakeOut(CGameState state, CCountry country, IReadOnlyList<CUnit> units, bool asDivision)
	{
		CUnit? division = null;
		var placed = new List<CUnit>();
		foreach (CUnit unit in asDivision ? units.OrderBy(unit => !IsHeadquarters(unit)).ToList() : units)
		{
			country.StoredUnits.Remove(unit);
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				brigade.Equipment = brigade.Strength;
				brigade.Strength = CFixedPoint.Zero;
			}
			if (division is not null)
			{
				CSubUnit joining = unit.SubUnits[0];
				unit.SubUnits.Clear();
				joining.Unit = division;
				division.AddSubUnit(joining);
				continue;
			}
			if (!IsHeadquarters(unit))
			{
				unit.Name = unit.SubUnits[0].Name;
			}
			placed.Add(unit);
			if (asDivision)
			{
				division = unit;
			}
		}
		if (division is not null && !IsHeadquarters(division))
		{
			// After the brigade that takes the most front, the first of several: not after a headquarters or guns that lead the list.
			division.Name = CUnitNames.ForDivision(state, country,
				division.SubUnits.MaxBy(brigade => brigade.Stats[CSubUnitType.CombatWidth].Raw)!.Type);
			CUnitNames.Register(country, division.Name);
		}
		foreach (CUnit unit in placed)
		{
			CDeployment.Place(state, country, unit, unit.Location);
		}
	}

	/// <summary>
	/// A unit out of the stockpile being put on the map: each of its brigades, in their order, has the strength it was
	/// stored with from the first hour, its men taken from the pool. Where the pool has too few it has as much as they
	/// give, and the rest of its equipment waits for men (<see cref="CReinforcement"/>).
	/// </summary>
	public static void Man(CGameState state, CCountry country, CUnit unit)
	{
		long gained = 0, used = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			long equipment = brigade.Equipment.Raw;
			long full = brigade.Stats[CSubUnitType.MaxStrength].Raw;
			if (equipment <= 0 || full <= 0)
			{
				continue;
			}
			long men = equipment * brigade.Stats[CSubUnitStats.BuildCostManpower].Raw / full;
			long pool = Math.Max(0, country.Manpower.Raw);
			long manned = men <= pool ? equipment : equipment * pool / men;
			men = Math.Min(men, pool);
			brigade.Strength += new CFixedPoint(manned);
			brigade.Equipment = new CFixedPoint(equipment - manned);
			country.Manpower = new CFixedPoint(country.Manpower.Raw - men);
			gained += manned;
			used += men;
		}
		if (gained != 0 || used != 0)
		{
			state.Playthrough.Reinforced(state, country, unit, gained, used);
		}
	}

	/// <summary>A month in the stockpile: every brigade loses experience and equipment, as much as its country's script has set.</summary>
	public static void RunMonthly(CGameState state)
	{
		if (state.IsBeingMade || !state.Rules.Enhanced)
		{
			return;
		}
		foreach (CCountry country in state.Countries)
		{
			CFixedPoint strength = StrengthLost(country), experience = ExperienceLost(country);
			foreach (CUnit unit in country.StoredUnits)
			{
				foreach (CSubUnit brigade in unit.SubUnits)
				{
					brigade.Strength = Worn(brigade, strength);
					brigade.Experience = CFixedPoint.Max(CFixedPoint.Zero, brigade.Experience - experience);
				}
			}
		}
	}

	/// <summary>What a month leaves of a brigade's equipment: one stored below the least is left as it is.</summary>
	private static CFixedPoint Worn(CSubUnit brigade, CFixedPoint percent)
	{
		long full = brigade.Stats[CSubUnitType.MaxStrength].Raw;
		long least = full * LeastStrength / CFixedPoint.Scale;
		return brigade.Strength.Raw <= least ? brigade.Strength
			: new CFixedPoint(Math.Max(least, brigade.Strength.Raw - full * percent.Raw / (100 * CFixedPoint.Scale)));
	}

	/// <summary>
	/// The first brigade of exactly that name that is stored: a script that asks for a brigade by name, or takes it to give
	/// a better one for it, finds it there too (<see cref="CRemoveBrigade"/>).
	/// </summary>
	public static CSubUnit? Find(CCountry country, string name)
	{
		foreach (CUnit unit in country.StoredUnits)
		{
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				if (brigade.Name.Equals(name, StringComparison.Ordinal))
				{
					return brigade;
				}
			}
		}
		return null;
	}

	/// <summary>A brigade <see cref="Find"/> gave taken out of the game, and its unit where nothing is left in it.</summary>
	public static void Remove(CCountry country, CSubUnit brigade)
	{
		if (brigade.Unit is not { } unit)
		{
			return;
		}
		unit.SubUnits.Remove(brigade);
		brigade.Unit = null;
		if (unit.SubUnits.Count == 0)
		{
			country.StoredUnits.Remove(unit);
		}
	}
}
