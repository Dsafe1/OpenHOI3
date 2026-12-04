using System;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The end-of-game screen's way into the Wiki. A window of a mod's own, <see cref="WindowName"/>, declared in its
/// <c>interface/openhoi</c> folder - which the original never opens, so that the original's <c>back_end</c> is as it
/// was - is put into the screen at the place its declaration gives it, where the game has a Wiki; its button
/// <see cref="ButtonName"/> opens the Wiki on its main page. A mod that declares none has none: the engine adds nothing
/// and words nothing but the tooltip. See <c>docs/mechanics/endgame.md</c>, section 3, and <c>wiki.md</c>, section 1.
/// </summary>
public static class CEndGameWiki
{
	/// <summary>The window put into <c>back_end</c>, measured from it as its declaration says.</summary>
	public const string WindowName = "openhoi_endscreen_wiki";

	/// <summary>Its button, which opens the Wiki on its main page; its text the declaration's own <c>buttonText</c>.</summary>
	public const string ButtonName = "wiki";

	/// <summary>The button's tooltip, one of the Wiki's words: a mod's localisation may give the key.</summary>
	public const string TooltipKey = "WIKI_ENDSCREEN_TOOLTIP";

	public const string TooltipEnglish = "The Wiki: the chronicle of this playthrough, from its first day to its last.";

	/// <summary>
	/// The declaration the screen puts in: the mod's window where its interface declares one and the game has a Wiki;
	/// else null. A game with no record has no Wiki and no way to it, as the top bar's declared button is put away.
	/// </summary>
	public static CGuiWindowType? Declared(CGuiTypes types, bool wiki) => wiki ? types.FindWindow(WindowName) : null;

	/// <summary>The button's tooltip: the localisation's where it gives the key, else the English.</summary>
	public static string Tooltip(Func<string, string> localise) => new CWikiWords(localise).Text(TooltipKey, TooltipEnglish);
}
