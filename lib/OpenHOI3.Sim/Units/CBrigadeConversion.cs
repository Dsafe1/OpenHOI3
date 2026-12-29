using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Transport;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// A brigade, a ship or a wing made another type where it stands, at once and for nothing: an enhanced game's
/// <c>convert_brigade</c>. It stays the same brigade in the same unit, with its experience. Of the new type's technologies
/// it keeps the level it had of each the old type has too, and has its country's level of the rest; its strength and its
/// organisation are the same shares of the new most as they were of the old, but for a share of either the script gives.
/// <c>docs/mechanics/effects.md</c>, section
/// 10.4.
/// </summary>
public static class CBrigadeConversion
{
	/// <param name="name">What it is called from now on; null or nothing keeps its name.</param>
	/// <param name="strength">The share of its full strength it has from now on, from nothing to one; null keeps the share it had.</param>
	/// <param name="organisation">The same of the most organisation it may have as it stands; null keeps the share it had.</param>
	public static void Convert(CGameState state, CSubUnit brigade, CSubUnitType type, string? name, CFixedPoint? strength = null,
		CFixedPoint? organisation = null)
	{
		if (brigade.Unit is not { } unit || state.Country(unit.FiguresOwner) is not { } owner)
		{
			return;
		}
		if (brigade.Type != type)
		{
			ChangeType(state, owner, brigade, type);
			// Its place among the unit's brigades is by its priority, which is the type's.
			unit.SubUnits.Remove(brigade);
			unit.AddSubUnit(brigade);
			if (brigade.Carried.Count != 0 && Wings(brigade) > brigade.Stats[CShipCensus.CarrierSize].Raw / CFixedPoint.Scale)
			{
				CCarriers.LetGo(state, brigade);
			}
			state.ForgetPositions();
		}
		if (strength is { } share)
		{
			brigade.Strength = CUnits.MaxStrength(state, owner, brigade) * CFixedPoint.Clamp(share, CFixedPoint.Zero, CFixedPoint.One);
			brigade.Highest = CFixedPoint.Max(brigade.Highest, brigade.Strength);
		}
		if (organisation is { } part)
		{
			brigade.Organisation = CFixedPoint.Max(CFixedPoint.Zero, COrganisation.Ceiling(state, owner, brigade))
				* CFixedPoint.Clamp(part, CFixedPoint.Zero, CFixedPoint.One);
		}
		if (name is { Length: > 0 })
		{
			brigade.Name = name;
			CUnitNames.Register(owner, name);
		}
	}

	private static void ChangeType(CGameState state, CCountry owner, CSubUnit brigade, CSubUnitType type)
	{
		var shared = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CTechnology technology in brigade.Type.Technologies)
		{
			shared.Add(technology.Name);
		}
		long oldMost = CUnits.MaxStrength(state, owner, brigade).Raw;
		long oldOrganisation = brigade.Stats[CSubUnitType.DefaultOrganisation].Raw;
		(long strength, long highest, long organisation) = (brigade.Strength.Raw, brigade.Highest.Raw, brigade.Organisation.Raw);

		CUnits.ConvertType(brigade, type);
		foreach (CTechnology technology in type.Technologies)
		{
			if (!shared.Contains(technology.Name))
			{
				brigade.TechnologyLevels[technology.Name] = owner.TechnologyLevels.GetValueOrDefault(technology.Name);
			}
		}
		CUnits.RebuildStats(brigade);

		long most = CUnits.MaxStrength(state, owner, brigade).Raw;
		brigade.Strength = Scaled(strength, oldMost, most);
		brigade.Highest = CFixedPoint.Max(brigade.Strength, Scaled(highest, oldMost, most));
		brigade.Organisation = Scaled(organisation, oldOrganisation, brigade.Stats[CSubUnitType.DefaultOrganisation].Raw);
	}

	/// <summary>The same share of the new most as it was of the old, all of it at the most; the new most where the old was nothing.</summary>
	private static CFixedPoint Scaled(long held, long old, long most)
	{
		return new CFixedPoint(old <= 0 ? most : Math.Clamp(held * most / old, 0, most));
	}

	private static long Wings(CSubUnit ship)
	{
		long wings = 0;
		foreach (CUnit aboard in ship.Carried)
		{
			wings += aboard.SubUnits.Count;
		}
		return wings;
	}
}
