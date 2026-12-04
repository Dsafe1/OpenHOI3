namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// How a map scene's land is coloured (<c>docs/mechanics/wiki.md</c>, section 5a): chosen when it is drawn, never when its
/// page is built - every scene carries what each mode needs. A new mode is a value at the end and a case in
/// <see cref="CWikiMapColouring"/>.
/// </summary>
public enum EWikiMapMode
{
	/// <summary>Each province its role's shade: greys for the sides and the land around, the page's subject - a pocket - red.</summary>
	Roles,

	/// <summary>Each land province its holder's colour, as the game's political map colours a country's land.</summary>
	Political,

	/// <summary>The political colours, the land of neither side faded and the page's subject in its role's shade over them.</summary>
	Mixed,

	/// <summary>
	/// Each land province its holder's side's colour - the scene's <see cref="CWikiMapScene.Sides"/>, a faction's for a video
	/// (Axis grey, Allies blue, Comintern red), and a campaign's and a war's - a little of its holder's own through it; the
	/// land of no side its holder's colour, pale; the page's subject in its own shade.
	/// </summary>
	Factions,
}
