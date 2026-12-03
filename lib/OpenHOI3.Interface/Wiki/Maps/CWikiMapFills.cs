using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A layer that shades provinces: each province named its shade. A later layer's shade of a province stands over an earlier
/// one's; a province no layer names is sea where it is no province (id 0) and others' land elsewhere.
/// </summary>
public sealed class CWikiMapFills : CWikiMapLayer
{
	public Dictionary<int, CWikiMapShade> Shades { get; } = new();
}
