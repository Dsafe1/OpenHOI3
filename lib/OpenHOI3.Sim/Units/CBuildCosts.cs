using System;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// What a kind of unit costs a country in IC and in days. Upgrades are priced from it,
/// and so is the build queue. See <c>docs/mechanics/upkeep.md</c>, section 6.
/// </summary>
public static class CBuildCosts
{
	/// <summary>The modifier a law or a minister sets: everything cheaper and quicker to build, or dearer and slower.</summary>
	public const string IndustrialEfficiency = "industrial_efficiency";

	/// <summary>What the technology of industrial efficiency adds to it, level by level.</summary>
	public const string TechnologyEfficiency = "ic_efficiency";

	public const string RecruitmentTime = "unit_recruitment_time";

	/// <summary>An ability is measured against this much, as research measures it.</summary>
	private const long AbilityExpected = 5000;

	/// <summary>A point short of that makes a unit a tenth dearer; a point over, a twentieth cheaper.</summary>
	private const long PerPointShort = 100;
	private const long PerPointOver = 50;

	/// <summary>Nothing is ever more than this much cheaper.</summary>
	public const long MostDiscount = 990;

	/// <summary>And nothing is built in less than a twentieth of its time.</summary>
	public const long LeastTime = 50;

	/// <summary>
	/// How much cheaper and quicker a country builds what a practical covers, in
	/// thousandths; below nothing for a country with little of it. Past one point over,
	/// it is the original's rough square root of the surplus that counts.
	/// </summary>
	public static long CategoryDiscount(CCountry country, string category)
	{
		long discount = PracticalDiscount(country, category)
			+ country.Modifier[IndustrialEfficiency].Raw + country.Technology[TechnologyEfficiency].Raw;
		return Math.Min(discount, MostDiscount);
	}

	/// <summary>
	/// The practical's part of <see cref="CategoryDiscount"/>, before the efficiency terms are added and the whole is
	/// held to <see cref="MostDiscount"/>: nothing for a type that names no practical.
	/// </summary>
	public static long PracticalDiscount(CCountry country, string category)
	{
		// A type that names no practical has none to be measured against.
		if (category.Length == 0)
		{
			return 0;
		}
		long counted = Math.Max(0, country.Ability(category).Raw) - AbilityExpected;
		if (counted < 0)
		{
			return counted * PerPointShort / CFixedPoint.Scale;
		}
		if (counted > CFixedPoint.Scale)
		{
			counted = CResearch.RoughSquareRoot(counted);
		}
		return counted * PerPointOver / CFixedPoint.Scale;
	}

	/// <summary>The modifier that speeds or slows the building of a kind of unit.</summary>
	public static string SpeedModifier(CSubUnitType type)
	{
		if (type.Flag("is_rocket"))
		{
			return "rocket_build_speed";
		}
		if (type.Flag("is_armor"))
		{
			return "tank_build_speed";
		}
		return type.Branch switch
		{
			EUnitBranch.Air => "air_build_speed",
			EUnitBranch.Naval => "naval_build_speed",
			_ => "land_build_speed",
		};
	}

	/// <summary>
	/// What the country's technology does to one unit type's build cost, men or time, in thousandths: each of the type's
	/// terms times the country's level of its technology, summed (<see cref="CSubUnitType.BuildTerms"/>).
	/// </summary>
	public static long TypeTerm(CCountry country, CSubUnitType type, Func<CBuildTerm, long> which)
	{
		long term = 0;
		foreach (CBuildTerm each in type.BuildTerms)
		{
			if (country.TechnologyLevels.TryGetValue(each.Technology, out int level))
			{
				term += which(each) * level;
			}
		}
		return term;
	}

	/// <summary>A hundredth dearer and slower for each level the build queue counts.</summary>
	public const long PerLevel = 10;

	/// <summary>
	/// The days the country would take to build this brigade as it is now equipped, in
	/// whole days.
	/// </summary>
	/// <param name="levels">
	/// The levels the brigade holds of all its technologies together, where the build
	/// queue is asking: each makes it a hundredth slower. Upgrades ask with none.
	/// </param>
	public static long BuildTime(CCountry country, CSubUnit subUnit, long levels = 0)
	{
		CSubUnitType type = subUnit.Type;
		long factor = CFixedPoint.Scale + TypeTerm(country, type, term => term.Time) + levels * PerLevel
			+ country.Modifier[RecruitmentTime].Raw - CategoryDiscount(country, type.OnCompletion);
		long speed = CFixedPoint.Scale + country.Modifier[SpeedModifier(type)].Raw;
		long scaled = Math.Max(speed * factor / CFixedPoint.Scale, LeastTime);
		return scaled * subUnit.Stats[CSubUnitStats.BuildTime].Raw / CFixedPoint.Scale / CFixedPoint.Scale;
	}

	/// <summary>
	/// The IC a day the country would pay to build this brigade as it is now equipped,
	/// in thousandths. A reserve costs the share of it that the conscription law leaves.
	/// </summary>
	/// <param name="levels">As for <see cref="BuildTime"/>: each makes it a hundredth dearer.</param>
	public static long BuildCost(CCountry country, CSubUnit subUnit, long levels = 0)
	{
		long multiplier = CFixedPoint.Scale + TypeTerm(country, subUnit.Type, term => term.Cost) + levels * PerLevel
			- CategoryDiscount(country, subUnit.Type.OnCompletion);
		long cost = multiplier * subUnit.Stats[CSubUnitStats.BuildCostIc].Raw / CFixedPoint.Scale;
		if (subUnit.IsReserve)
		{
			cost = (CFixedPoint.Scale + country.Modifier[CUnits.ReservesPenaltySize].Raw) * cost / CFixedPoint.Scale;
		}
		return cost;
	}
}
