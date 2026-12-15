using System;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// One side's hour of shooting at sea: its positioning creeps up, and then each ship in
/// turn picks a target, fires at it, and closes its distance or opens it; last, the
/// fleets that are breaking away count an hour more. Every roll is the game's own, in
/// the original's order. See <c>docs/mechanics/navalcombat.md</c>, section 5.
/// </summary>
public static class CNavalFire
{
	public const string SeaAttack = "sea_attack";
	public const string MaximumSpeed = "maximum_speed";
	public const string OrganisationDice = "NAVAL_COMBAT_ORG_DICE_SIZE";
	public const string StrengthDice = "NAVAL_COMBAT_STR_DICE_SIZE";
	public const string CriticalChance = "NAVAL_COMBAT_CRITICAL_HIT_DAMAGE_CHANCE";
	public const string CriticalDamage = "NAVAL_COMBAT_CRITICAL_HIT_DAMAGE_MUL";
	public const string StrengthDamage = "NAVAL_COMBAT_STR_DAMAGE_MODIFIER";
	public const string OrganisationDamage = "NAVAL_COMBAT_ORG_DAMAGE_MODIFIER";
	public const string AvoidChance = "CHANCE_TO_AVOID_HIT_AT_NO_DEF";

	/// <summary>A ship's own figure of defence against ships, which the original loads, shows and never uses.</summary>
	public const string SeaDefence = "sea_defence";

	/// <summary>
	/// An enhanced game's define, in the section <c>military</c>: the chance in a hundred that a shot a ship can still
	/// meet with its defence is avoided, under the fix <c>sea_defence_counts</c>. Where a mod gives none it is the land
	/// battle's <c>BASE_CHANCE_TO_AVOID_HIT</c>.
	/// </summary>
	public const string DefendedAvoidChance = "OPENHOI_SEA_CHANCE_TO_AVOID_HIT";

	/// <summary>How many times a crowded enemy's penalty goes onto each of the two dice.</summary>
	private const long OrganisationDiceForPenalty = 5000;
	private const long StrengthDiceForPenalty = 3000;

	/// <summary>No shot is avoided more surely than this.</summary>
	private const long MostAvoidChance = 99000;

	/// <summary>What the strength a convoy's ship takes off a raider is divided by, in thousandths: eighty.</summary>
	private const long ConvoyStrengthDivisor = 80000;

