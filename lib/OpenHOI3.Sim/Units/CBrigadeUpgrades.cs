using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// Changing a brigade into another type, as <c>common/unit_upgrades.txt</c> allows: who may, to what, and what a line of it
/// is to its unit. See <c>docs/mechanics/upgrades.md</c>.
/// </summary>
public static class CBrigadeUpgrades
{
	public const string CostDefine = "UNIT_UPGRADE_COST";
	public const string TimeDefine = "UNIT_UPGRADE_TIME";
	public const string PracticalDefine = "UNIT_UPGRADE_PRACTICAL_MOD";

	/// <summary>The order a line's price is made by, with this game's defines.</summary>
	public static CBrigadeUpgradeOrder Order(CGameState state, CSubUnitType from, long strength)
	{
		return new CBrigadeUpgradeOrder(from, strength, state.Defines[CManpower.MilitarySection, CostDefine],
			state.Defines[CManpower.MilitarySection, TimeDefine], state.Defines[CManpower.MilitarySection, PracticalDefine]);
	}

	/// <summary>
	/// A brigade's change begun, checking nothing: it is taken out of its unit, a line of the queue is made of it at the
	/// change's price, and the finished brigade comes back to the unit (<c>docs/mechanics/upgrades.md</c>, section 2). What
	/// the player's order and an enhanced game's <c>upgrade_brigade</c> both do.
	/// </summary>
	/// <param name="name">What the new brigade is called; null or nothing keeps the old one's name. The script's alone.</param>
	/// <param name="done">The share of the work already done, from nothing to one. The script's alone.</param>
	public static void Start(CGameState state, CSubUnit brigade, CSubUnitType target, string? name = null, CFixedPoint done = default)
	{
		CUnit unit = brigade.Unit!;
		CCountry owner = state.Country(unit.Owner)!;

		var line = new CConstruction(owner.Tag) { Size = 1, Target = unit.Id, IsReserve = brigade.IsReserve, Builder = owner.Tag };
		line.Id = ++state.LastUnitId;
		line.UnitId = ++state.LastUnitId;
		state.LastUnitId += 2;

		long most = brigade.Stats[CSubUnitType.MaxStrength].Raw;
		long share = most == 0 ? -1 : Math.Min(brigade.Strength.Raw * CFixedPoint.Scale / most, CFixedPoint.Scale);

		var order = new CBrigadeOrder(target)
		{
			Id = ++state.LastUnitId,
			Name = name is { Length: > 0 } ? name : brigade.Name,
			Experience = new CFixedPoint(Math.Max(brigade.Experience.Raw, 0)
				+ (brigade.IsPride ? state.Defines[CManpower.MilitarySection, CReinforcement.PrideBonus].Raw : 0)),
			Upgrade = Order(state, brigade.Type, share),
		};
		if (name is { Length: > 0 })
		{
			CUnitNames.Register(owner, name);
		}
		CBuildQueue.SetModelToCountrys(owner, order);
		line.Brigades.Add(order);

		// The men it had go back as the share it still held, and the new one's are taken; short of them it comes to nothing.
		long back = CBuildQueue.ManpowerOf(owner, brigade, brigade.IsReserve).Raw * share / CFixedPoint.Scale;
		owner.Manpower = new CFixedPoint(Math.Max(0, owner.Manpower.Raw + back));
		line.Manpower = CBuildQueue.ManpowerOf(owner, CBuildQueue.AsBuilt(order, line.IsReserve, out long _), line.IsReserve);
		owner.Manpower = new CFixedPoint(Math.Max(0, owner.Manpower.Raw - line.Manpower.Raw));

		if (line.IsReserve)
		{
			line.ReservesFactor = CBuildQueue.ReservesFactor(owner);
		}
		CBuildQueue.Recalculate(owner, line);
		line.Progress = line.Duration * CFixedPoint.Clamp(done, CFixedPoint.Zero, CFixedPoint.One);
		owner.Constructions.Add(line);
		CBuildQueue.UpdateCost(owner);
		CSpareManpower.Update(state, owner);

		unit.UpgradeLines.Add(line);
		state.Playthrough.BrigadeRemoved(state, unit, brigade, EUnitRemoval.Upgraded);
		if (unit.IsFighting)
		{
			LeaveBattle(state, unit, brigade);
		}
		unit.SubUnits.Remove(brigade);
		brigade.Unit = null;
		// The old ship is gone as one sunk is: its air groups go to the nearest air base and stay under the fleet.
		Transport.CCarriers.LetGo(state, brigade);
		state.ForgetPositions();
	}

