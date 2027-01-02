namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's choices for how the in-game interface writes what it shows, <c>interface/openhoi/hud.txt</c>
/// (<c>docs/mechanics/topbar.md</c>, section 15): ours, in an enhanced game alone; the original's way where not chosen.
/// </summary>
public sealed record CHudLook
{
	public static readonly CHudLook None = new();

	/// <summary>
	/// Manpower in men, short - 2.58M, 850K - not in the thousands the original writes: the top bar's, and every other
	/// screen's where the theme does not keep the original's.
	/// </summary>
	public bool ShortManpower { get; init; }

	/// <summary>The interface leaning with the map's camera; null where not chosen, and it stands still.</summary>
	public CHudPlaneLook? Plane { get; init; }

	/// <summary>
	/// How far the map's tooltip moves from where the original puts it - 50 left of the minimap's upper left corner and
	/// 20 above it - in canvas units, the box still standing above its point: for a mod that lays more about its minimap
	/// (<c>docs/mechanics/tooltips.md</c>, section 7). Nothing where not chosen.
	/// </summary>
	public System.Numerics.Vector2 MapTooltipOffset { get; init; }
}
