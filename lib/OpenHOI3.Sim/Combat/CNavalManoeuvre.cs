using System;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Weather;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// An enhanced game's manoeuvre at sea, each rule a mod's choice: a carrier's fleet that keeps its distance, speed
/// that places a side the better, ships that fight by their kind, damage that slows a ship, a battle that starts as
/// near as the ships could see each other, and a submarine's ambush. Every figure is a define of the
/// <c>military</c> section, with a figure of its own where the mod gives none. Nothing here is kept in a save: each
/// figure is worked out again from what the save holds. See <c>docs/mechanics/navalcombat.md</c>, section 5.2.
/// </summary>
public static class CNavalManoeuvre
{
	public const string SpeedPositioningPerKnot = "OPENHOI_NAVAL_SPEED_POSITIONING_PER_KNOT";
	public const string SpeedPositioningMost = "OPENHOI_NAVAL_SPEED_POSITIONING_MAX";
	public const string ScreenWithdrawShare = "OPENHOI_NAVAL_SCREEN_WITHDRAW_SHARE";
	public const string CapitalHoldShare = "OPENHOI_NAVAL_CAPITAL_HOLD_SHARE";
	public const string DamageSlowdown = "OPENHOI_NAVAL_DAMAGE_SLOWDOWN";
	public const string NightStartDistance = "OPENHOI_NAVAL_NIGHT_START_DISTANCE";
	public const string RainStartDistance = "OPENHOI_NAVAL_RAIN_START_DISTANCE";
	public const string RadarStartDetection = "OPENHOI_NAVAL_RADAR_START_DETECTION";
	public const string LeastStartDistance = "OPENHOI_NAVAL_LEAST_START_DISTANCE";

	/// <summary>A ship's file's speed.</summary>
	private const string MaximumSpeed = "maximum_speed";

	/// <summary>A define of the military section in thousandths, or <paramref name="none"/> where the mod gives none.</summary>
	public static long Define(CGameState state, string name, long none)
	{
		return state.Defines.Has(CManpower.MilitarySection, name) ? state.Defines[CManpower.MilitarySection, name].Raw : none;
	}

	// --- damage slows a ship ---

	/// <summary>
	/// A ship's speed in thousandths: its file's <c>maximum_speed</c>, and under the choice <c>damage_slows_ships</c> that
	/// less <c>OPENHOI_NAVAL_DAMAGE_SLOWDOWN</c> (0.5) of it for each share of its strength lost - a ship at half its
	/// strength sails at three quarters of its speed - never below nought.
	/// </summary>
	public static long Speed(CGameState state, CSubUnit ship)
	{
		long speed = ship.Stats[MaximumSpeed].Raw;
		if (!state.Rules.Chooses(Rules.EChoice.DamageSlowsShips))
		{
			return speed;
		}
		long lost = Math.Clamp(CSubUnit.Everything.Raw - ship.Strength.Raw, 0, CSubUnit.Everything.Raw)
			* CFixedPoint.Scale / CSubUnit.Everything.Raw;
		long slowed = lost * Define(state, DamageSlowdown, 500) / CFixedPoint.Scale;
		return Math.Max(0, speed * (CFixedPoint.Scale - slowed) / CFixedPoint.Scale);
	}

	// --- speed places a side ---

	/// <summary>
	/// Under the choice <c>speed_positioning</c>, what a side's speed adds to its positioning against the other's: the
	/// average speed of its surface ships - no submarine, on either side, and no fleet breaking away - over the other's,
	/// <c>OPENHOI_NAVAL_SPEED_POSITIONING_PER_KNOT</c> (0.01) a knot, to <c>OPENHOI_NAVAL_SPEED_POSITIONING_MAX</c> (0.1) at
	/// most; nothing for the slower side, nor for a side with no surface ship.
	/// </summary>
	public static long SpeedPositioning(CGameState state, CCombatSide side, CCombatSide other)
	{
		if (!state.Rules.Chooses(Rules.EChoice.SpeedPositioning)
			|| SurfaceSpeed(state, side) is not { } ours || SurfaceSpeed(state, other) is not { } theirs || ours <= theirs)
		{
			return 0;
		}
		long bonus = (ours - theirs) * Define(state, SpeedPositioningPerKnot, 10) / CFixedPoint.Scale;
		return Math.Min(bonus, Math.Max(0, Define(state, SpeedPositioningMost, 100)));
	}