	/// <summary>
	/// A brigade the script changes in the middle of a battle, which the player's order cannot: nothing aims at it any
	/// more, and a unit it was the last of is out of its battles, having nothing left to fight with.
	/// </summary>
	private static void LeaveBattle(CGameState state, CUnit unit, CSubUnit brigade)
	{
		foreach (CCombat combat in unit.Combats)
		{
			combat.Attacker.Targets.Remove(brigade);
			combat.Defender.Targets.Remove(brigade);
		}
		if (unit.SubUnits.Count == 1)
		{
			CCombats.LeaveAll(state, unit);
		}
	}

	/// <summary>
	/// Whether a brigade may be changed where its unit is: the unit in no battle and not falling back, a fleet in a province with
	/// a naval base and an air unit with an air base, and the province in the same area as its owner's acting capital.
	/// </summary>
	public static bool MayUpgradeWhereItStands(CGameState state, CSubUnit brigade)
	{
		if (brigade.Unit is not { } unit || unit.Lender is not null || unit.IsFighting || unit.IsRetreating || state.Country(unit.Owner) is not { } owner)
		{
			return false;
		}
		CProvinceRef where = new(state, unit.Location);
		if (unit.Kind == EUnitKind.Navy && !where.HasBuilt(CMovementRules.NavalBase))
		{
			return false;
		}
		if (unit.Kind == EUnitKind.Air && !where.HasBuilt(CMovementRules.AirBase))
		{
			return false;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		return network.AreaOf(unit.Location) is { } area && ReferenceEquals(area, network.AreaOf(owner.ActingCapital));
	}

	/// <summary>What a brigade may become, in the file's order: the types it upgrades to that the country may still build one of.</summary>
	public static List<CSubUnitType> Targets(CGameState state, CCountry country, CSubUnit brigade)
	{
		var targets = new List<CSubUnitType>();
		foreach (CSubUnitType target in brigade.Type.UpgradeTargets)
		{
			if (CUnitAvailability.StillBuildable(state, country, target) >= 1)
			{
				targets.Add(target);
			}
		}
		return targets;
	}

	/// <summary>
	/// How many of the units' brigades may be changed where they stand into something the country may still build, and into
	/// what: each type once, in the order found.
	/// </summary>
	public static int CountUpgradeable(CGameState state, CCountry country, IEnumerable<CUnit> units, List<CSubUnitType>? found = null)
	{
		int count = 0;
		foreach (CUnit unit in units)
		{
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				if (!MayUpgradeWhereItStands(state, brigade))
				{
					continue;
				}
				List<CSubUnitType> targets = Targets(state, country, brigade);
				if (targets.Count > 0)
				{
					count++;
				}
				if (found is not null)
				{
					foreach (CSubUnitType target in targets)
					{
						if (!found.Contains(target))
						{
							found.Add(target);
						}
					}
				}
			}
		}
		return count;
	}

	/// <summary>Whether a line changes a brigade's type.</summary>
	public static bool IsUpgrade(CConstruction line)
	{
		return line.Brigades.Count != 0 && line.Brigades[0].Upgrade is not null;
	}

	/// <summary>A line finished or cancelled: its unit no longer shows it.</summary>
	public static void LineEnded(CGameState state, CConstruction line)
	{
		if (IsUpgrade(line) && CUnitFinder.Find(state, line.Country, line.Target) is { } unit)
		{
			unit.UpgradeLines.Remove(line);
		}
	}

	/// <summary>Every unit's list of the lines changing its brigades, made again from the queues after a load.</summary>
	public static void RegisterLines(CGameState state)
	{
		foreach (CCountry country in state.Countries)
		{
			foreach (CConstruction line in country.Constructions)
			{
				if (IsUpgrade(line) && line.Target != 0 && CUnitFinder.Find(state, country.Tag, line.Target) is { } unit
					&& !unit.UpgradeLines.Contains(line))
				{
					unit.UpgradeLines.Add(line);
				}
			}
		}
	}

	private readonly struct CProvinceRef
	{
		private readonly CGameState _state;
		private readonly int _province;

		public CProvinceRef(CGameState state, int province)
		{
			_state = state;
			_province = province;
		}

		public bool HasBuilt(string building) => CMovementRules.BuildingLevel(_state, _state.Province(_province), building).Raw > 0;
	}
}
