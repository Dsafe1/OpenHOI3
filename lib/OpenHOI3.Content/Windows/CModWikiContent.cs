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
}
