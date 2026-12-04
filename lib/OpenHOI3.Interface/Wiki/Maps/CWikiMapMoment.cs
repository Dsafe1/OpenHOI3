using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// One moment of a <see cref="CWikiMapScene"/>: the hour it shows, what it is called under its picture - "As it formed,
/// 13 Sep 1937: 4 divisions" - and the layers drawn over the scene's for it alone.
/// </summary>
public sealed class CWikiMapMoment
{
	public long Hour { get; init; }

	public string Caption { get; init; } = "";

	/// <summary>
	/// Its short name, where a page steps through its moments by name - "At its start", "Germany's side at its largest",
	/// "Today" - on a slider's bar or a switch's button (<see cref="EWikiMapLayout"/>); empty where it has none.
	/// </summary>
	public string Name { get; set; } = "";

	public List<CWikiMapLayer> Layers { get; } = new();
}
