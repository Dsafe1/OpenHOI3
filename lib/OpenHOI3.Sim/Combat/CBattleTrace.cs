using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Combat;

/// <summary>
/// Tells an enhanced game's playthrough record what a land battle's hour made of each side - each unit's attack as it
/// fired, each shot's chance and roll, the tactics picked, the sides at each day's start - for its account of why the
/// battle went as it did (<see cref="CPlaythroughBattleAnalysis"/>). Every call only reads what the hour has already
/// worked out, draws nothing and changes nothing; a game that does not record does nothing here.
/// </summary>
public static class CBattleTrace
{
	/// <summary>A front unit about to fire: the shots it brings against its target before the hour's things (thousandths) and the factor it fires with.</summary>
	public static void Fired(CGameState state, CCombat combat, CCombatSide side, CUnit unit, long brought, long figure)
	{
		if (CPlaythrough.IsRecording(state))
		{
			state.Playthrough.Analysis.Fired(state, combat, side, unit, brought, figure);
		}
	}

	/// <summary>
	/// A shot rolled for: the target's defence for it (thousandths of a shot), how much of that it had spent before
	/// (<see cref="CUnit.DefencesUsed"/> as it stood before the shot), and whether it landed.
	/// </summary>
	public static void Shot(CGameState state, CCombat combat, CCombatSide side, CUnit target, long defence, long usedBefore, bool landed)
	{
		if (CPlaythrough.IsRecording(state))
		{
			state.Playthrough.Analysis.Shot(combat, side, CLandFire.LandingChance(state, target, defence, usedBefore),
				target.DefencesUsed > usedBefore, landed);
		}
	}

	/// <summary>
	/// <see cref="Shot(CGameState, CCombat, CCombatSide, CUnit, long, long, bool)"/> as the land fire calls it, with what it
	/// has already read: whether the shot was <paramref name="met"/> by the target's defence, and the target's two chances
	/// to avoid a hit that <see cref="CLandFire.Hits(CGameState, CUnit, long, long, long)"/> was given - not read again for
	/// every shot.
	/// </summary>
	public static void Shot(CGameState state, CCombat combat, CCombatSide side, long defence, long usedBefore, bool landed, bool met,
		long avoidMet, long avoidBeyond)
	{
		if (CPlaythrough.IsRecording(state))
		{
			state.Playthrough.Analysis.Shot(combat, side, CLandFire.LandingChance(defence, usedBefore, avoidMet, avoidBeyond), met, landed);
		}
	}

	/// <summary>The top of a land battle's hour, before its tactics.</summary>
	public static void Hour(CGameState state, CCombat combat)
	{
		if (CPlaythrough.IsRecording(state))
		{
			state.Playthrough.Analysis.Hour(state, combat);
		}
	}

	/// <summary>A land battle's tactics, just picked.</summary>
	public static void Picked(CGameState state, CCombat combat)
	{
		if (CPlaythrough.IsRecording(state))
		{
			state.Playthrough.Analysis.Picked(state, combat);
		}
	}
}
