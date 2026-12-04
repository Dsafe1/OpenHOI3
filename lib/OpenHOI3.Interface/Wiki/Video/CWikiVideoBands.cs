using System;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// The dark bands a film is letterboxed with (<c>docs/mechanics/video.md</c>, section 1): the shares of the picture's height
/// at its top and its foot that show no map, where the world's whole width is shown on its rows. None in any other film.
/// </summary>
public readonly record struct CWikiVideoBands(double Top, double Bottom)
{
	public static readonly CWikiVideoBands None = new(0, 0);

	public bool Any => Top > 0 || Bottom > 0;

	/// <summary>The bands of a view that runs past the map's rows from <paramref name="south"/> to <paramref name="north"/> (map pixels, y counting north).</summary>
	public static CWikiVideoBands Outside(CWikiMapView view, double south, double north)
	{
		if (view.Height <= 0)
		{
			return None;
		}
		double top = (view.Y + view.Height - north) / view.Height, bottom = (south - view.Y) / view.Height;
		return new CWikiVideoBands(Math.Clamp(top, 0, 0.5), Math.Clamp(bottom, 0, 0.5));
	}
}
