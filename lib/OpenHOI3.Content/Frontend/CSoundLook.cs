namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's way with one of the game's sounds, a <c>sound</c> of <c>interface/openhoi/sounds.txt</c>: played at
/// <see cref="Pitch"/> times its own rate - lower below one - and, where <see cref="Once"/>, started only when it is not
/// already sounding, so that several things starting it together are heard once; quieter by <see cref="Volume"/>, cut
/// after <see cref="Length"/> seconds and muffled above <see cref="Muffle"/> Hz where those are given. See
/// <c>docs/mechanics/frontendlook.md</c>, section 8.5.
/// </summary>
public sealed record CSoundLook
{
	/// <summary>The sound's name, as <c>interface/sound.sfx</c> names it.</summary>
	public string Name { get; init; } = "";

	public float Pitch { get; init; } = 1f;

	public bool Once { get; init; }

	/// <summary>A share of the sound's own loudness, nought to one.</summary>
	public float Volume { get; init; } = 1f;

	/// <summary>Seconds it is cut after, a short fade ending it; nought for all of it.</summary>
	public float Length { get; init; }

	/// <summary>The frequency above which it is muffled, in Hz; nought for none.</summary>
	public float Muffle { get; init; }

	/// <summary>Whether its samples are reworked as it is loaded.</summary>
	public bool Reshaped => Volume < 1f || Length > 0f || Muffle > 0f;
}
