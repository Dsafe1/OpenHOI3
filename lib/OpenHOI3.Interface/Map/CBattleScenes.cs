using System;
using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The fights the player is shown on the map, read from the game (<c>docs/mechanics/mapbattles.md</c>, section 1), and of each
/// no more than the rest of the interface tells him. His own: on land the very battles whose marker he sees
/// (<see cref="CCombatViewText.HasMarker"/>), and at sea, in the air and under bombs, which have no marker, those he is still in;
/// their window tells him everything of them but a type he does not know. His friends', which have no window for him: where he sees
/// the province, and of the units there what their counters show him (<see cref="CBattleSight"/>). Read where the markers are, never while the game's hours run.
/// </summary>
public static class CBattleScenes
{
	/// <summary>The most provinces one battle is shown as attacked from: the ones with the most units.</summary>
	public const int MostFrom = 3;

	/// <summary>So many brigades fighting, both sides', are two thirds of the largest battle; so many ships; so many wings.</summary>
	private const float Brigades = 16f, Ships = 10f, Wings = 5f;

	/// <summary>A share of artillery or armour from which a battle is wholly one of guns or tanks.</summary>
	private const float WholeArm = 0.34f;

	/// <summary>How large a friend's fight is shown where the player knows the number of nobody in it, and its share where he cannot tell who wins.</summary>
	public const float UnknownSize = 0.5f, UnknownShare = 0.5f;

	/// <param name="friends">Whether his friends' battles are shown too: the player's own box.</param>
	/// <param name="into">Emptied and filled: kept by who asks, since this is asked every hour.</param>
	/// <param name="placeOf">Where a unit's counter stands.</param>
	/// <param name="pointOf">Where a province's units stand: a province bombed with nobody in it.</param>
	/// <param name="isWater">Whether a point of the map is sea.</param>
	public static void Read(CGameState state, CCountryTag? player, Func<CUnit, Vector2> placeOf, Func<int, Vector2> pointOf,
		Func<Vector2, bool> isWater, float mapWidth, List<CBattleScene> into,
		bool friends = true)
	{
		into.Clear();
		if (player is not { } played)
		{
			return;
		}
		foreach (CCombat combat in state.Combats)
		{
			if (KindOf(state, combat) is not { } kind || combat.IsConcluded || combat.Attacker.Units.Count == 0
				|| (combat.Defender.Units.Count == 0 && kind != EBattleScene.Bombs))
			{
				continue;
			}
			if (CBattleSight.Of(state, combat, played) is not { } sight || (!sight.Own && !friends))
			{
				continue;
			}
			(bool own, CUnit attacker, CUnit? defender, bool defends) = (sight.Own, sight.Attacker, sight.Defender, sight.Defends);
			float share = sight.TellsShare ? CCombatViewText.Share(combat) / (float)CFixedPoint.Scale : UnknownShare;
			Vector2 to = defender is not null ? placeOf(defender) : pointOf(combat.Province);
			if (kind != EBattleScene.Land)
			{
				Vector2 at = kind is EBattleScene.Bombs or EBattleScene.BombsAtSea ? to : placeOf(attacker);
				float whole = kind == EBattleScene.Sea ? Ships : Wings;
				int fighting = CBattleSight.Count(state, combat.Attacker, played, own)
					+ (kind is EBattleScene.Bombs or EBattleScene.BombsAtSea ? 0 : CBattleSight.Count(state, combat.Defender, played, own));
				Add(into, combat.Province, kind, combat.Province, at, to, share, SizeOf(fighting, whole, own), 0f, 0f, defends, mapWidth);
				Vector2 middle = (into[^1].From + into[^1].To) / 2f;
				into[^1] = (kind == EBattleScene.Sea ? into[^1] with { Room = RoomAt(middle, isWater) } : into[^1] with { OverWater = MuchWater(middle, isWater) })
					with { OfFriends = !own };
				continue;
			}
			(float guns, float armour) = Arms(state, combat, played);
			int first = into.Count;
			foreach (CUnit unit in combat.Attacker.Units)
			{
				if (into.Count - first < MostFrom && !From(into, first, unit.Location) && CBattleSight.IsShown(state, unit, played, own))
				{
					Add(into, combat.Province, kind, unit.Location, placeOf(unit), to, share, 0f,
						guns, armour, defends, mapWidth);
				}
			}
			// The battle's size is shared by the sides it is fought on, so that three of them are not three battles.
			float size = SizeOf((CBattleSight.Count(state, combat.Attacker, played, own) + CBattleSight.Count(state, combat.Defender, played, own)) / MathF.Sqrt(Math.Max(into.Count - first, 1)), Brigades, own);
			for (int index = first; index < into.Count; index++)
			{
				int from = into[index].Key.From;
				into[index] = into[index] with { Size = size, OfFriends = !own, FromTheSea = from > 0 && from < state.Provinces.Count && state.Province(from).IsSea };
			}
		}
	}

