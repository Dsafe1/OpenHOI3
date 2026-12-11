using OpenHOI3.Content.Windows;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page being made in three steps (<see cref="CWiki.Prepare"/>, <see cref="CWiki.Make"/>, <see cref="CWiki.Finish"/>;
/// <c>docs/mechanics/wiki.md</c>, section 5): what it was asked for, the mods' pages and articles gathered on the frame's
/// thread, whose Lua is that thread's, and the page as made so far - or why it could not be.
/// </summary>
public sealed class CWikiMaking
{
	public CWikiMaking(CGameState state, CWikiAddress address, string player, IModPages? pages, IModWiki? wiki)
	{
		State = state;
		Address = address;
		Built = address;
		Player = player;
		Pages = pages;
		Wiki = wiki;
	}

	public CGameState State { get; }

	/// <summary>The address asked for.</summary>
	public CWikiAddress Address { get; }

	/// <summary>The address made: the one asked for, or the page a redirect leads to.</summary>
	public CWikiAddress Built { get; internal set; }

	/// <summary>The country played, which the main page names; empty for none.</summary>
	public string Player { get; }

	/// <summary>The mod window's pages and the mods' articles, as gathered before the page is made.</summary>
	public IModPages? Pages { get; }

	public IModWiki? Wiki { get; }

	/// <summary>The record the page was made from.</summary>
	internal CWikiRecord? Record { get; set; }

	/// <summary>The page made, null where the address names nothing the record holds.</summary>
	public CWikiPage? Page { get; internal set; }

	/// <summary>Why the page could not be made - what was thrown making it - or null where it was.</summary>
	public string? Failure { get; set; }

	/// <summary>
	/// Whether it is made only for a link's preview, which shows its kind, picture and lead: the stories told on its
	/// subject's page are not sifted for it, and the page is not to be shown in a tab.
	/// </summary>
	public bool Preview { get; set; }

	/// <summary>
	/// The text of a page of notes being edited, to be made as its page would be with it saved - the editor's preview
	/// (<c>wiki.md</c>, section 8.1) - in the stead of the text kept; null for the page as it stands. Nothing is written.
	/// </summary>
	public string? Draft { get; set; }

	/// <summary>Whether the page is made for the end-of-game screen, where every country's record is open.</summary>
	public bool EndGame { get; init; }
}
