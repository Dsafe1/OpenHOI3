namespace OpenHOI3.Content.Frontend;

/// <summary>
/// A mod's title music, <c>title_music</c> of <c>interface/openhoi/frontend.txt</c>: the track, the second its menu's part
/// begins at, the seconds the loading's part takes to fade, the second a loading longer than the drop goes back to, and the
/// second of the track the main menu's entrance begins at - the hit the menu's part leads into, the drop where it is
/// written nowhere. See <c>docs/mechanics/frontendlook.md</c>, section 3.
/// </summary>
public sealed record CTitleMusicLook(string File, float Drop, float FadeOut, float IntroLoop, float Hit)
{
	public const float DefaultFadeOut = 0.6f;
}
