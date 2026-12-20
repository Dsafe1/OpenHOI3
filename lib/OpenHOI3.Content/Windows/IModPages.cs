using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Windows;

/// <summary>
/// The windows a mod defines, as the screen asks for them: which there are, a page gathering what it shows, and a page
/// drawing itself. The mod's Lua answers (<c>OpenHOI3.Lua</c>'s <c>CLuaWindows</c>); the screen knows nothing of Lua.
/// <c>docs/mechanics/modwindows.md</c>.
/// </summary>
public interface IModPages
{
	/// <summary>The pages, in the menu's order.</summary>
	IReadOnlyList<CModPage> Pages { get; }

	/// <summary>
	/// A page reads the game and keeps what it will show: asked now and then while the page is open, and never while
	/// the game's hours run beside the frame.
	/// </summary>
	void Collect(CGameState state, CModPage page, CCountryTag player);

	/// <summary>
	/// A page draws itself from what it last gathered, every frame it is open - while hours run too, so it is given no
	/// game to ask. A page whose drawing failed says why in its window until it is gathered again.
	/// </summary>
	void Draw(CModPage page, CCountryTag player, IModWindowCanvas canvas);

	/// <summary>
	/// A native page fills its window, each frame it is up, from what it last gathered: no game is asked. A page whose
	/// filling fails is reported once and left as it stands until it is gathered again.
	/// </summary>
	void Fill(CModPage page, CCountryTag player, INativeWindowCanvas canvas);

	/// <summary>
	/// The orders the pages have given since they were last taken, in the order given - and they are taken with it. A
	/// page changes nothing itself: the screen posts these to the game as a player's orders are posted.
	/// </summary>
	IReadOnlyList<OpenHOI3.Sim.Commands.CCommand> TakePosted();

	/// <summary>
	/// Whether a page asked, as it drew, to gather again at once - what it shows hangs on a choice just made - and the
	/// asking is taken with it. The screen then gathers the page as soon as the game may be read.
	/// </summary>
	bool TakeRefresh();

	/// <summary>
	/// The Wiki's page a page asked to open as it drew (<c>OpenHOI3.Wiki.Open</c>) - an address, <c>wiki://leader/272</c> -
	/// or null; the asking is taken with it. The Wiki opens it (<c>docs/mechanics/wiki.md</c>, section 6).
	/// </summary>
	string? TakeWikiOpen();

	/// <summary>
	/// The province a page asked the map centred on as it drew (<c>OpenHOI3.Map.CentreOn</c>), or 0; the asking is taken
	/// with it. The map's camera moves to it, which is the screen's alone and no order of the game's
	/// (<c>docs/mechanics/modwindows.md</c>, section 6.10).
	/// </summary>
	int TakeMapCentre();
	/// What a native page's window drawn by a mod's scene is handed to show: the page's <c>Scene(data, player)</c> answer,
	/// or with none what its <c>Collect</c> last answered, as JSON - asking no game. Null where the page has nothing to
	/// hand or fails (<c>docs/mechanics/nativepages.md</c>, section 7).
	/// </summary>
	string? SceneData(CModPage page, CCountryTag player);

	/// <summary>
	/// What the scene of a native page's window asked of the page - <c>window.PageAct(action, value)</c> - done by the
	/// page's <c>Act(action, value, player)</c> where the game may be read: what it posts is the player's order, taken with
	/// <see cref="TakePosted"/>.
	/// </summary>
	void Act(CGameState state, CModPage page, CCountryTag player, string action, string value);
}
