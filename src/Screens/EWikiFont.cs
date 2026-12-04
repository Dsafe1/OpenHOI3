namespace OpenHOI3.Screens;

/// <summary>The faces and sizes the Wiki draws in (<see cref="CImGuiTypeface.Wiki"/>), each at the text size the reader chose.</summary>
public enum EWikiFont
{
	/// <summary>The body's text.</summary>
	Body,
	/// <summary>The body's text, bold.</summary>
	Bold,
	/// <summary>Bold, a little larger: the infobox's title, a statistic's heading, a preview's title.</summary>
	Minor,
	/// <summary>A section's heading, and the statistics' chapter.</summary>
	Section,
	/// <summary>The page's title.</summary>
	Title,
	/// <summary>The body's text, italic: a page of the player's notes (<c>wiki.md</c>, section 8.1).</summary>
	Italic,
	/// <summary>The body's text, bold and italic.</summary>
	BoldItalic,
}
