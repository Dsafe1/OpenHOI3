namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's loading slideshow, <c>loading_slideshow</c> of <c>interface/openhoi/frontend.txt</c>: the folder of its
/// pictures, the seconds from one picture's start to the next's, the seconds of each crossfade, and whether the order is
/// drawn afresh for each loading screen; and where the line is written, null where it is the original's, on the strip; and
/// the mod's Godot scene laid over the pictures, which draws the line itself, null where it has none. See
/// <c>docs/mechanics/frontendlook.md</c>, section 2.
/// </summary>
public sealed record CLoadingSlideshowLook(string Folder, float Hold, float Fade, bool Shuffled, CLoadingLineLook? Line = null,
	string? Scene = null)
{
	/// <summary>The theme of the declared interface it is shown under in place of the slideshow that says none; empty for that one.</summary>
	public string Theme { get; init; } = "";

	public const string DefaultFolder = "gfx/loadingscreens/openhoi";
	public const float DefaultHold = 2f;
	public const float DefaultFade = 0.7f;
	public const float MinimumHold = 0.25f;
}
