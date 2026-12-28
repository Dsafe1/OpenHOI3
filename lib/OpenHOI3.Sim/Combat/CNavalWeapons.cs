using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// An enhanced game's torpedoes and armour at sea, the user's list of 2026-12-14: a ship's torpedo attack, defence and
/// range, its armour piercing and its armour, each its type's with what its technologies add, and the defines that
/// tune them. The original has none of it, and a faithful game asks nothing here. See
/// <c>docs/mechanics/navalcombat.md</c>, section 5.1.
/// </summary>
public static class CNavalWeapons
{
	/// <summary>The keys of a unit type's figures, which a technology's block for the type adds to.</summary>
	public const string TorpedoAttack = "openhoi_torpedo_attack";
	public const string TorpedoDefence = "openhoi_torpedo_defence";
	public const string TorpedoDistance = "openhoi_torpedo_distance";
	public const string Piercing = "naval_ap_attack";
	public const string Armour = "naval_armor_value";
	/// <summary>
	/// A ship's own percentage points off the chance its target avoids its guns, and its torpedoes - the type's with
	/// what its technologies add, beside what its fleet's commander gives under the traits' keys of the same names.
	/// </summary>
	public const string GunHitChance = "openhoi_gun_hit_chance";
	public const string TorpedoHitChance = "openhoi_torpedo_hit_chance";

	/// <summary>The figures of this engine's own a unit type and a technology may give.</summary>
	public static IReadOnlyCollection<string> Statistics { get; } = new[]
	{
		TorpedoAttack, TorpedoDefence, TorpedoDistance, Piercing, Armour, GunHitChance, TorpedoHitChance,
	};

	/// <summary>The defines, each in the section <c>military</c>, nought where a mod gives none.</summary>
	public const string Rounds = "OPENHOI_TORPEDO_ROUNDS";
	public const string StrengthDice = "OPENHOI_TORPEDO_STR_DICE_SIZE";
	public const string OrganisationDice = "OPENHOI_TORPEDO_ORG_DICE_SIZE";
	public const string CriticalChance = "OPENHOI_TORPEDO_CRITICAL_HIT_DAMAGE_CHANCE";
	public const string CriticalDamage = "OPENHOI_TORPEDO_CRITICAL_HIT_DAMAGE_MUL";
	public const string HullIgnored = "OPENHOI_TORPEDO_HULL_IGNORED";
	/// <summary>
	/// The chance a torpedo met by the target's torpedo defence misses: the torpedoes' <c>BASE_CHANCE_TO_AVOID_HIT</c>,
	/// and that define's where a mod gives none.
	/// </summary>
	public const string AvoidChance = "OPENHOI_TORPEDO_BASE_CHANCE_TO_AVOID_HIT";
	/// <summary>
	/// The chance any other torpedo misses: the torpedoes' <c>CHANCE_TO_AVOID_HIT_AT_NO_DEF</c>, and that define's where
	/// a mod gives none.
	/// </summary>
	public const string AvoidChanceAtNoDefence = "OPENHOI_TORPEDO_CHANCE_TO_AVOID_HIT_AT_NO_DEF";

	/// <summary>A define of the section <c>military</c> in thousandths, or another's where a mod does not give it.</summary>
	public static long DefineOr(CGameState state, string name, string otherwise)
	{
		string military = CManpower.MilitarySection;
		return state.Defines.Has(military, name) ? state.Defines[military, name].Raw : state.Defines[military, otherwise].Raw;
	}
	public const string DeflectionStrength = "OPENHOI_SEA_ARMOR_DEFLECTION_STR";
	public const string DeflectionOrganisation = "OPENHOI_SEA_ARMOR_DEFLECTION_ORG";

	/// <summary>
	/// The kind of modifier that takes percentage points off both chances a target has of avoiding the firing country's
	/// torpedoes - from a technology's levels or anything else a modifier comes from.
	/// </summary>
	public const string HitChanceKind = "torpedo_hit_chance";

	/// <summary>The kind of modifier whose percentage points add to <see cref="CriticalChance"/> for the firing country.</summary>
	public const string CriticalChanceKind = "torpedo_critical_chance";

	/// <summary>The kind of modifier that adds to <see cref="CriticalDamage"/>, the multiplier, for the firing country.</summary>
	public const string CriticalDamageKind = "torpedo_critical_damage";

	/// <summary>
	/// The kind of modifier whose percentage points add to the guns' <c>NAVAL_COMBAT_CRITICAL_HIT_DAMAGE_CHANCE</c> on a
	/// shot at one of the country's ships that carries torpedoes - the risk its own torpedoes put it at.
	/// </summary>
	public const string GunCriticalRiskKind = "gun_critical_risk";

	/// <summary>
	/// The kind of modifier whose percentage points add to a bomb's critical chance, ten in a hundred, on a hit on one of
	/// the country's ships that carries torpedoes.
	/// </summary>
	public const string AirCriticalRiskKind = "air_critical_risk";

