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
		long ourSpeed = AverageSpeed(state, side);
		// An enhanced game's speed_positioning, worked out for this hour's picks.
		side.SpeedPositioning = new CFixedPoint(CNavalManoeuvre.SpeedPositioning(state, side, other));
		// An enhanced game's fix sea_defence_counts: a ship meets as many of the hour's shots as its defence is whole, as a
		// unit does on land, each of those avoided at the better chance. The shots it has met are counted here and kept
		// nowhere: this side fires once an hour.
		System.Collections.Generic.Dictionary<CSubUnit, long>? met = state.Rules.Chooses(Rules.EChoice.SeaDefenceCounts)
			? new System.Collections.Generic.Dictionary<CSubUnit, long>()
			: null;
		// An enhanced game's torpedo defence: the torpedo shots each ship has met this hour, counted apart from the guns'.
		var torpedoesMet = new System.Collections.Generic.Dictionary<CSubUnit, long>();

		foreach (CUnit fleet in side.Units)
		{
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				CSubUnit? target = null;
				// An enhanced game's ship with torpedoes and no guns picks a target as one with guns does.
				bool armed = ship.Stats[SeaAttack].Raw != 0 || CNavalWeapons.HasTorpedoes(state, side, ship);
				if (!armed || ship.Organisation.Raw < 1)
				{
					ship.TargetId = 0;
				}
				else
				{
					target = CNavalTargets.Pick(state, combat, side, other, ship);
					if (target is not null)
					{
						// An enhanced game's ship with torpedoes may have picked a target its guns do not reach
						// (CNavalTargets.Collect), and its guns hold their fire at it. Any other ship fires as the original's
						// does, at a target it kept from the hour before however far off.
						if (!CNavalWeapons.HasTorpedoes(state, side, ship)
							|| ship.Distance.Raw + target.Distance.Raw <= CNavalTargets.ReachNow(state, ship))
						{
							Fire(state, combat, side, fleet, ship, target, theirPenalty, met);
						}
						if (CNavalWeapons.WantsTorpedoes(state, side, ship, target)
							&& CNavalWeapons.InTorpedoRange(state, side, ship, target))
						{
							FireTorpedoes(state, combat, side, fleet, ship, target, theirPenalty, torpedoesMet);
						}
					}
				}
				// One with torpedoes left closes on a target out of their range, where a gun alone would hold.
				bool closing = target is not null && CNavalWeapons.WantsTorpedoes(state, side, ship, target)
					&& !CNavalWeapons.InTorpedoRange(state, side, ship, target);
				Move(state, side, fleet, ship, target is not null, ourSpeed, other, closing);
			}
		}
		CNavalDisengage.CountHour(state, combat, side);
	}

	/// <summary>
	/// An enhanced game's tactics at sea: a hit's damage, as rolled, made more by what the two sides' tactics add to the
	/// damage of this side's hits - their <c>attacker</c> for the attacking side, their <c>defender</c> for the
	/// defending - as a land battle's are (<see cref="CCombatTactics.SumEffects"/>), never below nought, where a land
	/// battle's may go below. Nothing without tactics, so a
	/// faithful game's figure is the original's. <c>docs/mechanics/navalcombat.md</c>, section 3.1.
	/// </summary>
	public static long ByTactics(CCombat combat, CCombatSide side, long damage)
	{
		long added = (side.IsAttacker ? combat.TacticAttacker : combat.TacticDefender).Raw;
		return added == 0 ? damage : damage * Math.Max(0, CFixedPoint.Scale + added) / CFixedPoint.Scale;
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
	public static long AverageSpeed(CGameState state, CCombatSide side)
	{
		long speed = 0;
		long ships = 0;
		foreach (CUnit fleet in side.Units)
		{
			if (fleet.Disengage < 1)
			{
				foreach (CSubUnit ship in fleet.SubUnits)
				{
					speed += CNavalManoeuvre.Speed(state, ship);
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
		// An enhanced game's openhoi_capital_attack: a share more for a capital ship that is no carrier.
		if (CShipCensus.IsCapital(ship) && !CShipCensus.IsCarrier(ship))
		{
			attack = attack * (CFixedPoint.Scale + CCommandReach.EnhancedEffect(state, fleet, ETraitEffect.OpenhoiCapitalAttack))
				/ CFixedPoint.Scale;
		}
		// A raider shoots at a convoy with what it has for convoys.
		if (combat.IsConvoyBattle && side.IsAttacker)
		{
			attack = CConvoyRaid.ShipConvoyAttack(state, fleet, ship);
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
		// The fleet's openhoi_gun_hit_chance and the ship's own.
		long gunnery = CCommandReach.EnhancedEffect(state, fleet, ETraitEffect.OpenhoiGunHitChance)
			+ CNavalWeapons.ShipFigure(state, ship, CNavalWeapons.GunHitChance);
		// An enhanced game's gun_critical_risk: the target's country's points on the critical chance, for a ship of its
		// carrying torpedoes.
		long risk = CNavalWeapons.IsTorpedoShip(state, target) && target.Unit is { } targetFleet
			? CNavalWeapons.CountryFigure(state, targetFleet.FiguresOwner, CNavalWeapons.GunCriticalRiskKind)
			: 0;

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
			// An enhanced game's openhoi_gun_hit_chance takes points off, never below nought.
			avoid = Math.Max(0, avoid - gunnery);
			if (state.Random.Next(100) < avoid / CFixedPoint.Scale)
			{
				continue;
			}
			long organisation = (state.Random.Next(organisationDie) + 1) * (long)CFixedPoint.Scale;
			long strength = (state.Random.Next(strengthDie) + 1) * (long)CFixedPoint.Scale;
			if (state.Random.Next(100) < (defines[CManpower.MilitarySection, CriticalChance].Raw + risk) / CFixedPoint.Scale)
			{
				strength = defines[CManpower.MilitarySection, CriticalDamage].Raw * strength / CFixedPoint.Scale;
			}
			strength = ByTactics(combat, side, strength);
			organisation = ByTactics(combat, side, organisation);
			long hull = target.Stats[CNavalBattle.Hull].Raw;
			if (hull > 0)
			{
				strength = strength * CFixedPoint.Scale / hull;
				organisation = organisation * CFixedPoint.Scale / hull;
			}
			strength = defines[CManpower.MilitarySection, StrengthDamage].Raw * strength / CFixedPoint.Scale;
			organisation = defines[CManpower.MilitarySection, OrganisationDamage].Raw * organisation / CFixedPoint.Scale;
			// An enhanced game's armour: a shooter whose piercing is below the target's armour has a share of each taken off.
			if (CNavalWeapons.Deflects(state, ship, target))
			{
				strength = CNavalWeapons.Deflected(state, strength, CNavalWeapons.DeflectionStrength);
				organisation = CNavalWeapons.Deflected(state, organisation, CNavalWeapons.DeflectionOrganisation);
			}
			// A convoy's ships hardly hurt a raider and rattle it twice as much.
			if (combat.IsConvoyBattle && !side.IsAttacker)
			{
				strength = strength * CFixedPoint.Scale / ConvoyStrengthDivisor;
				organisation *= 2;
			}

			strength = Controlled(state, target, strength);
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
	/// An enhanced game's torpedoes: one ship's torpedo shots of the hour at the target its guns fired at, in its torpedo
	/// range, the round counted once for it. Their own dice and critical hit where the defines give them, the gun's
	/// where not; the target's torpedo defence met as its sea defence is, counted apart; the hull counting less by
	/// <see cref="CNavalWeapons.HullIgnored"/>; no armour. See <c>docs/mechanics/navalcombat.md</c>, section 5.1.
	/// </summary>
	/// <summary>
	/// A hit's strength after an enhanced game's <c>openhoi_damage_reduction</c> of the target's fleet: that share off,
	/// never more than all of it.
	/// </summary>
	private static long Controlled(CGameState state, CSubUnit target, long strength)
	{
		if (target.Unit is not { } fleet)
		{
			return strength;
		}
		long reduction = Math.Clamp(CCommandReach.EnhancedEffect(state, fleet, ETraitEffect.OpenhoiDamageReduction), 0, CFixedPoint.Scale);
		return strength * (CFixedPoint.Scale - reduction) / CFixedPoint.Scale;
	}

	private static void FireTorpedoes(CGameState state, CCombat combat, CCombatSide side, CUnit fleet, CSubUnit ship,
		CSubUnit target, long theirPenalty, System.Collections.Generic.Dictionary<CSubUnit, long> met)
	{
		CDefines defines = state.Defines;
		string military = CManpower.MilitarySection;
		side.TorpedoRounds[ship] = side.TorpedoRounds.TryGetValue(ship, out int fired) ? fired + 1 : 1;

		long figure = ship.CombatAttack.Raw * ship.Stats[CNavalWeapons.TorpedoAttack].Raw / CFixedPoint.Scale;
		long shots = figure / CFixedPoint.Scale;
		if (state.Random.Next(100) < figure % CFixedPoint.Scale * 100000 / CFixedPoint.Scale / CFixedPoint.Scale)
		{
			shots++;
		}

		long Either(string torpedo, string gun) =>
			CNavalWeapons.Define(state, torpedo) is > 0 and var own ? own : defines[military, gun].Raw;
		long organisationDefine = Either(CNavalWeapons.OrganisationDice, OrganisationDice);
		long strengthDefine = Either(CNavalWeapons.StrengthDice, StrengthDice);
		// The firing country's torpedo_hit_chance, and its fleet's and its own openhoi_torpedo_hit_chance, take points off
		// both, never below nought.
		long sharper = CNavalWeapons.CountryFigure(state, fleet.FiguresOwner, CNavalWeapons.HitChanceKind)
			+ CCommandReach.EnhancedEffect(state, fleet, ETraitEffect.OpenhoiTorpedoHitChance)
			+ CNavalWeapons.ShipFigure(state, ship, CNavalWeapons.TorpedoHitChance);
		// The target's fleet's openhoi_torpedo_avoid_chance gives points back, to the most a chance may be.
		long screened = target.Unit is { } screen ? CCommandReach.EnhancedEffect(state, screen, ETraitEffect.OpenhoiTorpedoAvoidChance) : 0;
		long better = Math.Clamp(Math.Min(CNavalWeapons.DefineOr(state, CNavalWeapons.AvoidChance, CLandFire.ChanceToAvoid), MostAvoidChance) - sharper + screened,
			0, MostAvoidChance);
		long flat = Math.Clamp(Math.Min(CNavalWeapons.DefineOr(state, CNavalWeapons.AvoidChanceAtNoDefence, AvoidChance), MostAvoidChance) - sharper + screened,
			0, MostAvoidChance);
		long defence = target.Stats[CNavalWeapons.TorpedoDefence].Raw * target.CombatDefence.Raw / CFixedPoint.Scale;
		long ignored = Math.Clamp(CNavalWeapons.Define(state, CNavalWeapons.HullIgnored), 0, CFixedPoint.Scale);
		long hull = target.Stats[CNavalBattle.Hull].Raw * (CFixedPoint.Scale - ignored) / CFixedPoint.Scale;
		// The firing country's torpedo_critical_chance and torpedo_critical_damage add to the two defines.
		long criticalChance = CNavalWeapons.Define(state, CNavalWeapons.CriticalChance)
			+ CNavalWeapons.CountryFigure(state, fleet.FiguresOwner, CNavalWeapons.CriticalChanceKind);
		long criticalDamage = CNavalWeapons.Define(state, CNavalWeapons.CriticalDamage)
			+ CNavalWeapons.CountryFigure(state, fleet.FiguresOwner, CNavalWeapons.CriticalDamageKind);

		for (; shots > 0; shots--)
		{
			if (target.Strength.Raw - target.PendingStrengthDamage < 0)
			{
				break;
			}
			int organisationDie = Die(state, organisationDefine, OrganisationDiceForPenalty, theirPenalty);
			int strengthDie = Die(state, strengthDefine, StrengthDiceForPenalty, theirPenalty);
			int spare = state.Random.Next();
			long avoid = CDefendedShots.Meets(target, defence, met, spare) ? better : flat;
			if (state.Random.Next(100) < avoid / CFixedPoint.Scale)
			{
				continue;
			}
			long organisation = (state.Random.Next(Math.Max(organisationDie, 1)) + 1) * (long)CFixedPoint.Scale;
			long strength = (state.Random.Next(Math.Max(strengthDie, 1)) + 1) * (long)CFixedPoint.Scale;
			if (state.Random.Next(100) < criticalChance / CFixedPoint.Scale)
			{
				strength = criticalDamage * strength / CFixedPoint.Scale;
			}
			strength = ByTactics(combat, side, strength);
			organisation = ByTactics(combat, side, organisation);
			if (hull > 0)
			{
				strength = strength * CFixedPoint.Scale / hull;
				organisation = organisation * CFixedPoint.Scale / hull;
			}
			strength = defines[military, StrengthDamage].Raw * strength / CFixedPoint.Scale;
			organisation = defines[military, OrganisationDamage].Raw * organisation / CFixedPoint.Scale;

			strength = Controlled(state, target, strength);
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
	private static void Move(CGameState state, CCombatSide side, CUnit fleet, CSubUnit ship, bool hasTarget, long ourSpeed,
		CCombatSide other, bool closingForTorpedoes = false)
	{
		long speed = CNavalManoeuvre.Speed(state, ship) * CFixedPoint.Scale / 2000;
		long distance;
		if (fleet.Disengage < 1 && ship.Organisation.Raw > 0)
		{
			if (CNavalManoeuvre.HoldsAsCarrierFleet(state, fleet, other))
			{
				// An enhanced game's carriers_keep_distance moves the fleet by its speed against the enemy's; the
				// original's stands where it is.
				if (CNavalManoeuvre.CarrierFleetStep(state, fleet, ship, AverageSpeed(state, other)) is { } step)
				{
					ship.Distance = new CFixedPoint(Math.Max(ship.Distance.Raw + step, CNavalBattle.NearestDistance));
					return;
				}
				speed = 0;
			}
			// An enhanced game's naval_roles: a screen whose torpedoes are spent pulls back by a quarter of its speed to its
			// share of its reach, and holds there.
			if (hasTarget && CNavalManoeuvre.IsSpentScreen(state, side, ship))
			{
				long withdraw = CNavalManoeuvre.WithdrawTo(state, ship);
				if (ship.Distance.Raw < withdraw)
				{
					ship.Distance = new CFixedPoint(Math.Min(withdraw, ship.Distance.Raw + speed * CFixedPoint.Scale / 2000));
				}
				return;
			}
			if (hasTarget)
			{
				if (!closingForTorpedoes && ship.Distance.Raw <= CNavalManoeuvre.HoldAt(state, ship))
				{
					speed = 0;
				}
				speed = speed * CFixedPoint.Scale / 2000;
			}
			else
			{
				speed = speed * 2000 / CFixedPoint.Scale;
			}
			long theirSpeed = AverageSpeed(state, other);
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
