namespace OpenHOI3.Content.Frontend;

/// <summary>
/// What a mod's <c>interface/openhoi/frontend.txt</c> declares of the front end's look, each part from the frontmost layer
/// whose file has it; null where none does, and all null in a faithful game. See <c>docs/mechanics/frontendlook.md</c>.
/// </summary>
public sealed record CFrontEndLook(CLoadingSlideshowLook? Slideshow, CTitleMusicLook? TitleMusic, CMainMenuLook? MainMenu,
	CLobbyLook? Lobby = null, CGameStartLook? GameStart = null)
{
	/// <summary>Nothing declared: the original's loading screen, title theme, main menu and lobby.</summary>
	public static readonly CFrontEndLook None = new(null, null, null);
}
