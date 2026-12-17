namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's hush of the music while a window is shown, a <c>window_hush</c> of <c>interface/openhoi/windows.txt</c>: the
/// music dies away through an echo, muffled, over <see cref="Fade"/> seconds and stops, its echo ringing on; when the
/// window goes it plays on from where it stopped, coming back over <see cref="Back"/> seconds. <see cref="Echo"/> is how
/// strong the echo is, nought for none. See <c>docs/mechanics/frontendlook.md</c>, section 8.4.
/// </summary>
public sealed record CWindowHushLook
{
	public string Window { get; init; } = "";
	public float Fade { get; init; } = 0.6f;
	public float Back { get; init; } = 0.8f;
	public float Echo { get; init; } = 0.5f;
}
