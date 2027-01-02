namespace OpenHOI3.Content.Map;

/// <summary>
/// Ours: how a mod's map look has the unit counters move, <c>openhoi_counter_motion</c> of
/// <c>interface/openhoi/maplook.txt</c> (<c>docs/mechanics/mapunits.md</c>, section 13). Without it a counter is where its
/// unit is at once, as the original's.
/// </summary>
/// <param name="Move">The seconds a counter takes to its new place, at the most; nought puts it there at once.</param>
/// <param name="Turn">The seconds a unit's pointer takes to turn to a new direction, and to come out or go in.</param>
/// <param name="Fade">The seconds a counter takes to appear or to go, and its flag and figures to.</param>
/// <param name="Touch">The seconds a counter answers being selected for.</param>
/// <param name="Way">The longest way a counter travels, in map pixels: over a longer one it goes here and appears there.</param>
/// <param name="Appear">
/// The seconds of the clock on the wall a counter new to the map takes to fade in, the same paused and at every speed of the
/// game; nought leaves it to <paramref name="Fade"/>, which the game's speed cuts.
/// </param>
public sealed record CCounterMotionLook(float Move = 0f, float Turn = 0f, float Fade = 0f, float Touch = 0f, float Way = 160f, float Appear = 0f)
{
	/// <summary>Nothing moves: every change at once.</summary>
	public static readonly CCounterMotionLook None = new();

	/// <summary>Whether any of it takes time.</summary>
	public bool Any => Move > 0f || Turn > 0f || Fade > 0f || Touch > 0f || Appear > 0f;
}
