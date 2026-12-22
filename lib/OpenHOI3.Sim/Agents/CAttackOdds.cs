using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The AI's odds of an attack: the damage its units would do over the damage the defenders would do, each side's soft
/// and hard attack weighed by the other's softness and cut by its toughness - ours less what our units are busy
/// defending elsewhere, theirs less how their own attacks elsewhere are going - in thousandths. The original's
/// <c>CAIUnit::EstimateAttackOdds</c>. See <c>docs/mechanics/moving.md</c>, section 11.4.
/// </summary>
public static class CAttackOdds
{
	private const long Scale = CFixedPoint.Scale;

	private const long NoDefenders = 100 * Scale;

	private const long NoDamage = 50 * Scale;

	private const long MostElsewhere = 4 * Scale;

	private const long NoOdds = 10;

	/// <summary>
	/// What a unit's attack is worth to the odds at the least, under an enhanced game's fix <c>ai_odds_as_battle</c>: the
	/// smallest figure there is, each term of the product having its own floor of a hundredth.
	/// </summary>
	private const long LeastWeight = 1;

	private const long Percent = 100;

	private const long MostChanceToAvoid = 99 * Scale;

	public static long Of(CGameState state, IReadOnlyList<CUnit> ours, IReadOnlyList<CUnit> theirs, CProvince target,
		bool followCombats = true)
	{
		if (ours.Count < 1)
		{
			return 0;
		}
		if (theirs.Count < 1)
		{
			return NoDefenders;
		}
		var provinces = new HashSet<int>();
		long ourBrigades = 0;
		foreach (CUnit unit in ours)
		{
			provinces.Add(unit.Location);
			ourBrigades += unit.SubUnits.Count;
		}
		long theirBrigades = 0;
		var theirProvinces = new HashSet<int>();
		foreach (CUnit unit in theirs)
		{
			theirBrigades += unit.SubUnits.Count;
			theirProvinces.Add(unit.Location);
		}
		Side(state, ours, ours, attacking: true, target, followCombats, ourBrigades, provinces.Count,
			out long softOurs, out long hardOurs, out long softnessOurs, out long toughOurs, out _, out long metOurs);
		Side(state, theirs, ours, attacking: false, target, followCombats, theirBrigades - 3 * provinces.Count, provinces.Count,
			out long softTheirs, out long hardTheirs, out long softnessTheirs, out long toughTheirs, out bool theirsNotANumber,
			out long metTheirs);
		if (state.Rules.Has(Rules.EFix.AiOddsAsBattle))
		{
			long theirHits = Landed(state, Shots(softTheirs, hardTheirs, softnessOurs), toughOurs * ours.Count, metOurs);
			long ourHits = Landed(state, Shots(softOurs, hardOurs, softnessTheirs), toughTheirs * theirs.Count, metTheirs);
			return theirHits <= 0 ? NoDamage : ourHits * Scale / theirHits;
		}
		long theirDamage = (Scale - toughOurs / 100) * (softTheirs * softnessOurs + hardTheirs * (Scale - softnessOurs)) / Scale / Scale;
		long ourDamage = (Scale - toughTheirs / 100) * (softOurs * softnessTheirs + hardOurs * (Scale - softnessTheirs)) / Scale / Scale;
		// A defender's half that is not a number makes their damage none either, and the original's test of it against nought
		// (comiss, jbe) takes an unordered answer for "not above": the odds of no damage (moving.md, section 11.4).
		if (theirDamage <= 0 || theirsNotANumber)
		{
			return NoDamage;
		}
		return ourDamage * Scale / theirDamage;
	}

	/// <summary>A side's attack that reaches the other, by the other's softness as a battle's shot asks it; none below nought.</summary>
	private static long Shots(long soft, long hard, long softness)
	{
		return System.Math.Max(0, (soft * softness + hard * (Scale - softness)) / Scale);
	}

	/// <summary>
	/// What of a side's shots lands, as a battle has it (<see cref="CLandFire.Hits(CGameState, CUnit, long)"/>): the shots the
	/// other side's defence meets at the better chance to avoid a hit, every shot past it at the worse. In thousandths of a
	/// shot, times a hundred.
	/// </summary>
	private static long Landed(CGameState state, long shots, long defence, long met)
	{
		long beyond = state.Defines[Economy.CManpower.MilitarySection, CLandFire.ChanceToAvoidUndefended].Raw;
		long within = System.Math.Clamp(defence, 0, shots);
		return within * Lands(met) + (shots - within) * Lands(beyond);
	}

	/// <summary>The whole per cent of shots that land against a chance to avoid them, never under one.</summary>
	private static long Lands(long avoid)
	{
		return Percent - System.Math.Clamp(avoid, 0, MostChanceToAvoid) / Scale;
	}

