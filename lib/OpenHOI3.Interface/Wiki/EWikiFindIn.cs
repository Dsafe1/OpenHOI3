namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Which text of a part of a page a match found in it is in (<see cref="CWikiFind"/>): the part's runs, or one of the
/// plain texts a page, a section, a block, a fold, an infobox row or an entry carries.
/// </summary>
public enum EWikiFindIn
{
	/// <summary>A list of runs - a paragraph, a lead, a cell, an entry, a list's item, an infobox's value - read as one text.</summary>
	Runs,
	/// <summary>The page's title.</summary>
	Title,
	/// <summary>The infobox's title.</summary>
	InfoboxTitle,
	/// <summary>An infobox row's label, a band's too.</summary>
	InfoLabel,
	/// <summary>A section's heading.</summary>
	Heading,
	/// <summary>A block's subheading.</summary>
	Subheading,
	/// <summary>A block's note.</summary>
	Note,
	/// <summary>A fold's label.</summary>
	Label,
	/// <summary>The longer text behind an entry or a run - an event's.</summary>
	Detail,
	/// <summary>The text behind a "[?]" - a section's, a block's or a run's hint - which going to it pins open.</summary>
	Hint,
	/// <summary>
	/// A map's caption: a strip's frame's, a moment's of a map shown a moment at a time - which going to it steps the map
	/// to - or the infobox's map's, held by its scene.
	/// </summary>
	Caption,
	/// <summary>A moment's short name on a slider's bar or a switch's button, which going to it steps the map to.</summary>
	StepName,
}