	/// <summary>The kinds of modifier a country's torpedoes are sharpened by, and the risk they bring.</summary>
	public static IReadOnlyList<string> Kinds { get; } =
		new[] { HitChanceKind, CriticalChanceKind, CriticalDamageKind, GunCriticalRiskKind, AirCriticalRiskKind };

	/// <summary>
	/// What a country has of one of <see cref="Kinds"/>, in thousandths, from its modifiers and its technologies.
	/// Nought in a faithful game.
	/// </summary>
	public static long CountryFigure(CGameState state, CCountryTag owner, string kind)
	{
		if (!state.Rules.Enhanced || state.Country(owner) is not { } country)
		{
			return 0;
		}
		return country.Modifier[kind].Raw + country.Technology[kind].Raw;
	}

	/// <summary>A define of the section <c>military</c>, in thousandths, nought where none is given.</summary>
	public static long Define(CGameState state, string name)
	{
		return state.Defines.Has(CManpower.MilitarySection, name) ? state.Defines[CManpower.MilitarySection, name].Raw : 0;
	}

	/// <summary>
	/// Whether a ship can fire torpedoes this hour: an enhanced game's ship with a torpedo attack - and in a game with
	/// tactics at sea, a submarine, or a surface ship whose side fights by a tactic with <c>openhoi_torpedoes = yes</c>
	/// (<see cref="CCombatTactic.Torpedoes"/>). A ship that may not holds them, and fights as one with none.
	/// </summary>
	public static bool HasTorpedoes(CGameState state, CCombatSide side, CSubUnit ship)
	{
		return IsTorpedoShip(state, ship)
			&& (state.NavalTactics.Count == 0 || CShipCensus.IsSubmarine(ship) || side.Tactic is { Torpedoes: true });
	}

	/// <summary>A ship's own figure of this engine's, nought in a faithful game.</summary>
	public static long ShipFigure(CGameState state, CSubUnit ship, string statistic)
	{
		return state.Rules.Enhanced ? ship.Stats[statistic].Raw : 0;
	}

	/// <summary>Whether a ship carries torpedoes at all: an enhanced game's ship with a torpedo attack.</summary>
	public static bool IsTorpedoShip(CGameState state, CSubUnit ship)
	{
		return state.Rules.Enhanced && ship.Stats[TorpedoAttack].Raw > 0;
	}

	/// <summary>
	/// Whether a ship has torpedoes left in this battle: fewer rounds fired than <see cref="Rounds"/> allows, nought being
	/// no limit.
	/// </summary>
	public static bool HasRoundsLeft(CGameState state, CCombatSide side, CSubUnit ship)
	{
		long rounds = Define(state, Rounds) / CFixedPoint.Scale;
		return rounds <= 0 || !side.TorpedoRounds.TryGetValue(ship, out int fired) || fired < rounds;
	}

	/// <summary>
	/// A ship's torpedo range now, worked out as its guns' reach is: its figure a hundred times over, made what it is in
	/// the rain (<see cref="CNavalTargets.InWeather"/>) - whatever the guns' own figure, nought among it.
	/// </summary>
	public static long TorpedoReachNow(CGameState state, CSubUnit ship)
	{
		return CNavalTargets.InWeather(state, ship, ship.Stats[TorpedoDistance].Raw * 100);
	}

	/// <summary>
	/// Whether the target is in the ship's torpedo range: their two distances together no more than it - or the ship's own
	/// alone, for an enhanced game's submarine in its ambush (<see cref="CNavalManoeuvre.TorpedoApart"/>).
	/// </summary>
	public static bool InTorpedoRange(CGameState state, CCombatSide side, CSubUnit ship, CSubUnit target)
	{
		return CNavalManoeuvre.TorpedoApart(state, side, ship, target) <= TorpedoReachNow(state, ship);
	}

	/// <summary>
	/// Whether a ship would fire torpedoes at the target but for the distance: one with a torpedo attack and rounds left,
	/// at a target that is no submarine. Such a ship closes on its target out of range (<see cref="CNavalFire"/>).
	/// </summary>
	public static bool WantsTorpedoes(CGameState state, CCombatSide side, CSubUnit ship, CSubUnit? target)
	{
		return target is not null && HasTorpedoes(state, side, ship) && !CShipCensus.IsSubmarine(target)
			&& HasRoundsLeft(state, side, ship);
	}

	/// <summary>
	/// Whether a gun's shot is deflected by the target's armour: an enhanced game's, where the shooter's armour piercing is
	/// below the target's armour.
	/// </summary>
	public static bool Deflects(CGameState state, CSubUnit shooter, CSubUnit target)
	{
		return state.Rules.Enhanced && shooter.Stats[Piercing].Raw < target.Stats[Armour].Raw;
	}

	/// <summary>What is left of a deflected shot's damage once the define's share is taken away, never below nothing.</summary>
	public static long Deflected(CGameState state, long damage, string define)
	{
		long share = Math.Clamp(Define(state, define), 0, CFixedPoint.Scale);
		return damage * (CFixedPoint.Scale - share) / CFixedPoint.Scale;
	}
}
