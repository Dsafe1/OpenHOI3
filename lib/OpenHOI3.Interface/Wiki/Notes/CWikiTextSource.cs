using System;
using OpenHOI3.Sim.Notes;

namespace OpenHOI3.Interface.Wiki.Notes;

/// <summary>
/// What a page of the player's notes reads as its markup is made into a page (<c>docs/mechanics/wiki.md</c>, section 8.1):
/// the Wiki's pages its templates pull, the record its figures are read from, the player's articles its links name, and
/// the day it is read as of. <see cref="CWiki"/> gives one for each page it makes; a test, one of its own.
/// </summary>
public sealed class CWikiTextSource
{
	public CWikiTextSource(CWikiWords words, CPlayerNotes? notes, int today)
	{
		Words = words;
		Notes = notes;
		Today = today;
	}

	public CWikiWords Words { get; }

	/// <summary>The player's notes, whose articles a link may name; null for none.</summary>
	public CPlayerNotes? Notes { get; }

	/// <summary>The game's day as it stands (<c>CDate.DayNumber</c>).</summary>
	public int Today { get; }

	/// <summary>
	/// The day the page is read as of where a template gives none: an old revision's, saved on it; 0 for the page as it
	/// stands.
	/// </summary>
	public int Day { get; init; }

	/// <summary>
	/// The page of the Wiki's at an address - as of its day, where it carries one - made whole; null where it names nothing.
	/// None given: templates are written as their source, muted, and pull nothing (a page's notes in a saved page's box).
	/// </summary>
	public Func<CWikiAddress, CWikiPage?>? Page { get; init; }

	/// <summary>The record as of a day's last hour, 0 the record as it stands; null where none is to be read.</summary>
	public Func<int, CWikiRecord?>? Record { get; init; }

	/// <summary>Whether templates pull from the Wiki: a page is given to pull them from.</summary>
	public bool Pulls => Page is not null;
}
