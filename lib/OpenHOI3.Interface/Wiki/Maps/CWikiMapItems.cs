using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A layer of things drawn over the land, in order: paths (<see cref="CWikiMapPath"/>), arrows
/// (<see cref="CWikiMapArrow"/>), markers (<see cref="CWikiMapMarker"/>) or labels (<see cref="CWikiMapLabel"/>). A
/// renderer knows a layer by the kind of its items, and skips one of a kind it does not know.
/// </summary>
public sealed class CWikiMapItems<T> : CWikiMapLayer
{
	public List<T> Items { get; } = new();
}
