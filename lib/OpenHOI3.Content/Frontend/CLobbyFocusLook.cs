namespace OpenHOI3.Content.Frontend;

/// <summary>
/// The map coming into focus as the lobby arrives, <c>focus</c> of <c>lobby</c>: drawn blurred by <see cref="Blur"/>
/// (in halvings of the screen's detail) and darkened by <see cref="Dark"/> (0 to 1) at first, both easing away from
/// <see cref="Delay"/> over <see cref="Time"/> seconds. Drawn only under a mod's map look with a screen pass (the
/// map's <c>maplook.txt</c>). See <c>docs/mechanics/frontendlook.md</c>, section 7.
/// </summary>
public sealed record CLobbyFocusLook
{
	public float Blur { get; init; } = 4f;
	public float Dark { get; init; } = 0.6f;
	public float Delay { get; init; }
	public float Time { get; init; } = 3f;
}