	/// <summary>One side's soft and hard attack, mean softness and mean toughness (defensiveness for defenders), in thousandths; and its units' mean chance to avoid a shot their defence meets, worked out for the fix <c>ai_odds_as_battle</c> alone.</summary>
	private static void Side(CGameState state, IReadOnlyList<CUnit> units, IReadOnlyList<CUnit> attackers, bool attacking,
		CProvince target, bool followCombats, long crowd, int enemyProvinces, out long soft, out long hard, out long softness,
		out long tough, out bool notANumber, out long met)
	{
		soft = 0;
		hard = 0;
		softness = 0;
		tough = 0;
		met = 0;
		notANumber = false;
		// An enhanced game's fix ai_odds_fresh_defence: a unit no battle is working out has its defence product made here,
		// for the battle weighed, where the original reads what its last battle left - nought before its first.
		bool fresh = state.Rules.Has(Rules.EFix.AiOddsFreshDefence);
		// An enhanced game's fix ai_odds_as_battle: the battle's own terms multiplied as it multiplies them, each leaving a
		// hundredth at the least. The original adds them up, so that a fort of many levels leaves less than nought, which more
		// units make worse, or is outweighed by experience, combined arms and a leader, which in the battle only add to the
		// little it leaves.
		bool asBattle = state.Rules.Has(Rules.EFix.AiOddsAsBattle);
		CCombatModifiers.Setting? setting = null;
		foreach (CUnit unit in units)
		{
			long engagement = attacking ? Pinned(unit, followCombats) : Elsewhere(state, unit, target, followCombats);
			long model = asBattle ? 0 : attacking
				? CAiCombatModel.Attack(state, unit, target, crowd, enemyProvinces)
				: CAiCombatModel.Defence(state, unit, crowd, enemyProvinces);
			if (model == CAiCombatModel.NotANumber)
			{
				notANumber = true;
				model = 0;
			}
			long worth = engagement + model;
			long defence = 0;
			if (asBattle)
			{
				setting ??= CAiCombatModel.Setting(state, units, attacking, target, crowd, enemyProvinces,
					!attacking && CCombatModifiers.FromTheSea(state, attackers));
				// By day: the odds are of a battle of days, where the original's terms leave the night out too.
				(long product, defence) = CCombatModifiers.DayProducts(state, target, unit, attacking, setting.Value);
				worth = System.Math.Max(engagement * product / Scale, LeastWeight);
			}
			met += asBattle ? CLandFire.ChanceToAvoidMet(state, unit) : 0;
			long weight = MeanMillionths(unit, strength: true) * MeanMillionths(unit, strength: false) / Million * worth / Scale;
			CCountry? owner = state.Country(unit.Owner);
			long softBonus = owner?.Modifier[CUnitTotals.SoftAttack].Raw ?? 0;
			long hardBonus = owner?.Modifier[CUnitTotals.HardAttack].Raw ?? 0;
			soft += (Scale + softBonus) * CUnitTotals.Sum(unit, CUnitTotals.SoftAttack).Raw / Scale * weight / Million;
			hard += (Scale + hardBonus) * CUnitTotals.Sum(unit, CUnitTotals.HardAttack).Raw / Scale * weight / Million;
			softness += CUnitTotals.AverageSoftness(unit).Raw;
			// A unit no battle has worked out yet has defence products of nought, and so counts no toughness at all;
			// one whose battle is over keeps its last hour's.
			string kind = attacking ? CSubUnitStats.Toughness : CUnitTotals.Defensiveness;
			if (fresh && !(unit.HasCombatProducts && unit.Combats.Count > 0))
			{
				if (!asBattle)
				{
					setting ??= CAiCombatModel.Setting(state, units, attacking, target, crowd, enemyProvinces,
						!attacking && CCombatModifiers.FromTheSea(state, attackers));
					defence = CCombatModifiers.DefenceProduct(state, target, unit, attacking, setting.Value);
				}
				tough += CUnitTotals.Sum(unit, kind).Raw * defence / Scale * unit.LandingDefence.Raw / Scale;
			}
			else if (unit.HasCombatProducts)
			{
				tough += CUnitTotals.Sum(unit, kind).Raw * unit.CombatDefence.Raw / Scale * unit.LandingDefence.Raw / Scale;
			}
		}
		softness /= units.Count;
		tough /= units.Count;
		met /= units.Count;
	}

	/// <summary>A unit of ours defending elsewhere: by the defender's share of each such battle, squared where it is losing.</summary>
	private static long Pinned(CUnit unit, bool followCombats)
	{
		long engagement = Scale;
		if (!followCombats)
		{
			return engagement;
		}
		foreach (CCombat combat in unit.Combats)
		{
			if (!combat.Defender.Units.Contains(unit))
			{
				continue;
			}
			long left = Scale - CCombatShares.AttackerShare(combat);
			engagement = engagement * left / Scale;
			if (left < Scale / 2)
			{
				engagement = engagement * left / Scale;
			}
		}
		return engagement;
	}

	/// <summary>A defender attacking elsewhere: by the odds of its first such battle, at most 4, over 4.</summary>
	private static long Elsewhere(CGameState state, CUnit unit, CProvince target, bool followCombats)
	{
		if (!followCombats)
		{
			return Scale;
		}
		foreach (CCombat combat in unit.Combats)
		{
			if (!combat.Attacker.Units.Contains(unit) || combat.Province == target.Id)
			{
				continue;
			}
			long odds = Of(state, combat.Attacker.Units, combat.Defender.Units, state.Province(combat.Province), false);
			long factor = odds == 0 ? NoOdds : System.Math.Min(odds, MostElsewhere);
			return factor / 4;
		}
		return Scale;
	}

	private const long Million = 1_000_000;

	/// <summary>The mean of its brigades' strength or organisation over a hundred, in millionths: the original's slots 20 and 21 over 100000.</summary>
	private static long MeanMillionths(CUnit unit, bool strength)
	{
		if (unit.SubUnits.Count == 0)
		{
			return 0;
		}
		long sum = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			sum += strength ? brigade.Strength.Raw : brigade.Organisation.Raw;
		}
		return sum / unit.SubUnits.Count * 10;
	}
}
