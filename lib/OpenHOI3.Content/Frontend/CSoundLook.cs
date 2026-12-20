namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's way with one of the game's sounds, a <c>sound</c> of <c>interface/openhoi/sounds.txt</c>: played at
/// <see cref="Pitch"/> times its own rate - lower below one - and, where <see cref="Once"/>, started only when it is not
/// already sounding, so that several things starting it together are heard once. See
/// <c>docs/mechanics/frontendlook.md</c>, section 8.5.
/// </summary>
public sealed record CSoundLook
{
	/// <summary>The sound's name, as <c>interface/sound.sfx</c> names it.</summary>
	public string Name { get; init; } = "";

	public float Pitch { get; init; } = 1f;

	public bool Once { get; init; }
}
