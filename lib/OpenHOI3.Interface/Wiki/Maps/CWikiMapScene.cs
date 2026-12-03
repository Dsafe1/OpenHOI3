using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// What a map on a page says, apart from how it is drawn (<c>docs/mechanics/wiki.md</c>, section 5a): the part of the map
/// it shows, the layers under every moment, the moments it steps through - an encirclement's three, a unit's service a
/// step at a time - each with layers of its own, and the legend of its shades. Plain data, built on the worker with the
/// page; a renderer draws a moment as the base layers and then the moment's, in order, and skips a layer it does not know.
/// </summary>
public sealed class CWikiMapScene
{
	public CWikiMapView View { get; init; }

	/// <summary>Drawn under every moment's own.</summary>
	public List<CWikiMapLayer> Layers { get; } = new();

	public List<CWikiMapMoment> Moments { get; } = new();

	/// <summary>A swatch and a label for each shade the moments show, in order.</summary>
	public List<(CWikiMapShade Shade, string Label)> Legend { get; } = new();

	/// <summary>Everything a moment shows, bottom first: the scene's layers, then its own.</summary>
	public IEnumerable<CWikiMapLayer> LayersOf(CWikiMapMoment moment) => Layers.Concat(moment.Layers);
}
