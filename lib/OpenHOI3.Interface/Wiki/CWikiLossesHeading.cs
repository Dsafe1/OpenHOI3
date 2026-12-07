namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The band over an infobox's losses (<c>docs/mechanics/wiki.md</c>, section 4): "Casualties and losses" where it tells
/// both men - lost in battle on land, or divisions lost at sea - and ships, convoy ships or air strength; "Casualties" where
/// it tells men alone; "Losses" where it tells no men, only ships, convoy ships or air strength. By the lines the box
/// shows, as an encyclopedia's infobox heads what it lists.
/// </summary>
public static class CWikiLossesHeading
{
	public static string Text(CWikiWords w, bool men, bool materiel) => (men, materiel) switch
	{
		(true, true) => w.Text("WIKI_INFO_CASUALTIES", "Casualties and losses"),
		(true, false) => w.Text("WIKI_INFO_CASUALTIES_ONLY", "Casualties"),
		_ => w.Text("WIKI_INFO_LOSSES", "Losses"),
	};
}