	/// <summary>The average speed of a side's surface ships in fleets not breaking away, or null where it has none.</summary>
	private static long? SurfaceSpeed(CGameState state, CCombatSide side)
	{
		long speed = 0;
		long ships = 0;
		foreach (CUnit fleet in side.Units)
		{
			if (fleet.Disengage >= 1)
			{
				continue;
			}
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				if (!CShipCensus.IsSubmarine(ship))
				{
					speed += Speed(state, ship);
					ships++;
				}
			}
		}
		return ships > 0 ? speed / ships : null;
	}

	// --- a carrier's fleet keeps its distance ---

	/// <summary>Whether a fleet has a carrier, which in the original's battle holds it where it stands.</summary>
	public static bool HasCarrier(CUnit fleet)
	{
		foreach (CSubUnit ship in fleet.SubUnits)
		{
			if (CShipCensus.IsCarrier(ship))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Whether a fleet holds as a carrier's does - stands, or under <c>carriers_keep_distance</c> keeps its distance: one
	/// with a carrier, but under that choice not against a side of submarines alone, which nothing on the surface shows
	/// it to stand off from - against those it sails on as any fleet does, and they wait for it in its path.
	/// </summary>
	public static bool HoldsAsCarrierFleet(CGameState state, CUnit fleet, CCombatSide other)
	{
		return HasCarrier(fleet)
			&& !(state.Rules.Chooses(Rules.EChoice.CarriersKeepDistance) && OnlySubmarines(other));
	}

	/// <summary>Whether a side has ships and every one of them is a submarine.</summary>
	public static bool OnlySubmarines(CCombatSide side)
	{
		bool any = false;
		foreach (CUnit unit in side.Units)
		{
			foreach (CSubUnit ship in unit.SubUnits)
			{
				if (!CShipCensus.IsSubmarine(ship))
				{
					return false;
				}
				any = true;
			}
		}
		return any;
	}

	/// <summary>
	/// Under the choice <c>carriers_keep_distance</c>, how far a ship of a carrier's fleet moves in an hour, in
	/// thousandths, where the original's stands still: a quarter of what the ship itself is faster than the enemy's
	/// average - out, to its own reach at most, and a screen no further than its fleet's nearest carrier - or a quarter
	/// of what it is slower - in, the enemy catching it.
	/// Positive is out. Null without the choice, and the ship stands as the original's does.
	/// </summary>
	public static long? CarrierFleetStep(CGameState state, CUnit fleet, CSubUnit ship, long theirSpeed)
	{
		if (!state.Rules.Chooses(Rules.EChoice.CarriersKeepDistance))
		{
			return null;
		}
		long step = (Speed(state, ship) - theirSpeed) / 4;
		if (step > 0)
		{
			long furthest = Math.Max(CNavalBattle.Reach(ship), ship.Distance.Raw);
			// A screen keeps between the enemy and its carriers: never further out than the nearest of them.
			if (IsScreen(ship))
			{
				foreach (CSubUnit mate in fleet.SubUnits)
				{
					if (CShipCensus.IsCarrier(mate))
					{
						furthest = Math.Min(furthest, mate.Distance.Raw);
					}
				}
			}
			return Math.Max(0, Math.Min(step, furthest - ship.Distance.Raw));
		}
		return step;
	}

	// --- ships fight by their kind ---

	/// <summary>
	/// Under the choice <c>naval_roles</c>, whether a ship is a screen whose torpedoes are spent: a surface ship that is
	/// no capital ship, with a torpedo attack, that has fired them in every round <c>OPENHOI_TORPEDO_ROUNDS</c> allows. It
	/// pulls back once spent (<see cref="WithdrawTo"/>).
	/// </summary>
	public static bool IsSpentScreen(CGameState state, CCombatSide side, CSubUnit ship)
	{
		return state.Rules.Chooses(Rules.EChoice.NavalRoles) && IsScreen(ship)
			&& CNavalWeapons.IsTorpedoShip(state, ship)
			&& CNavalWeapons.Define(state, CNavalWeapons.Rounds) > 0
			&& !CNavalWeapons.HasRoundsLeft(state, side, ship);
	}

	/// <summary>How far out a spent screen pulls back to: <c>OPENHOI_NAVAL_SCREEN_WITHDRAW_SHARE</c> (0.75) of its reach.</summary>
	public static long WithdrawTo(CGameState state, CSubUnit ship)
	{
		return CNavalTargets.ReachNow(state, ship) * Define(state, ScreenWithdrawShare, 750) / CFixedPoint.Scale;
	}

	/// <summary>
	/// How near a ship with a target closes before it holds: half its reach, the original's; under the choice
	/// <c>naval_roles</c> a capital ship that is no carrier holds at <c>OPENHOI_NAVAL_CAPITAL_HOLD_SHARE</c> (0.5) of it.
	/// </summary>
	public static long HoldAt(CGameState state, CSubUnit ship)
	{
		long reach = CNavalTargets.ReachNow(state, ship);
		if (state.Rules.Chooses(Rules.EChoice.NavalRoles) && CShipCensus.IsCapital(ship) && !CShipCensus.IsCarrier(ship))
		{
			return reach * Define(state, CapitalHoldShare, 500) / CFixedPoint.Scale;
		}
		return reach * CFixedPoint.Scale / 2000;
	}

	/// <summary>A screen: a surface ship that is no capital ship, no transport and no submarine.</summary>
	public static bool IsScreen(CSubUnit ship)
	{
		return !CShipCensus.IsCapital(ship) && !CShipCensus.IsSubmarine(ship) && !CShipCensus.IsTransport(ship);
	}

	// --- a battle starts as near as the ships could see ---

	/// <summary>
	/// Under the choice <c>sighting_sets_distance</c>, what a fleet's ships' distances are drawn up at, as a share of the
	/// original's: at night <c>OPENHOI_NAVAL_NIGHT_START_DISTANCE</c> (0.5) - unless one of the fleet's ships has a
	/// <c>surface_detection</c> of <c>OPENHOI_NAVAL_RADAR_START_DETECTION</c> or more, radar seeing in the dark, where the
	/// define is given above nought - and then times one and the province's rain times
	/// <c>OPENHOI_NAVAL_RAIN_START_DISTANCE</c> (nought), as <c>FIRINGRANGEMODIFIER</c> takes the rain off a reach; never
	/// less than <c>OPENHOI_NAVAL_LEAST_START_DISTANCE</c> (0.25), nor more than the whole. The whole without the choice.
	/// </summary>
	public static long StartShare(CGameState state, CCombat combat, CUnit fleet)
	{
		if (!state.Rules.Chooses(Rules.EChoice.SightingSetsDistance))
		{
			return CFixedPoint.Scale;
		}
		CProvince province = state.Province(combat.Province);
		long share = CFixedPoint.Scale;
		if (CDaylight.IsNight(state, province) && !SeesInTheDark(state, fleet))
		{
			share = Define(state, NightStartDistance, 500);
		}
		long rain = province.Weather.Precipitation.Raw * Define(state, RainStartDistance, 0) / CFixedPoint.Scale;
		share = share * (CFixedPoint.Scale + rain) / CFixedPoint.Scale;
		return Math.Clamp(share, Math.Min(Define(state, LeastStartDistance, 250), CFixedPoint.Scale), CFixedPoint.Scale);
	}

	private static bool SeesInTheDark(CGameState state, CUnit fleet)
	{
		long radar = Define(state, RadarStartDetection, 0);
		if (radar <= 0)
		{
			return false;
		}
		foreach (CSubUnit ship in fleet.SubUnits)
		{
			if (ship.Stats[CNavalSpotting.SurfaceDetection].Raw >= radar)
			{
				return true;
			}
		}
		return false;
	}

	// --- a submarine's ambush ---

	/// <summary>
	/// Under the choice <c>sub_ambush</c>, whether a submarine is in its ambush: it won its surprise and the surprise
	/// still holds - its own under <c>sub_surprise_per_ship</c>, its side's otherwise. Its torpedoes then reach any ship
	/// within their range of itself, the target's distance not counted, and slip past a carrier's screens. Like the
	/// surprise it rides on, it is gone after a load.
	/// </summary>
	public static bool Ambushes(CGameState state, CCombatSide side, CSubUnit ship)
	{
		if (!state.Rules.Chooses(Rules.EChoice.SubAmbush) || !CShipCensus.IsSubmarine(ship))
		{
			return false;
		}
		return CNavalModifiers.SurpriseIsPerShip(state) ? side.SurprisedShips.Contains(ship) : side.HadSurprise;
	}

	/// <summary>How far apart a ship's torpedoes count it and a target: their two distances, or its own alone in its ambush.</summary>
	public static long TorpedoApart(CGameState state, CCombatSide side, CSubUnit ship, CSubUnit target)
	{
		return Ambushes(state, side, ship) ? ship.Distance.Raw : ship.Distance.Raw + target.Distance.Raw;
	}
}
