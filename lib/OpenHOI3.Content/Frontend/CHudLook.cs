namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's choices for how the in-game interface writes what it shows, <c>interface/openhoi/hud.txt</c>
/// (<c>docs/mechanics/topbar.md</c>, section 15): ours, in an enhanced game alone; the original's way where not chosen.
/// </summary>
public sealed record CHudLook
{
	public static readonly CHudLook None = new();

	/// <summary>The top bar's manpower in men, short - 2.58M, 850K - not in the thousands the original writes.</summary>
	public bool ShortManpower { get; init; }
}
