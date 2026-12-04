namespace OpenHOI3.Content.Windows;

/// <summary>
/// A story a mod's pattern found (<c>docs/mechanics/wiki.md</c>, section 6.10): an article with <c>extends = "stories"</c>
/// answers a list of them. Every text may hold links, <c>[[wiki://address|words]]</c>. Its key tells it from the pattern's
/// other stories; its hook is the words after "… that " in the main page's "Did you know"; its subject the page it is
/// told on and its hook leads to; a story still open is shown among the developing stories by its line.
/// </summary>
public sealed class CModWikiStory
{
	public string Key { get; set; } = "";

	public string Title { get; set; } = "";

	public string Hook { get; set; } = "";

	public string Text { get; set; } = "";

	public bool Open { get; set; }

	public string Subject { get; set; } = "";

	public string Developing { get; set; } = "";
}
