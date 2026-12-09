using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page of the Wiki as it is to be drawn (<c>docs/mechanics/wiki.md</c>): its address, what it is, its title, the
/// line under it, its infobox, its lead, its sections, and its statistics - the figures and tables a reader may want,
/// a chapter at the end. What the page says, not how it is drawn: the window draws it (<c>src/Screens/CWikiWindow</c>).
/// </summary>
public sealed class CWikiPage
{
	public CWikiPage(CWikiAddress address, string title)
	{
		Address = address;
		Title = title;
	}

	/// <summary>The page's address; a past page's carries its day (<c>wiki.md</c>, section 9).</summary>
	public CWikiAddress Address { get; set; }

	public string Title { get; }

	/// <summary>What the page is of, "Battle · land": over the page's card and its preview, never over its title.</summary>
	public string Kind { get; init; } = "";

	/// <summary>The line under the title: where it is from, or what it is part of.</summary>
	public List<CWikiRun> From { get; init; } = new();

	/// <summary>A flag beside the title, a country's tag.</summary>
	public string? Flag { get; init; }

	public string InfoboxTitle { get; init; } = "";

	/// <summary>A large flag at the top of the infobox, a country's tag.</summary>
	public string? InfoboxFlag { get; init; }

	/// <summary>
	/// A picture at the top of the infobox: a file under the install (a leader's portrait) or a sprite of the interface's
	/// (a unit's counter, <c>GFX_counter_</c> and its type), as the window's picture lookup takes either.
	/// </summary>
	public string? Picture { get; init; }

	/// <summary>
	/// The picture shown where <see cref="Picture"/> finds none, taken the same way: a province's terrain where it has no
	/// picture of its own, as the game's province window chooses. Null for none.
	/// </summary>
	public string? PictureOr { get; init; }

	/// <summary>Whether only the middle of <see cref="Picture"/> is shown: a counter's symbol without its frame.</summary>
	public bool PictureSymbol { get; init; }

	/// <summary>The province the page's "Show on map" centres the map on, or 0 for a page with no place.</summary>
	public int MapProvince { get; init; }

	/// <summary>
	/// A page laid out in two columns of boxed sections, as an encyclopedia's front page is, with no infobox: the sections
	/// before this index on the left, the rest on the right; 0 for an article's single column.
	/// </summary>
	public int SplitAt { get; set; }

	/// <summary>A mod window's page the window draws by its Lua in the stead of this page's body: its sections are none.</summary>
	public OpenHOI3.Content.Windows.CModPage? ModPage { get; init; }

	public List<CWikiInfoRow> Infobox { get; } = new();

	public List<CWikiRun> Lead { get; } = new();

	/// <summary>
	/// Whether the lead is drawn centred, a line at each of its line breaks, with its countries' flags and every link a link:
	/// the main page's figures and its day. False for an article's lead, which flows as prose.
	/// </summary>
	public bool LeadCentred { get; init; }

	/// <summary>Whether the title and the line under it (<see cref="From"/>) are drawn centred: the main page's. False for an article's, at the left.</summary>
	public bool TitleCentred { get; init; }

	/// <summary>
	/// The page's filters, drawn under its lead and over its contents (<see cref="CWikiFilterBar"/>): an order of battle's.
	/// Null for a page with none.
	/// </summary>
	public CWikiFilterBar? Filters { get; set; }

	public List<CWikiSection> Sections { get; } = new();

	public List<CWikiSection> Statistics { get; } = new();

	/// <summary>
	/// Whether the page has an infobox to draw: a title, a row, a flag or a picture. A list page - the countries', the
	/// mods' index, a search's results - has none, and its tables take the page's width.
	/// </summary>
	public bool HasInfobox => InfoboxTitle.Length > 0 || Infobox.Count > 0 || InfoboxFlag is not null || Picture is not null || InfoboxMap is not null;

	/// <summary>
	/// Muted lines under the title, each its own: what a reader may have meant instead ("For other battles at X, see …"),
	/// the name a page was reached by ("(Redirected from Battle of Pinerolo)"), a year's neighbours. Until the window draws
	/// them, <see cref="CWiki"/> adds them to <see cref="From"/>, a line each (<c>CWiki.NotesInBody</c>).
	/// </summary>
	public List<List<CWikiRun>> Hatnotes { get; } = new();

	/// <summary>A page as it read on a past day: its header, centred under its line, with the steps to its other revisions; null for any other page.</summary>
	public CWikiRevision? Revision { get; set; }

	/// <summary>
	/// The categories the page is in, links to their pages (<c>wiki://category/...</c>) with " · " between them, to be drawn
	/// at its foot - after its statistics - as one line, "Categories: A · B · C". Not in its sections: the window draws it.
	/// </summary>
	public List<CWikiRun> Categories { get; } = new();

	/// <summary>
	/// A map in the infobox, as an encyclopedia's location map or a battle's picture (<c>docs/mechanics/wiki.md</c>, section
	/// 5a): a scene of one moment, drawn at the infobox's width under its picture or flag - in the scene's own mode where it
	/// names one - the moment's caption under it, its legend after. A battle's close-up, a unit's road and battles, a
	/// commander's battles, a province's place, a country's land, a war's fronts; none for a page with no map.
	/// </summary>
	public Maps.CWikiMapScene? InfoboxMap { get; set; }

	/// <summary>
	/// The Trivia chapter, after the statistics: what a reader may enjoy and the encyclopedia does not lean on - rivalries,
	/// streaks, box scores, a country's black and finest days - so that the page looks serious at first glance.
	/// Never the infobox's or the lead's; each section a subject, its rules in a note under it.
	/// Any page may add to it, through <see cref="CWikiTrivia"/>. Drawn under its own heading, as the statistics are.
	/// </summary>
	public List<CWikiSection> Trivia { get; } = new();

	/// <summary>
	/// What an encyclopedia puts at a page's foot, after its statistics and its trivia and before its categories, under no heading and in
	/// none of its contents: succession boxes and navigation boxes - a war's, a campaign's - each a table or a fold of one.
	/// </summary>
	public List<CWikiBlock> Footer { get; } = new();

	/// <summary>
	/// A war's page only: the war in squares (<see cref="CWikiWarSquares"/>), a plain text to copy - one square a month,
	/// coloured by the rule printed under it - made with the page, so that copying it never reads the game.
	/// </summary>
	public string? Squares { get; set; }

	/// <summary>
	/// Whether the page is of a subject the record held nothing of yet on its day (<c>wiki.md</c>, section 9): a line saying
	/// so under its name as it stands, which a reader cut to that day is not shown.
	/// </summary>
	public bool NotYet { get; init; }
}
