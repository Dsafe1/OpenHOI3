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

	/// <summary>
	/// How what the window shows goes when a screen shows other things in it - the technology screen's tree on another
	/// folder: the window as it was, a picture, goes as <c>out</c> would over the window as it now is. Left out for none.
	/// </summary>
	public CWindowMoveLook? Change { get; init; }
}
