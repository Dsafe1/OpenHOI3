using System.Collections.Generic;

namespace OpenHOI3.Content.Windows;

/// <summary>
/// A section of a mod's article: its heading, its paragraphs - each a text, links written <c>[[wiki://country/GER|Germany]]</c>
/// - and a table, its columns' headings and its rows of cells, where it has one. Whether it stands in the statistics
/// chapter rather than the body.
/// </summary>
public sealed class CModWikiSection
{
	public string Heading { get; set; } = "";

	public List<string> Paragraphs { get; } = new();

	public List<string> Columns { get; } = new();

	public List<List<string>> Rows { get; } = new();

	public bool Statistics { get; set; }
}
