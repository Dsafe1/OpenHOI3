using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// An enhanced game's choice <c>port_strike_surprise</c>: a port strike from carriers the bombed country does not see may
/// take its port by surprise, as a strike on ships at sea may (<c>docs/mechanics/bombing.md</c>, section 9). The original
/// rolls the naval surprise only in a bombing of ships, and over an enemy's port a bombing is of the ground.
/// </summary>
public static class CPortStrikeSurprise
{
	public const string Chance = "OPENHOI_PORT_STRIKE_SURPRISE_CHANCE";
	public const string Bonus = "OPENHOI_PORT_STRIKE_SURPRISE_BONUS";
	public const string Rounds = "OPENHOI_PORT_STRIKE_SURPRISE_ROUNDS";

	/// <summary>The province intelligence at which a country sees a carrier fleet: where its map draws a unit.</summary>
	public const int SeenAt = 2;

	/// <summary>Whether the side is the bombers of a port strike the choice covers: every unit of it on a port strike.</summary>
	public static bool Covers(CGameState state, CCombat bombing, CCombatSide side)
	{
		if (!state.Rules.Enhanced || !state.Rules.Chooses(EChoice.PortStrikeSurprise)
			|| bombing.Kind != ECombatKind.GroundBombing || !side.IsAttacker || side.Units.Count == 0)
		{
			return false;
		}
		foreach (CUnit unit in side.Units)
		{
			if (unit.Order != EUnitOrder.PortStrike)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Whether the bombers may roll for it: every unit is a carrier's air group flown off its carrier, and the country
	/// that holds the port knows the sea of none of their carriers at <see cref="SeenAt"/> or better.
	/// </summary>
	public static bool Unseen(CGameState state, CCombat bombing, CCombatSide side)
	{
		if (state.Province(bombing.Province).Controller is not { } holder)
		{
			return true;   // nobody holds the port to see anything
		}
		foreach (CUnit unit in side.Units)
		{
			if (!CCarriers.IsCarrierAirGroup(unit) || unit.CarriedBy?.Unit is not { } fleet)
			{
				return false;
			}
			if (CProvinceIntel.Level(state, state.Province(fleet.Location), holder) >= SeenAt)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>The define of ours, or the naval surprise's where a mod gives none.</summary>
	public static long Figure(CDefines defines, string ours, string sea)
	{
		string military = CManpower.MilitarySection;
		return defines[military, defines.Has(military, ours) ? ours : sea].Raw;
	}
}
