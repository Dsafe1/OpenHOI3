using System.Collections.Generic;

namespace OpenHOI3.Content.Windows;

/// <summary>
/// What a mod's article answers as it is built (<see cref="IModWiki.Build"/>): its lead, its infobox's rows - a label and
/// a value, or a band of a label alone - and its sections. Every text may hold links, <c>[[wiki://address|words]]</c>.
/// An article that adds to the Wiki's own pages answers sections alone.
/// </summary>
public sealed class CModWikiContent
{
	public string Lead { get; set; } = "";

	public List<(string Label, string Value)> Infobox { get; } = new();

	public List<CModWikiSection> Sections { get; } = new();

	/// <summary>A story pattern's rule, printed with each of its stories: an article with <c>extends = "stories"</c>.</summary>
	public string Definition { get; set; } = "";

	/// <summary>A story pattern's matches: an article with <c>extends = "stories"</c>.</summary>
	public List<CModWikiStory> Stories { get; } = new();
}
