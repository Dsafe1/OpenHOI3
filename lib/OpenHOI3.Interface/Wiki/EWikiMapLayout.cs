namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How the window lays out a strip's frames (<see cref="CWikiMapStrip.Layout"/>; <c>docs/mechanics/wiki.md</c>, section 5a):
/// a map's cost is the map it covers, not its size on the screen, so a page shows one picture a section where its moments
/// are the same place changing. A saved page shows every frame whatever the layout, as a gallery.
/// </summary>
public enum EWikiMapLayout
{
	/// <summary>Each frame one under another, four fifths of the page wide: a map a page of notes copies with none named.</summary>
	Column,

	/// <summary>One picture stepped through by the slider, the moment's name on it, with <i>Play</i>: a war's fronts, a campaign's course.</summary>
	Slider,

	/// <summary>One picture and a button a moment, named, the one shown marked: a country's land at its largest and today.</summary>
	Switch,

	/// <summary>The frames side by side, small, each with its caption under it, as an encyclopedia's gallery: an encirclement's.</summary>
	Row,
}
