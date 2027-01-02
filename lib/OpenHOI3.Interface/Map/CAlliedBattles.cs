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
/// Ours, where a mod declares the marker <see cref="MarkerName"/>: the land battles of the player's friends that have a marker of
/// their own kind, and which of them there is room for (<c>docs/mechanics/combatview.md</c>, section 8). Which he may be shown and
/// what of them is <see cref="CBattleSight"/>'s, as for the battles' effects; and as his own marker, from the fourth hour.
/// </summary>
public static class CAlliedBattles
{
	/// <summary>The name a mod declares the marker by in the interface language (<c>uilanguage.md</c>, section 11.7).</summary>
	public const string MarkerName = "openhoi_allied_battle_marker";

	/// <summary>The screen left between two markers, in units.</summary>
	public const float Gap = 4f;

	/// <summary>The battles there are now, the largest first and of one size in the order of their provinces, which nothing on the screen changes.</summary>
	/// <param name="placeOf">Where a unit's counter stands.</param>
	/// <param name="into">Emptied and filled.</param>
	public static void Read(CGameState state, CCountryTag? player, Func<CUnit, Vector2> placeOf, float mapWidth, List<CAlliedBattle> into)
	{
		into.Clear();
		if (player is not { } played)
		{
			return;
		}
		foreach (CCombat combat in state.Combats)
		{
			if (!CCombatViewText.HasMarker(combat) || combat.IsConcluded || CBattleSight.Of(state, combat, played) is not { Own: false, Defender: { } defender } sight)
			{
				continue;
			}
			Vector2 from = placeOf(sight.Attacker), to = placeOf(defender);
			// The short way round: the east edge of the map is beside the west.
			to.X += MathF.Round((from.X - to.X) / mapWidth) * mapWidth;
			int nth = 0;
			foreach (CAlliedBattle other in into)
			{
				nth += other.Key.Province == combat.Province ? 1 : 0;
			}
			into.Add(new CAlliedBattle(combat, (combat.Province, nth), (from + to) / 2f, sight.Attacker.Owner, defender.Owner,
				sight.TellsShare ? CCombatViewText.Progress(CCombatViewText.Share(combat)) : null,
				CBattleSight.Count(state, combat.Attacker, played, own: false) + CBattleSight.Count(state, combat.Defender, played, own: false),
				sight.Defends)
			{
				AttackerFlag = state.Country(sight.Attacker.Owner)?.FlagFile ?? "",
				DefenderFlag = state.Country(defender.Owner)?.FlagFile ?? "",
			});
		}
		into.Sort(static (a, b) => a.Size != b.Size ? b.Size.CompareTo(a.Size) : a.Key.CompareTo(b.Key));
	}

	/// <summary>How clear the markers are at a height of the camera's: whole up to <paramref name="from"/>, gone from <paramref name="to"/>.</summary>
	public static float ClearAt(float height, float from, float to)
	{
		if (to <= from)
		{
			return height < from ? 1f : 0f;
		}
		float gone = Math.Clamp((height - from) / (to - from), 0f, 1f);
		return 1f - gone * gone * (3f - 2f * gone);
	}

	/// <summary>
	/// Whether a marker has room at a place on the screen: its box comes no nearer than <see cref="Gap"/> to any already taken. The player's own markers are taken
	/// first, then his friends' in their order, so that none ever lies on another.
	/// </summary>
	public static bool HasRoom(Vector2 at, Vector2 size, List<(Vector2 At, Vector2 Size)> taken)
	{
		foreach ((Vector2 other, Vector2 its) in taken)
		{
			if (MathF.Abs(at.X - other.X) * 2f < size.X + its.X + 2f * Gap && MathF.Abs(at.Y - other.Y) * 2f < size.Y + its.Y + 2f * Gap)
			{
				return false;
			}
		}
		return true;
	}
}
