namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A piece of a page's text: words, a link to another page, a country's flag before its name, words in bold, or an
/// entry that opens to a longer text (an event's).
/// </summary>
public sealed record CWikiRun(string Text, CWikiAddress? Link = null, string? Flag = null, bool Bold = false, string? Detail = null)
{
	public static CWikiRun Plain(string text) => new(text);
}
