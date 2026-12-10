using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// Two figures the AI ranks its divisions by: how much of a garrison one is, 1 to 100 in thousandths; and how it fights
/// on a province's ground, its own terrain figures. The original's slots 88 and 89,
/// <c>CAIUnit::RateUnitAsGarrison</c> and <c>CAIUnit::GetUnitTerrainModifier</c>. See <c>docs/mechanics/moving.md</c>,
/// section 11.3.
///
/// The original's garrison rating is its brigades' score times two less the unit's mean strength share, so the same
/// unit rates up to twice as high when worn. Under an enhanced game's fix <c>garrison_rating</c> it is the brigades'
/// score alone: what a unit is decides it, and its losses do not.
/// </summary>
public static class CUnitRatings
{
	private const long Whole = 1000;

	public static long Garrison(CGameState state, CUnit unit)
	{
		// An enhanced game's attachments are passed over where the unit has any other brigade (CAttachments).
		int n = CAttachments.Counted(unit, out bool skipping);
		if (n < 1)
		{
			return 0;
		}
		long fill = 0;
		long score = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			if (skipping && brigade.Type.IsAttachment)
			{
				continue;
			}
			fill += CFleetRegroup.StrengthShare(state, brigade);
			score += GarrisonScore(brigade.Type);
		}
		// The original's rating grows as the unit is worn, up to twice; an enhanced game's fix garrison_rating leaves that out.
		long worn = state.Rules.Has(Rules.EFix.GarrisonRating) ? Whole : 2 * Whole - fill / n;
		long rating = (score * Whole / n + (2 - n) * 20 * Whole) * worn / Whole;
		return System.Math.Clamp(rating, Whole, 100 * Whole);
	}

	/// <summary>
	/// The same rating in the original's own precision, as its garrison pick compares it: each brigade's strength over its
	/// most added as a single, the mean score, the mean fill and the product each rounded to a single, held between 1 and
	/// 100. Two divisions a thousandth of a share apart rate apart here, where in thousandths they tie
	/// (<c>reversing/findings/FINDINGS-liveread.md</c>, section 35).
	/// </summary>
	public static float GarrisonExact(CGameState state, CUnit unit)
	{
		int n = CAttachments.Counted(unit, out bool skipping);
		if (n < 1)
		{
			return 0;
		}
		float fill = 0;
		int score = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			if (skipping && brigade.Type.IsAttachment)
			{
				continue;
			}
			// Its most as GetMaxStrength gives it, a reserve's less what its law keeps back (FINDINGS-liveread.md, section 38).
			long most = state.Country(unit.Owner) is { } owner ? CUnits.MaxStrength(state, owner, brigade).Raw : brigade.Stats[CSubUnitType.MaxStrength].Raw;
			float share = most <= 0 ? 1f : (float)(brigade.Strength.Raw / 1000.0 / (most / 1000.0));
			fill = (float)((double)fill + share);
			score += GarrisonScore(brigade.Type);
		}
		float mean = (float)((double)score / n);
		float meanFill = (float)((double)fill / n);
		double worn = state.Rules.Has(Rules.EFix.GarrisonRating) ? 1.0 : 2.0 - meanFill;
		float rating = (float)(((double)mean + (2 - n) * 20) * worn);
		return System.Math.Clamp(rating, 1f, 100f);
	}

	/// <summary>An enhanced game's key in a unit's file: what a brigade of the type adds to a unit's garrison score, whole.</summary>
	public const string GarrisonRatingKey = "openhoi_garrison_rating";

	/// <summary>An enhanced game's key in a unit's file: what a brigade of the type adds to a unit's rating for an invasion.</summary>
	public const string InvasionRatingKey = "openhoi_invasion_rating";

	/// <summary>
	/// What a brigade of a type adds to a unit's garrison score: the figure its file gives where an enhanced game's does,
	/// else the original's six, by the named type it is.
	/// </summary>
	public static int GarrisonScore(CSubUnitType type) => type.GarrisonRating ?? type.Named switch
	{
		ENamedType.PoliceBrigade or ENamedType.GarrisonBrigade => 100,
		ENamedType.MilitiaBrigade => 90,
		ENamedType.ParatrooperBrigade or ENamedType.MarineBrigade => 75,
		ENamedType.InfantryBrigade => 20,
		ENamedType.BergsjaegerBrigade => 10,
		_ => 1,
	};

	/// <summary>
	/// What a brigade of a type adds to a unit's rating for an invasion: the figure its file gives where an enhanced
	/// game's does; else the original's for a type it names - a marine 100, infantry 50, police, garrisons, militia and a
	/// headquarters 1; or null for any other, whose share is worked from its figures.
	/// </summary>
	public static double? InvasionScore(CSubUnitType type)
	{
		if (type.InvasionRating is { } given)
		{
			return given.Raw / 1000.0;
		}
		return type.Named switch
		{
			ENamedType.MarineBrigade => 100.0,
			ENamedType.InfantryBrigade => 50.0,
			ENamedType.PoliceBrigade or ENamedType.GarrisonBrigade or ENamedType.MilitiaBrigade or ENamedType.HqBrigade => 1.0,
			_ => null,
		};
	}

	/// <summary>
	/// How fit a unit is to land on an enemy's coast, 0 to 100: its brigades' mean strength share, times their mean weight
	/// by type - a marine 100, infantry 50, police, garrisons, militia and a headquarters 1, any other (22 less its
	/// type's transport weight) times (its amphibious attack and 1) - times a quarter of its brigades; held to 100. In
	/// single precision as the original's <c>CAIUnit::RateUnitForInvasion</c>, read whole on the listing 2026-11-28 (<c>moving.md</c>,
	/// section 15). The type's figures are its file's, not the brigade's after technology, as the original reads them off
	/// the unit database.
	/// </summary>
	public static float Fitness(CGameState state, CUnit unit)
	{
		int count = CAttachments.Counted(unit, out bool skipping);
		if (count < 1)
		{
			return 0f;
		}
		float shares = 0f;
		float weights = 0f;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			if (skipping && brigade.Type.IsAttachment)
			{
				continue;
			}
			float strength = (float)(brigade.Strength.Raw / 1000.0);
			float most = state.Country(unit.Owner) is { } owner
				? (float)(CUnits.MaxStrength(state, owner, brigade).Raw / 1000.0)
				: (float)(brigade.Stats[CSubUnitType.MaxStrength].Raw / 1000.0);
			shares = strength / most + shares;
			weights = (float)(InvasionScore(brigade.Type) is { } named
				? weights + named
				: (double)(float)(22.0 - (float)(brigade.Type.Stats[CSubUnitType.TransportWeight].Raw / 1000.0))
					* ((double)(float)(AmphibiousAttack(brigade.Type) / 1000.0) + 1.0) + weights);
		}
		float fitness = shares / count * (weights / count) * (float)(count * 0.25);
		return fitness > 100.0 ? 100f : fitness;
	}

	/// <summary>A type's attack in its <c>amphibious</c> block, in thousandths; nought with none.</summary>
	private static long AmphibiousAttack(CSubUnitType type)
	{
		return type.Stats.Adjusters.TryGetValue(Combat.CCombatModifiers.AmphibiousAdjuster, out CModifier? figures)
			? figures["attack"].Raw
			: 0;
	}

	/// <summary>
	/// Attacking, its attack and movement on the province's ground; otherwise its defence there, and the same attack and
	/// movement again where a land neighbour is held by a war candidate - the neighbour's own ground never read.
	///
	/// Under an enhanced game's fix <c>ai_terrain_neighbour</c> that second term is read on the neighbour's ground, which
	/// is the ground it would attack into: the best of such neighbours', and nothing for one with no terrain.
	/// </summary>
	public static long Terrain(CGameState state, CCountry country, CProvince province, CUnit unit, bool attacking)
	{
		if (province.Terrain is not { } terrain)
		{
			return 0;
		}
		// Inside the country's own pass the unit's figures on a ground are worked out once (CUnitAiPassKept.Ground): the
		// line's fill rates each unit for every position it weighs.
		CUnitAiPassKept? kept = CUnitAiPassKept.For(country);
		(long attack, long movement, long figure) = kept is not null ? kept.Ground(unit, terrain) : Ground(unit, terrain);
		if (attacking)
		{
			return attack + movement;
		}
		bool theirGround = state.Rules.Has(Rules.EFix.AiTerrainNeighbour);
		long? best = null;
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable)
			{
				continue;
			}
			CProvince beside = state.Province(edge.To);
			if (!beside.IsSea && beside.Controller is { } holder && CFrontWorthy.IsWarCandidate(state, country, holder))
			{
				if (!theirGround)
				{
					return figure + attack + movement;
				}
				long into = 0;
				if (beside.Terrain is { } ground)
				{
					(long theirAttack, long theirMovement, _) = kept is not null ? kept.Ground(unit, ground) : Ground(unit, ground);
					into = theirAttack + theirMovement;
				}
				best = best is { } so ? System.Math.Max(so, into) : into;
			}
		}
		return figure + (best ?? 0);
	}

	/// <summary>The unit's attack, movement and defence on a ground, each the mean of its brigades' terrain figures.</summary>
	public static (long Attack, long Movement, long Defence) Ground(CUnit unit, CTerrain terrain)
	{
		return (Mean(unit, terrain.Name, "attack"), Mean(unit, terrain.Name, "movement"), Mean(unit, terrain.Name, "defence"));
	}

	private static long Mean(CUnit unit, string adjuster, string key)
	{
		if (unit.SubUnits.Count == 0)
		{
			return 0;
		}
		long sum = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			if (brigade.Stats.Adjusters.TryGetValue(adjuster, out CModifier? figures))
			{
				sum += figures[key].Raw;
			}
		}
		return sum / unit.SubUnits.Count;
	}
}
