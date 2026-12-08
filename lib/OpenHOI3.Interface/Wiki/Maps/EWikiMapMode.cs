namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// How a map scene's land is coloured (<c>docs/mechanics/wiki.md</c>, section 5a): chosen when it is drawn, never when its
/// page is built - every scene carries what each mode needs. A reader chooses between the three of
/// <see cref="CWikiMapColouring.Offered"/>, the mixed first; a new mode is a value at the end and a case in
/// <see cref="CWikiMapColouring"/>.
/// </summary>
public enum EWikiMapMode
{
	/// <summary>
	/// The political colours, the sides' land faded a little and the land of neither side more, the page's subject - a
	/// pocket, a battle's mark - in its own shade over them. What a map is drawn in until the reader chooses another, and
	/// where nothing names one.
	/// </summary>
	Mixed,

	/// <summary>
	/// Each land province its holder's side's colour - the scene's <see cref="CWikiMapScene.Sides"/>, a faction's for a video
	/// (Axis grey, Allies blue, Comintern red), and a campaign's and a war's - a little of its holder's own through it; the
	/// land of no side its holder's colour, pale; the page's subject in its own shade.
	/// </summary>
	Factions,

	/// <summary>
	/// Each land province its holder's colour, as the game's political map colours a country's land: offered over every
	/// map, and a country's own map's, which names it (<see cref="CWikiCountryMap"/>). Not offered from 6 to 8 December 2026.
	/// </summary>
	Political,
}
