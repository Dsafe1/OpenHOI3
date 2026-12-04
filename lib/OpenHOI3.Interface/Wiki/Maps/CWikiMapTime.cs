using System.Linq;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A layer as a moment at an hour shows it (<c>docs/mechanics/wiki.md</c>, section 5a): the changes of the land made by
/// then (<see cref="CWikiMapChanges.At"/>), each timed path through its points of then (<see cref="CWikiMapPath.At"/>), the
/// timed markers standing then (<see cref="CWikiMapMarker.StandsAt"/>). A layer with nothing keyed by time is itself, so
/// that a scene of none costs nothing.
/// </summary>
public static class CWikiMapTime
{
	public static CWikiMapLayer At(CWikiMapLayer layer, long hour)
	{
		switch (layer)
		{
			case CWikiMapChanges changes:
				return changes.At(hour);
			case CWikiMapItems<CWikiMapPath> paths when paths.Items.Any(path => path.IsTimed):
			{
				var cut = new CWikiMapItems<CWikiMapPath>();
				cut.Items.AddRange(paths.Items.Select(path => path.At(hour)));
				return cut;
			}
			case CWikiMapItems<CWikiMapMarker> markers when markers.Items.Any(marker => marker.IsTimed):
			{
				var cut = new CWikiMapItems<CWikiMapMarker>();
				cut.Items.AddRange(markers.Items.Where(marker => marker.StandsAt(hour)));
				return cut;
			}
			default:
				return layer;
		}
	}
}
