using System;
using System.Collections.Generic;
using System.Linq;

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

	/// <summary>The slideshows that say a <c>theme</c>, the frontmost layer's first: each shown in place of <see cref="Slideshow"/> under that theme.</summary>
	public IReadOnlyList<CLoadingSlideshowLook> ThemedSlideshows { get; init; } = Array.Empty<CLoadingSlideshowLook>();

	/// <summary>The loading screen's pictures under the theme the player has chosen; empty for none chosen.</summary>
	public CLoadingSlideshowLook? SlideshowFor(string theme) => theme.Length == 0 ? Slideshow
		: ThemedSlideshows.FirstOrDefault(own => own.Theme.Equals(theme, StringComparison.OrdinalIgnoreCase)) ?? Slideshow;
}