	public static void Attack(CGameState state, CCombat combat, CCombatSide side)
	{
		if (state.CombatTrace is { } trace)
		{
			var ships = new System.Collections.Generic.List<string>();
			foreach (CUnit sailing in side.Units)
			{
				foreach (CSubUnit ship in sailing.SubUnits)
				{
					ships.Add($"{ship.Id}:{ship.CombatAttack.Raw},{ship.CombatDefence.Raw},{ship.Strength.Raw}/{ship.Organisation.Raw},{ship.Distance.Raw}");
				}
			}
			trace($"NAVSIDE atk={(side.IsAttacker ? 1 : 0)} pos={side.Positioning.Raw} draws={state.Random.Draws} ships={string.Join(" ", ships)}");
		}
		CCombatSide other = combat.Other(side);
		CTraitGain.BankHour(state, side);
		CCombatPractical.Naval(state, side);
		Creep(state, side);
		long theirPenalty = CNavalBattle.StackingPenalty(state, other);
		long ourSpeed = AverageSpeed(side);
		// An enhanced game's fix sea_defence_counts: a ship meets as many of the hour's shots as its defence is whole, as a
		// unit does on land, each of those avoided at the better chance. The shots it has met are counted here and kept
		// nowhere: this side fires once an hour.
		System.Collections.Generic.Dictionary<CSubUnit, long>? met = state.Rules.Chooses(Rules.EChoice.SeaDefenceCounts)
			? new System.Collections.Generic.Dictionary<CSubUnit, long>()
			: null;

		foreach (CUnit fleet in side.Units)
		{
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				CSubUnit? target = null;
				if (ship.Stats[SeaAttack].Raw == 0 || ship.Organisation.Raw < 1)
				{
					ship.TargetId = 0;
				}
				else
				{
					target = CNavalTargets.Pick(state, combat, side, other, ship);
					if (target is not null)
					{
						Fire(state, combat, side, fleet, ship, target, theirPenalty, met);
					}
				}
				Move(state, fleet, ship, target is not null, ourSpeed, other);
			}
		}
		CNavalDisengage.CountHour(state, combat, side);
	}

	/// <summary>
	/// A side's positioning comes up a step an hour while it is under what the side can
	/// hold, which its leader's skill raises as it raises the positioning itself.
	/// </summary>
	private static void Creep(CGameState state, CCombatSide side)
	{
		long cap = Math.Max(CNavalBattle.Base(side) - CNavalBattle.StackingPenalty(state, side),
			CNavalBattle.LeastPositioningCap);
		if (side.Positioning.Raw < cap)
		{
			side.Positioning = new CFixedPoint(side.Positioning.Raw + CNavalBattle.PositioningStep);
		}
	}

	/// <summary>
	/// The average speed of the ships of a side's fleets that are not breaking away:
	/// what a ship closes faster by, where the enemy's is the greater.
	/// </summary>
	public static long AverageSpeed(CCombatSide side)
	{
		long speed = 0;
		long ships = 0;
		foreach (CUnit fleet in side.Units)
		{
			if (fleet.Disengage < 1)
			{
				foreach (CSubUnit ship in fleet.SubUnits)
				{
					speed += ship.Stats[MaximumSpeed].Raw;
				}
				ships += fleet.SubUnits.Count * (long)CFixedPoint.Scale;
			}
		}
		return ships > 0 ? speed * CFixedPoint.Scale / ships : speed;
	}

	/// <summary>
	/// Whether a ship can still meet a shot with its defence this hour, and the shot spent where it can: its
	/// <c>sea_defence</c> by what the hour made of its defence (<see cref="CDefendedShots.Meets"/>).
	/// </summary>
	public static bool Meets(CSubUnit target, System.Collections.Generic.Dictionary<CSubUnit, long> met, int spare)
	{
		return CDefendedShots.Meets(target, target.Stats[SeaDefence].Raw * target.CombatDefence.Raw / CFixedPoint.Scale, met, spare);
	}

	/// <summary>
	/// One ship's shots of the hour at the target it picked. <paramref name="met"/> is what each ship of the other side
	/// has met of this side's shots so far, under the fix <c>sea_defence_counts</c>, and null without it.
	/// </summary>
	private static void Fire(CGameState state, CCombat combat, CCombatSide side, CUnit fleet, CSubUnit ship,
		CSubUnit target, long theirPenalty, System.Collections.Generic.Dictionary<CSubUnit, long>? met)
	{
		CDefines defines = state.Defines;
		string military = CManpower.MilitarySection;
		long better = met is null
			? 0
			: Math.Min(defines[military, defines.Has(military, DefendedAvoidChance) ? DefendedAvoidChance : CLandFire.ChanceToAvoid].Raw,
				MostAvoidChance);
		long attack = ship.Stats[SeaAttack].Raw;
		// A raider shoots at a convoy with what it has for convoys.
		if (combat.IsConvoyBattle && side.IsAttacker)
		{
			attack = ship.Stats[CConvoyRaid.ConvoyAttack].Raw;
		}
		if (CShipCensus.IsSubmarine(target))
		{
			attack = ship.Stats[CNavalTargets.SubAttack].Raw
				* (CFixedPoint.Scale + CCommandReach.Effect(state, fleet, ETraitEffect.SubmarineAttack)) / CFixedPoint.Scale;
		}
		long figure = ship.CombatAttack.Raw * attack / CFixedPoint.Scale;
		long shots = figure / CFixedPoint.Scale;
		if (state.Random.Next(100) < figure % CFixedPoint.Scale * 100000 / CFixedPoint.Scale / CFixedPoint.Scale)
		{
			shots++;
		}

		for (; shots > 0; shots--)
		{
			if (target.Strength.Raw - target.PendingStrengthDamage < 0)
			{
				break;
			}
			int organisationDie = Die(state, defines[CManpower.MilitarySection, OrganisationDice].Raw,
				OrganisationDiceForPenalty, theirPenalty);
			int strengthDie = Die(state, defines[CManpower.MilitarySection, StrengthDice].Raw,
				StrengthDiceForPenalty, theirPenalty);
			int spare = state.Random.Next();               // a draw the original makes and does not read - but the fix, for the defence's part

			long avoid = met is not null && Meets(target, met, spare)
				? better
				: Math.Min(defines[CManpower.MilitarySection, AvoidChance].Raw, MostAvoidChance);
			if (state.Random.Next(100) < avoid / CFixedPoint.Scale)
			{
				continue;
			}
			long organisation = (state.Random.Next(organisationDie) + 1) * (long)CFixedPoint.Scale;
			long strength = (state.Random.Next(strengthDie) + 1) * (long)CFixedPoint.Scale;
			if (state.Random.Next(100) < defines[CManpower.MilitarySection, CriticalChance].Raw / CFixedPoint.Scale)
			{
				strength = defines[CManpower.MilitarySection, CriticalDamage].Raw * strength / CFixedPoint.Scale;
			}
			long hull = target.Stats[CNavalBattle.Hull].Raw;
			if (hull > 0)
			{
				strength = strength * CFixedPoint.Scale / hull;
				organisation = organisation * CFixedPoint.Scale / hull;
			}
			strength = defines[CManpower.MilitarySection, StrengthDamage].Raw * strength / CFixedPoint.Scale;
			organisation = defines[CManpower.MilitarySection, OrganisationDamage].Raw * organisation / CFixedPoint.Scale;
			// A convoy's ships hardly hurt a raider and rattle it twice as much.
			if (combat.IsConvoyBattle && !side.IsAttacker)
			{
				strength = strength * CFixedPoint.Scale / ConvoyStrengthDivisor;
				organisation *= 2;
			}

			target.PendingOrganisationDamage += organisation;
			target.PendingStrengthDamage += strength;
			CDamageTrace.Shot(state, combat, fleet, target, strength, organisation);
			if (target.Strength.Raw - target.PendingStrengthDamage < 0)
			{
				target.SunkById = ship.Id;
				if (target.IsPride)
				{
					Events.COnActions.PrideSunk(state, target, ship);
				}
			}
		}
	}

	/// <summary>
	/// How many sides one of a shot's two dice has: the define's, and so many more for
	/// the enemy's stacking penalty, with what is left of that a chance of one more.
	/// </summary>
	private static int Die(CGameState state, long define, long forPenalty, long theirPenalty)
	{
		long extra = forPenalty * theirPenalty / CFixedPoint.Scale;
		long sides = define / CFixedPoint.Scale + extra / CFixedPoint.Scale;
		if (state.Random.Next(100) < 100000 * (extra % CFixedPoint.Scale) / CFixedPoint.Scale / CFixedPoint.Scale)
		{
			sides++;
		}
		return (int)sides;
	}

	/// <summary>
	/// The ship closes on the enemy or draws away from him. One with a target comes in to
	/// half its reach at a quarter of its speed; one with none comes in at its whole
	/// speed; one whose fleet has a carrier holds off; and a ship that is spent, or whose
	/// fleet is breaking away, opens the distance by half its speed over its hull.
	/// </summary>
	private static void Move(CGameState state, CUnit fleet, CSubUnit ship, bool hasTarget, long ourSpeed,
		CCombatSide other)
	{
		long speed = ship.Stats[MaximumSpeed].Raw * CFixedPoint.Scale / 2000;
		long distance;
		if (fleet.Disengage < 1 && ship.Organisation.Raw > 0)
		{
			foreach (CSubUnit mate in fleet.SubUnits)
			{
				if (CShipCensus.IsCarrier(mate))
				{
					speed = 0;
					break;
				}
			}
			if (hasTarget)
			{
				if (ship.Distance.Raw <= CNavalTargets.ReachNow(state, ship) * CFixedPoint.Scale / 2000)
				{
					speed = 0;
				}
				speed = speed * CFixedPoint.Scale / 2000;
			}
			else
			{
				speed = speed * 2000 / CFixedPoint.Scale;
			}
			long theirSpeed = AverageSpeed(other);
			if (theirSpeed > ourSpeed)
			{
				speed += theirSpeed - ourSpeed;
			}
			distance = ship.Distance.Raw - speed;
		}
		else
		{
			long hull = ship.Stats[CNavalBattle.Hull].Raw;
			distance = ship.Distance.Raw + (hull == 0 ? 0 : speed * CFixedPoint.Scale / hull);
		}
		ship.Distance = new CFixedPoint(Math.Max(distance, CNavalBattle.NearestDistance));
	}
}
