using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// One picture of a <see cref="CWikiMapStrip"/>: what it shows - "As it formed, 13 Sep 1937" - the hour it shows, and
/// for each province in its view its role and who held it then, a province not named being sea or none.
/// </summary>
public sealed class CWikiMapFrame
{
	public string Caption { get; init; } = "";

	public long Hour { get; init; }

	public Dictionary<int, EWikiMapRole> Roles { get; } = new();

	/// <summary>Who held each land province then, a country's tag; empty where nobody did.</summary>
	public Dictionary<int, string> Controllers { get; } = new();
}