	/// <summary>
	/// What a battle is shown as; null for one that is not: a land battle before it has its marker, any other before its first
	/// round, with which its message comes, and a raid on a convoy, of which the player is told by its own messages alone. Ships
	/// bombed in their port are bombed as the port is, with no water about them to throw up.
	/// </summary>
	public static EBattleScene? KindOf(CGameState state, CCombat combat) => combat.Kind switch
	{
		_ when combat.IsConvoyBattle => null,
		not ECombatKind.Land when !combat.HasBegun => null,
		ECombatKind.Land => CCombatViewText.HasMarker(combat) ? EBattleScene.Land : null,
		ECombatKind.Naval => EBattleScene.Sea,
		ECombatKind.Air => EBattleScene.Air,
		ECombatKind.NavalBombing when state.Province(combat.Province).IsSea => EBattleScene.BombsAtSea,
		_ => EBattleScene.Bombs,
	};

	/// <summary>How large so many make a fight, 0 to 1: two thirds of it at <paramref name="whole"/>.</summary>
	public static float SizeOf(float fighting, float whole) => 1f - MathF.Exp(-fighting / whole * 1.1f);

	private static float SizeOf(float fighting, float whole, bool own) => own || fighting > 0f ? SizeOf(fighting, whole) : UnknownSize;

	/// <summary>The most room ships are given, and how much wider than high the ring they sail is, as the shader has it.</summary>
	public const float MostRoom = 15f, RingAcross = 1.25f;

	/// <summary>How large a ring of water there is about a point, in map pixels: ships are not to sail over a coast.</summary>
	public static float RoomAt(Vector2 middle, Func<Vector2, bool> isWater)
	{
		const int Round = 20;
		for (float room = 3f; room <= MostRoom; room += 1f)
		{
			for (int index = 0; index < Round; index++)
			{
				(float down, float across) = MathF.SinCos(index * MathF.Tau / Round);
				// A ship's length past the ring itself.
				if (!isWater(middle + new Vector2(across * RingAcross, down) * (room + 3.5f)))
				{
					return room - 1f;
				}
			}
		}
		return MostRoom;
	}

	/// <summary>Whether a third or more of what lies about a point, as far as fighters turn, is sea.</summary>
	public static bool MuchWater(Vector2 middle, Func<Vector2, bool> isWater)
	{
		const int Round = 24;
		int water = 0;
		for (int index = 0; index < Round; index++)
		{
			(float down, float across) = MathF.SinCos(index * MathF.Tau / Round);
			water += isWater(middle + new Vector2(across, down) * (index % 2 == 0 ? 10f : 20f)) ? 1 : 0;
		}
		return water * 3 >= Round;
	}

	private static bool From(List<CBattleScene> scenes, int first, int province)
	{
		for (int index = first; index < scenes.Count; index++)
		{
			if (scenes[index].Key.From == province)
			{
				return true;
			}
		}
		return false;
	}

	private static void Add(List<CBattleScene> into, int province, EBattleScene kind, int from, Vector2 at, Vector2 to, float share, float size,
		float guns, float armour, bool defends, float mapWidth)
	{
		int nth = 0;
		foreach (CBattleScene other in into)
		{
			if (other.Key.Province == province && other.Key.Kind == kind && other.Key.From == from)
			{
				nth++;
			}
		}
		// The short way round: the east edge of the map is beside the west.
		to.X += MathF.Round((at.X - to.X) / mapWidth) * mapWidth;
		into.Add(new CBattleScene((province, kind, from, nth), at, to, share, size, guns, armour, defends));
	}

	/// <summary>
	/// How much of the battle is artillery and how much armour, by what the player's map shows him of the units: every brigade of
	/// one whose counter's tooltip counts them, the one type its counter shows of one it does not, and nothing of a counter that
	/// says "unknown" - what the enemy has is not told by its fire.
	/// </summary>
	private static (float Guns, float Armour) Arms(CGameState state, CCombat combat, CCountryTag player)
	{
		int brigades = 0, guns = 0, armour = 0;
		for (int side = 0; side < 2; side++)
		{
			foreach (CUnit unit in (side == 0 ? combat.Attacker : combat.Defender).Units)
			{
				int known = CUnitIntel.Level(state, unit, player);
				int told = known >= CUnitIntel.BrigadesShown ? unit.SubUnits.Count : known >= CUnitIntel.TypeShown ? Math.Min(unit.SubUnits.Count, 1) : 0;
				for (int index = 0; index < told; index++)
				{
					CSubUnitType type = unit.SubUnits[index].Type;
					brigades++;
					guns += IsGuns(type) ? 1 : 0;
					armour += type.Flag("is_armor") ? 1 : 0;
				}
			}
		}
		float whole = Math.Max(brigades, 1) * WholeArm;
		return (Math.Min(guns / whole, 1f), Math.Min(armour / whole, 1f));
	}

	/// <summary>Whether a type is artillery, by the group its file puts it in, or by its name where it says none.</summary>
	public static bool IsGuns(CSubUnitType type) =>
		type.UnitGroup.Contains("artillery", StringComparison.OrdinalIgnoreCase) || type.Key.Contains("artillery", StringComparison.OrdinalIgnoreCase);
}
