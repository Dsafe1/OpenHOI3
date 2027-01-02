using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// What the player may be shown of a battle on the map, the one rule for its effects (<see cref="CBattleScenes"/>) and for its
/// marker: whether it is his own or a friend's he sees, and of the units in it what the rest of the interface tells him. See
/// <c>docs/mechanics/mapbattles.md</c>, section 1.
/// </summary>
/// <param name="Own">Whether it is the player's own battle; else a friend's.</param>
/// <param name="Attacker">The first attacker he may be told of.</param>
/// <param name="Defender">The first defender; null where the ground is bombed with nobody there.</param>
/// <param name="Defends">Whether the player, or in a friend's battle his friend, is on the defenders' side.</param>
/// <param name="TellsShare">Whether he can tell who is winning.</param>
public readonly record struct CBattleSight(bool Own, CUnit Attacker, CUnit? Defender, bool Defends, bool TellsShare)
{
	/// <summary>
	/// What the player is shown of a battle, or null where nothing: no part of his in it and no friend's, or a friend's he does not
	/// see. That it has begun, or on land has its marker, is the caller's to ask.
	/// </summary>
	public static CBattleSight? Of(CGameState state, CCombat combat, CCountryTag player)
	{
		if (combat.IsConvoyBattle)
		{
			return null;
		}
		// A game watched hides nothing, and every battle is shown as his own is (observer.md, section 4).
		bool own = state.Observed || IsOwn(state, combat, player);
		if (!own && !SeesFriends(state, combat, player))
		{
			return null;
		}
		CUnit? attacker = FirstShown(state, combat.Attacker, player, own), defender = FirstShown(state, combat.Defender, player, own);
		if (attacker is null || (defender is null && combat.Defender.Units.Count > 0))
		{
			return null;
		}
		return new CBattleSight(own, attacker, defender,
			own ? CCombatViewText.Defends(combat, player) : !HasFriend(state, combat, combat.Attacker, player),
			own || KnowsStrength(state, combat, player));
	}

	/// <summary>
	/// Whether the player is told of a battle as his own. On land where he has its marker, which stays when his last unit has left
	/// it. The others have none, and leave his outliner, his units' panels and his messages as he leaves them. Who holds a province
	/// whose ground is bombed is among its countries with nobody there, as he is told of it.
	/// </summary>
	private static bool IsOwn(CGameState state, CCombat combat, CCountryTag player) => combat.Kind == ECombatKind.Land
		? CCombatViewText.TakesPart(combat, player)
		: combat.Attacker.Standing.Contains(player) || combat.Defender.Standing.Contains(player) || HoldsBombed(state, combat, player);

	private static bool HoldsBombed(CGameState state, CCombat combat, CCountryTag country) =>
		combat.Kind == ECombatKind.GroundBombing && state.Province(combat.Province).Controller == country;

	/// <summary>
	/// Whether a battle not the player's is a friend's in a province he sees: one the map's fog of war does not lie on for him,
	/// the same level under which no enemy's counter is drawn.
	/// </summary>
	private static bool SeesFriends(CGameState state, CCombat combat, CCountryTag player) =>
		CProvinceIntel.Level(state, state.Province(combat.Province), player) >= CUnitIntel.StackShown
		&& (HasFriend(state, combat, combat.Attacker, player) || HasFriend(state, combat, combat.Defender, player));

	/// <summary>Whether a country the player shares what he sees with - his faction's, an ally, his puppet or master - fights on a side.</summary>
	private static bool HasFriend(CGameState state, CCombat combat, CCombatSide side, CCountryTag player)
	{
		if (state.Country(player) is not { } us)
		{
			return false;
		}
		foreach (CCountryTag tag in side.Standing)
		{
			if (state.Country(tag) is { } other && CProvinceIntel.SharesIntel(state, us, other))
			{
				return true;
			}
		}
		return !side.IsAttacker && state.Country(state.Province(combat.Province).Controller) is { } holder
			&& HoldsBombed(state, combat, holder.Tag) && CProvinceIntel.SharesIntel(state, us, holder);
	}

	/// <summary>Whether a unit may be told of: in the player's own battle any, whose window says where each stands; in a friend's one whose counter is drawn for him.</summary>
	public static bool IsShown(CGameState state, CUnit unit, CCountryTag player, bool own) =>
		own || CUnitIntel.Level(state, unit, player) >= CUnitIntel.StackShown;

	private static CUnit? FirstShown(CGameState state, CCombatSide side, CCountryTag player, bool own)
	{
		foreach (CUnit unit in side.Units)
		{
			if (IsShown(state, unit, player, own))
			{
				return unit;
			}
		}
		return null;
	}

	/// <summary>Whether the player is shown the strength of every unit of both sides, without which he cannot tell who is winning a friend's battle.</summary>
	private static bool KnowsStrength(CGameState state, CCombat combat, CCountryTag player)
	{
		for (int side = 0; side < 2; side++)
		{
			foreach (CUnit unit in (side == 0 ? combat.Attacker : combat.Defender).Units)
			{
				if (CUnitIntel.Level(state, unit, player) < CUnitIntel.StrengthShown)
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// The brigades, ships or wings of a side the player is told of. In his own battle all: its window lists every unit of both
	/// sides, and its message and its row's tooltip count them. In a friend's those a counter's tooltip would count for him, and
	/// one for a counter it would not.
	/// </summary>
	public static int Count(CGameState state, CCombatSide side, CCountryTag player, bool own)
	{
		int count = 0;
		foreach (CUnit unit in side.Units)
		{
			int known = own ? CUnitIntel.Full : CUnitIntel.Level(state, unit, player);
			count += known >= CUnitIntel.BrigadesShown ? unit.SubUnits.Count : known >= CUnitIntel.TypeShown ? 1 : 0;
		}
		return count;
	}
}
