using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// How fast a unit is brought back to strength, by its service. The original has one kind for it, <c>unit_repair</c>,
/// which counts for every unit, land, naval and air alike. An enhanced game's files may also name a kind for each
/// service - <c>land_unit_repair</c>, <c>naval_unit_repair</c>, <c>air_unit_repair</c> - from a law, a triggered
/// modifier or anything else a modifier comes from, and a unit's or a type's service's is added to the original's
/// wherever that is asked: the speed of reinforcement and the price strategic warfare puts on a part of a brigade. The
/// original logs and drops the three as it does any key it does not know, and so do the loaders of a faithful game, so
/// there they are always nought. See <c>docs/mechanics/upkeep.md</c>, section 4.1.
/// </summary>
public static class CBranchRepair
{
	/// <summary>The kinds of modifier that add to the repair of a land, a naval and an air unit.</summary>
	public const string LandKind = "land_unit_repair";
	public const string NavalKind = "naval_unit_repair";
	public const string AirKind = "air_unit_repair";

	/// <summary>The three kinds, land's first: what an enhanced game's files may name beyond the original's kinds.</summary>
	public static IReadOnlyList<string> Kinds { get; } = new[] { LandKind, NavalKind, AirKind };

	/// <summary>The kind of a service.</summary>
	public static string KindOf(EUnitBranch branch)
	{
		return branch switch
		{
			EUnitBranch.Naval => NavalKind,
			EUnitBranch.Air => AirKind,
			_ => LandKind,
		};
	}

	/// <summary>The service of a unit: a fleet's naval, an air unit's air, every other's land.</summary>
	public static EUnitBranch BranchOf(CUnit unit)
	{
		return unit.Kind switch
		{
			EUnitKind.Navy => EUnitBranch.Naval,
			EUnitKind.Air => EUnitBranch.Air,
			_ => EUnitBranch.Land,
		};
	}

	/// <summary>What a country has of repair for a unit of a service, in thousandths: the original's kind and the service's.</summary>
	public static long Of(CCountry country, EUnitBranch branch)
	{
		return country.Modifier[CReinforcement.UnitRepair].Raw + country.Modifier[KindOf(branch)].Raw;
	}
}
