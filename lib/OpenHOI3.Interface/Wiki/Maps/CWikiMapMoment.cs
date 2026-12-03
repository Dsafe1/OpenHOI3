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

	public List<CWikiMapLayer> Layers { get; } = new();
}
