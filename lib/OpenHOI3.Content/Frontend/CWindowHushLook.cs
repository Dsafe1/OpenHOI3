namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's hush of the music while a window is shown, a <c>window_hush</c> of <c>interface/openhoi/windows.txt</c>: the
/// music muffles and goes down to <see cref="Level"/> of its volume over <see cref="Fade"/> seconds - to nothing, and
/// stopped, its echo ringing on, where the level is nought; when the window goes it comes back over <see cref="Back"/>
/// seconds, from where it stopped. <see cref="Echo"/> is how
/// strong the echo is, nought for none. See <c>docs/mechanics/frontendlook.md</c>, section 8.4.
/// </summary>
public sealed record CWindowHushLook
{
	public string Window { get; init; } = "";
	public float Fade { get; init; } = 0.6f;
	public float Back { get; init; } = 0.8f;
	public float Echo { get; init; } = 0.5f;

	/// <summary>
	/// How loud the music stays while hushed, a share of its volume: above nought it plays on, muffled and quieter - the
	/// usual duck of a pause screen - and is not stopped; nought stops it.
	/// </summary>
	public float Level { get; init; }
}
