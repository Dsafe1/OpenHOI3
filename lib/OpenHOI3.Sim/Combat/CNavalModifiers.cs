using System;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// What an hour's circumstances make of each ship of a side. At sea every thing is put
/// on the ship and not on its fleet, and only the attack it comes to is ever read. See
/// <c>docs/mechanics/navalcombat.md</c>, section 3, and <c>docs/mechanics/leaders.md</c>,
/// section 10, for what the leaders bring.
/// </summary>
public static class CNavalModifiers
{
	public const string SurpriseChance = "NAVAL_COMBAT_SUB_SURPRISE_CHANCE";
	public const string SurpriseBonus = "NAVAL_COMBAT_SUB_SURPRISE_BONUS";
	public const string SurpriseRounds = "NAVAL_COMBAT_SUB_SURPRISE_ROUNDS";
	/// <summary>
	/// An enhanced game's three defines, a mod's choice: the chance in a hundred the surprise loses for each submarine of
	/// the attacking side past <see cref="SurpriseSubmarinesFree"/>, and the least it comes to,
	/// <see cref="SurpriseLeastChance"/>. Without the first, or in a faithful game, the chance is the define's whatever
	/// the count.
	/// </summary>
	public const string SurpriseLostPerSubmarine = "OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SUB";
	public const string SurpriseSubmarinesFree = "OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_FREE_SUBS";
	public const string SurpriseLeastChance = "OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_MIN";
	public const string PrideBonus = "PRIDE_BONUS_EXP";
	public const string WindModifier = "NAVALWINDSPEEDMODIFIER";
	public const string RainModifier = "NAVALRAINMODIFIER";

	/// <summary>No one thing leaves a ship with under a hundredth of what it had.</summary>
	private const long LeastFactor = 10;

