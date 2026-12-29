using System;
using OpenHOI3.Sim.Economy;

namespace OpenHOI3.Sim.Provinces;

/// <summary>
/// What comes back to a land province each day: its mines and wells towards what they
/// could yield, and its damaged buildings towards what was built - both faster on good
/// roads, and faster for a holder with the technology. See
/// <c>docs/mechanics/bombing.md</c>, section 11.
/// </summary>
public static class CProvinceRepair
{
	public const string EconomySection = "economy";
	public const string RepairSpeed = "BUILDING_REPAIR_SPEED";
	public const string RepairRate = "repair_rate";

	/// <summary>An enhanced game's: how much faster one province alone is mended.</summary>
	public const string LocalRepairSpeed = "local_repair_speed_modifier";

	/// <summary>
	/// The kinds an enhanced game's files may name in a modifier: <see cref="LocalRepairSpeed"/> for a province, and for a
	/// country <see cref="RepairRate"/>, which the original knows in a technology alone.
	/// </summary>
	public static System.Collections.Generic.IReadOnlyList<string> Kinds { get; } = new[] { RepairRate, LocalRepairSpeed };

	public const string Infrastructure = "infrastructure";
	public const string LocalInfrastructure = "local_infrastructure";
	public const string GlobalInfrastructure = "global_infrastructure";

	/// <summary>The keys of the four, asked of a province that is being mended (<see cref="Modifiers.CModifierKey"/>).</summary>
	private static readonly Modifiers.CModifierKey RepairRateKey = Modifiers.CModifierKey.Of(RepairRate);
	private static readonly Modifiers.CModifierKey LocalRepairSpeedKey = Modifiers.CModifierKey.Of(LocalRepairSpeed);
	private static readonly Modifiers.CModifierKey InfrastructureKey = Modifiers.CModifierKey.Of(Infrastructure);
	private static readonly Modifiers.CModifierKey LocalInfrastructureKey = Modifiers.CModifierKey.Of(LocalInfrastructure);
	private static readonly Modifiers.CModifierKey GlobalInfrastructureKey = Modifiers.CModifierKey.Of(GlobalInfrastructure);

	/// <summary>The least and the most the roads count for, in thousandths.</summary>
	private const long LeastRoads = 10;
	private const long MostRoads = 1000;

	/// <summary>What a day brings back whatever the roads, in thousandths.</summary>
	private const long BaseRate = 100;

	/// <summary>Every province's repair alone, each made again at once where a building crossed a whole level.</summary>
	public static void RunDaily(CGameState state)
	{
		long speed = Speed(state);
		foreach (CProvince province in state.Provinces)
		{
			if (Repair(state, province, speed))
			{
				Modifiers.CProvinceModifiers.RebuildOne(state, province);
			}
		}
	}

	public static long Speed(CGameState state)
	{
		return state.Defines.Has(EconomySection, RepairSpeed) ? state.Defines[EconomySection, RepairSpeed].Raw : 0;
	}

	/// <summary>
	/// One land province's repair. Answers whether a building was carried across a whole level, which makes its modifier
	/// again in its day; any other mend waits for the hour's look (<c>docs/mechanics/modifiers.md</c>, section 3).
	/// </summary>
	public static bool Repair(CGameState state, CProvince province, long speed)
	{
		if (province.Id == 0 || province.IsSea)
		{
			return false;
		}
		// The day's rate is worked out only where something is short of what it could be - most days nothing is, and
		// nothing it is made of moves while the province is mended.
		long rate = 0;
		bool rated = false;
		for (int index = 0; index < CGoodsPool.Count; index++)
		{
			var goods = (EGoods)index;
			long made = province.CurrentProducing[goods].Raw;
			long most = province.MaxProducing[goods].Raw;
			if (made != most)
			{
				if (!rated)
				{
					rate = Rate(state, province);
					rated = true;
				}
				province.CurrentProducing[goods] = new CFixedPoint(Math.Min(most, made + rate));
			}
		}

		bool wholeLevel = false;
		foreach (CBuilding building in state.Buildings)
		{
			CFixedPoint current = province.BuildingLevel(building);
			CFixedPoint most = province.BuildingMaxLevel(building);
			if (building.IsRepaired && current != most)
			{
				if (!rated)
				{
					rate = Rate(state, province);
					rated = true;
				}
				long mend = speed * rate / CFixedPoint.Scale;
				province.SetBuildingCurrentLevel(building, new CFixedPoint(current.Raw + mend));
				wholeLevel |= province.BuildingLevel(building).Raw / CFixedPoint.Scale != current.Raw / CFixedPoint.Scale;
			}
		}
		return wholeLevel;
	}

	/// <summary>
	/// What a day brings back to a province, in thousandths: a tenth and its roads - the
	/// infrastructure it has, bettered by what is said of roads there and in its
	/// country - times one and its holder's <c>repair_rate</c>. In an enhanced game the holder's modifier may have a
	/// <c>repair_rate</c> as well as its technologies, and the province a <c>local_repair_speed_modifier</c>, all added to
	/// the one and never below nothing.
	/// </summary>
	public static long Rate(CGameState state, CProvince province)
	{
		long roads = province.Modifier[InfrastructureKey].Raw
			* (CFixedPoint.Scale + province.Modifier[LocalInfrastructureKey].Raw + province.Modifier[GlobalInfrastructureKey].Raw)
			/ CFixedPoint.Scale;
		roads = Math.Clamp(roads, LeastRoads, MostRoads);
		Countries.CCountry? holder = state.Country(province.Controller);
		long faster = holder?.Technology[RepairRateKey].Raw ?? 0;
		if (state.Rules.Enhanced)
		{
			faster += (holder?.Modifier[RepairRateKey].Raw ?? 0) + province.Modifier[LocalRepairSpeedKey].Raw;
			faster = Math.Max(faster, -CFixedPoint.Scale);
		}
		return (BaseRate + roads) * (CFixedPoint.Scale + faster) / CFixedPoint.Scale;
	}
}
