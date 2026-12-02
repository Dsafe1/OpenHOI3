using System.Collections.Generic;
using OpenHOI3.Sim;

namespace OpenHOI3.Content.Windows;

/// <summary>
/// The articles a mod writes for the Wiki, as the Wiki asks for them: which there are, and one built - its own page, or
/// what it adds to one of the Wiki's. The mod's Lua answers (<c>OpenHOI3.Lua</c>'s <c>CLuaWiki</c>); the Wiki knows nothing
/// of Lua. <c>docs/mechanics/wiki.md</c>, section 6.
/// </summary>
public interface IModWiki
{
	/// <summary>The articles, by category and order.</summary>
	IReadOnlyList<CModWikiEntry> Entries { get; }

	/// <summary>
	/// An article built - asked only while the game runs no hours, so it may read the game - for the country played (empty
	/// for none) and, where it adds to the Wiki's pages, the page's id; null where it failed, which is reported.
	/// </summary>
	CModWikiContent? Build(CGameState state, CModWikiEntry entry, string player, string id);
}
