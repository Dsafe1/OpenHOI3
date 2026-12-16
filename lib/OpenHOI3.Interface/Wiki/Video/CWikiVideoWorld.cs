using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The whole map as the video dialog's picker shows it (<c>docs/mechanics/video.md</c>, section 8, <i>The picker</i>): each
/// land province its holder's at one hour of the record - the film's last, so that nothing is shown that the film would
/// not - in the political colours.
/// </summary>
public static class CWikiVideoWorld
{
	public static CWikiMapScene Scene(CWikiRecord r, CWikiMapPlaces places, long hour)
	{
		var scene = new CWikiMapScene { View = new CWikiMapView(0, 0, places.Width, places.Height), Mode = EWikiMapMode.Political };
		scene.Moments.Add(CWikiMapLand.Moment(r, places, Enumerable.Range(1, System.Math.Max(0, places.Shapes.Count - 1)).Where(places.Drawn), "", hour, (_, _) => 0));
		CWikiMapLand.ColourHolders(scene, r);
		return scene;
	}
}
