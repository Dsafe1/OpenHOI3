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

	/// <summary>
	/// Under the Wiki's fog of war (section 10), the day the reader sees a subject's page at: 0 for the page as it stands,
	/// or -1 where the reader has no page of it to open. Null with no rule: every subject as it stands.
	/// </summary>
	public Func<CWikiAddress, int>? Seen { get; init; }

	/// <summary>Whether the reader has no page of a subject to open (<see cref="Seen"/>): it is told as one the record does not hold.</summary>
	public bool Hidden(CWikiAddress subject) => Seen?.Invoke(subject) < 0;

	/// <summary>
	/// The record a figure or a name of <paramref name="subject"/> is read from: as of <paramref name="day"/> (0 as it
	/// stands), and no later than the day the reader sees the subject's own page at (<see cref="Seen"/>) - what a note
	/// reads of a foreign country is what that country's page gives, not its figures of today. Null where no record is to
	/// be read, or the reader has no page of the subject.
	/// </summary>
	public CWikiRecord? RecordOf(CWikiAddress subject, int day = 0)
	{
		int seen = Seen?.Invoke(subject) ?? 0;
		if (seen < 0)
		{
			return null;
		}
		int at = seen > 0 ? (day > 0 ? Math.Min(day, seen) : seen) : day;
		return Record?.Invoke(at > 0 && at < Today ? at : 0);
	}

	/// <summary>Whether templates pull from the Wiki: a page is given to pull them from.</summary>
	public bool Pulls => Page is not null;
}
