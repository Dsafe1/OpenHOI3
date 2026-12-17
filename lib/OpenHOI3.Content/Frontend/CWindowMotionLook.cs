namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's motion for a window, a <c>window_motion</c> of <c>interface/openhoi/windows.txt</c>: the window by its name in
/// the .gui files, and how it comes in as it is shown and goes out as it is hidden - either left out for none. Drawn alone:
/// the window is shown and hidden at once for every screen that asks, and what goes out is a picture of it. See
/// <c>docs/mechanics/frontendlook.md</c>, section 8.
/// </summary>
public sealed record CWindowMotionLook
{
	public string Window { get; init; } = "";
	public CWindowMoveLook? In { get; init; }
	public CWindowMoveLook? Out { get; init; }
}