	public static void Apply(CGameState state, CCombat combat, CCombatSide side)
	{
		CProvince province = state.Province(combat.Province);
		CDefines defines = state.Defines;
		bool isNight = CDaylight.IsNight(state, province);
		long weather = province.Weather.WindSpeed.Raw * defines[CWeatherEffects.WeatherSection, WindModifier].Raw / CFixedPoint.Scale
			+ province.Weather.Precipitation.Raw * defines[CWeatherEffects.WeatherSection, RainModifier].Raw / CFixedPoint.Scale;

		bool seaCounts = state.Rules.Chooses(Rules.EChoice.SeaTerrainCombat);

		// The surprise is asked for as the round before left it, and made again here.
		bool surprised = side.HadSurprise;
		side.HadSurprise = false;
		bool perShip = SurpriseIsPerShip(state);
		int surpriseChance = (int)(SurpriseChanceFor(state, side) / CFixedPoint.Scale);
		bool withinRounds = combat.Hour < defines[CManpower.MilitarySection, SurpriseRounds].Raw / CFixedPoint.Scale;

		foreach (CUnit fleet in side.Units)
		{
			CCountry? owner = state.Country(fleet.FiguresOwner);
			// A played country's, by the difficulty, first on each of its ships (frontend.md, section 4).
			long difficulty = Settings.CDifficulty.Combat(state, owner);
			int capitals = 0, submarines = 0, screens = 0;
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				if (CShipCensus.IsCapital(ship))
				{
					capitals++;
				}
				else if (CShipCensus.IsSubmarine(ship))
				{
					submarines++;
				}
				else if (!CShipCensus.IsTransport(ship))
				{
					screens++;
				}
			}

			long poorScreens = 0;
			if (capitals > 0 && screens < capitals)
			{
				long share = screens * (long)CFixedPoint.Scale * CFixedPoint.Scale / (capitals * (long)CFixedPoint.Scale);
				poorScreens = (CFixedPoint.Scale - share) * CFixedPoint.Scale / 3000;
			}

			// An enhanced game's openhoi_sub_surprise_chance: the fleet's points on the side's chance.
			int fleetSurprise = surpriseChance
				+ (int)(CCommandReach.EnhancedEffect(state, fleet, ETraitEffect.OpenhoiSubSurpriseChance) / CFixedPoint.Scale);

			long surprise = 0;
			// Under the per-ship define each submarine has its own roll and its own surprise, in the ship loop below.
			if (!perShip && side.IsAttacker && combat.Hour < 1 && submarines > 0
				&& state.Random.Next(100) < fleetSurprise)
			{
				surprised = true;
			}
			if (!perShip && surprised && withinRounds)
			{
				surprise = defines[CManpower.MilitarySection, SurpriseBonus].Raw;
			}

			// How good the fleet's country is at what the fleet was sent to do; a plain move is no mission.
			long missionEfficiency = fleet.Order == EUnitOrder.Move
				? 0
				: Missions.CMissionEfficiency.Of(state, owner, fleet.Order);

			// What the fleet's leaders bring: three traits down its chain, and its own admiral's skill.
			long experienceTrait = CCommandReach.Effect(state, fleet, ETraitEffect.ExperienceBonus);
			long supplyTrait = CCommandReach.Effect(state, fleet, ETraitEffect.OutOfSupplyModifier);
			long nightTrait = CCommandReach.Effect(state, fleet, ETraitEffect.NightAttack);
			long? leader = CCombatLeaders.Bonus(state, fleet);

			foreach (CSubUnit ship in fleet.SubUnits)
			{
				ship.CombatModifiers.Clear();
				ship.CombatAttack = CFixedPoint.One;
				ship.CombatDefence = CFixedPoint.One;

				if (difficulty != 0)
				{
					Add(ship, ECombatModifier.Difficulty, difficulty, difficulty);
				}

				if (poorScreens > 0 && CShipCensus.IsCapital(ship))
				{
					Add(ship, ECombatModifier.PoorScreens, 0, -poorScreens);
				}
				if (perShip)
				{
					ApplyShipSurprise(state, combat, side, ship, fleetSurprise, withinRounds);
				}
				else if (surprise > 0 && CShipCensus.IsSubmarine(ship))
				{
					Add(ship, ECombatModifier.Surprise, surprise, 0);
					side.HadSurprise = true;
				}

				long experience = Math.Max(0, ship.Experience.Raw);
				if (ship.IsPride)
				{
					experience += defines[CManpower.MilitarySection, PrideBonus].Raw;
				}
				experience = experience * 10 / CFixedPoint.Scale;
				if (experience != 0)
				{
					experience = CCombatModifiers.Scaled(experience, experienceTrait);
					Add(ship, ECombatModifier.Experience, experience, experience);
				}

				if (missionEfficiency != 0)
				{
					Add(ship, ECombatModifier.MissionEfficiency, missionEfficiency, missionEfficiency);
				}

				if (owner is not null && owner.Dissent != CFixedPoint.Zero)
				{
					long dissent = owner.Dissent.Raw * 10 / CFixedPoint.Scale;
					long impact = defines[CManpower.MilitarySection, CCombatModifiers.DissentImpact].Raw * dissent / CFixedPoint.Scale;
					impact = CCombatModifiers.DissentOffLand(state, fleet, impact);
					Add(ship, ECombatModifier.Dissent, -impact, -impact);
				}

				if (fleet.SuppliesReceived != CFixedPoint.One)
				{
					long missing = CFixedPoint.Scale - fleet.SuppliesReceived.Raw;
					long impact = defines[CManpower.MilitarySection, CCombatModifiers.SupplyLackImpact].Raw * missing / CFixedPoint.Scale;
					impact = CCombatModifiers.Scaled(impact, supplyTrait);
					Add(ship, ECombatModifier.LackOfSupplies, -impact, -impact);
				}

				// The original asks the terrain in a land battle alone. An enhanced game's fix sea_terrain_combat asks
				// it here, where the land has it: after the lack of supplies and before the weather.
				if (seaCounts)
				{
					(long seaAttack, long seaDefence) = SeaTerrain(province.Terrain, ship);
					if (seaAttack != 0 || seaDefence != 0)
					{
						Add(ship, ECombatModifier.Terrain, seaAttack, seaDefence);
					}
				}

				if (weather != 0)
				{
					Add(ship, ECombatModifier.Weather, -weather, 0);
				}

				if (isNight)
				{
					string kind = side.IsAttacker ? CCombatModifiers.AttackOf : CCombatModifiers.DefenceOf;
					long night = defines[CManpower.MilitarySection, CCombatModifiers.NightPenalty].Raw + Adjuster(ship, kind)
						+ nightTrait;
					if (night < 0)
					{
						Add(ship, ECombatModifier.Night, night, 0);
					}
				}

				if (leader is { } bonus)
				{
					Add(ship, ECombatModifier.Leader, bonus, bonus);
				}
			}
		}
	}

	/// <summary>
	/// A mod's choice in an enhanced game, <see cref="Rules.EChoice.SubSurprisePerShip"/>: with it each attacking
	/// submarine rolls the surprise for itself, and only the ones that win it have the bonus. Without it, or in a
	/// faithful game, one roll a fleet gives every submarine of the side the bonus, as the original does.
	/// </summary>
	public static bool SurpriseIsPerShip(CGameState state)
	{
		return state.Rules.Chooses(Rules.EChoice.SubSurprisePerShip);
	}

	/// <summary>
	/// The chance in a hundred, in thousandths, that a side's surprise roll succeeds: <c>NAVAL_COMBAT_SUB_SURPRISE_CHANCE</c>,
	/// and in an enhanced game that gives <see cref="SurpriseLostPerSubmarine"/>, that less so much for each of the
	/// side's submarines past <see cref="SurpriseSubmarinesFree"/> - counted in every fleet of the side as it rolls -
	/// never below <see cref="SurpriseLeastChance"/>, nor raised to it from below.
	/// </summary>
	public static long SurpriseChanceFor(CGameState state, CCombatSide side)
	{
		string military = CManpower.MilitarySection;
		long chance = state.Defines[military, SurpriseChance].Raw;
		if (!state.Rules.Enhanced || !state.Defines.Has(military, SurpriseLostPerSubmarine))
		{
			return chance;
		}
		long submarines = 0;
		foreach (CUnit fleet in side.Units)
		{
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				if (CShipCensus.IsSubmarine(ship))
				{
					submarines++;
				}
			}
		}
		long free = state.Defines.Has(military, SurpriseSubmarinesFree)
			? state.Defines[military, SurpriseSubmarinesFree].Raw / CFixedPoint.Scale
			: 0;
		long least = state.Defines.Has(military, SurpriseLeastChance) ? state.Defines[military, SurpriseLeastChance].Raw : 0;
		long lowered = chance - Math.Max(0, submarines - free) * state.Defines[military, SurpriseLostPerSubmarine].Raw;
		return Math.Max(lowered, Math.Min(chance, least));
	}

	/// <summary>
	/// One submarine's own surprise, under <see cref="Rules.EChoice.SubSurprisePerShip"/>: in the first round an attacking submarine
	/// rolls <c>NAVAL_COMBAT_SUB_SURPRISE_CHANCE</c> for itself, in the order of its fleet and its fleet's place on the
	/// side; one that wins keeps the bonus for the rounds <c>NAVAL_COMBAT_SUB_SURPRISE_ROUNDS</c> allows, as the side
	/// keeps it in the original's rule, and the rest never have it in that battle - nor has a submarine that joins after
	/// the first round, which rolls nothing. Like the side's, what a ship won is not in the save, so a surprise still
	/// within its rounds is gone after a load.
	/// </summary>
	private static void ApplyShipSurprise(CGameState state, CCombat combat, CCombatSide side, CSubUnit ship,
		int chance, bool withinRounds)
	{
		if (!side.IsAttacker || !CShipCensus.IsSubmarine(ship))
		{
			return;
		}
		// Asked for as the round before left it and made again here, as the side's own is: a battle entered before its
		// first round rolls as it is entered and again in that round, and a submarine that won the first keeps it.
		bool surprised = side.SurprisedShips.Remove(ship);
		if (combat.Hour < 1 && state.Random.Next(100) < chance)
		{
			surprised = true;
		}
		if (surprised && withinRounds)
		{
			Add(ship, ECombatModifier.Surprise, state.Defines[CManpower.MilitarySection, SurpriseBonus].Raw, 0);
			side.SurprisedShips.Add(ship);
			side.HadSurprise = true;
		}
	}

	/// <summary>The ship's own figure for the night, attack or defence.</summary>
	private static long Adjuster(CSubUnit ship, string kind)
	{
		return ship.Stats.Adjusters.TryGetValue(CCombatModifiers.NightAdjuster, out var night) ? night[kind].Raw : 0;
	}

	/// <summary>
	/// What the sea of a battle is to one ship, for the fix <c>sea_terrain_combat</c>: the terrain's own figures and the
	/// ship's for that terrain - with its technologies in them - the two <c>attack</c>s for its attack and the two
	/// <c>defence</c>s for its defence, whichever side of the battle the ship is on (the user's word; a
	/// land battle takes one or the other by the side). Nothing in a province with no terrain.
	/// </summary>
	public static (long Attack, long Defence) SeaTerrain(CTerrain? terrain, CSubUnit ship)
	{
		if (terrain is null)
		{
			return (0, 0);
		}
		long attack = terrain.Attack.Raw;
		long defence = terrain.Defence.Raw;
		if (ship.Stats.Adjusters.TryGetValue(terrain.Name, out var block))
		{
			attack += block[CCombatModifiers.AttackOf].Raw;
			defence += block[CCombatModifiers.DefenceOf].Raw;
		}
		return (attack, defence);
	}

	/// <summary>Notes one thing on a ship and multiplies it into what the hour makes of it.</summary>
	private static void Add(CSubUnit ship, ECombatModifier kind, long attack, long defence)
	{
		ship.CombatModifiers.Add(new CCombatModifier(kind, new CFixedPoint(attack), new CFixedPoint(defence)));
		ship.CombatAttack = new CFixedPoint(ship.CombatAttack.Raw * Math.Max(CFixedPoint.Scale + attack, LeastFactor) / CFixedPoint.Scale);
		ship.CombatDefence = new CFixedPoint(ship.CombatDefence.Raw * Math.Max(CFixedPoint.Scale + defence, LeastFactor) / CFixedPoint.Scale);
	}
}
