using System;
using OpenHOI3.Content.Map;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// Where a stack at sea stands beside a land province (<c>docs/mechanics/wiki.md</c>, section 4, <i>The battle's map</i>):
/// off the province's coast on the sea zone, not at the sea zone's own point - a sea zone is wide, and its point may lie
/// hundreds of pixels out, which would stretch a battle's close-up across the sea.
/// </summary>
public static class CWikiMapOffshore
{
	/// <summary>How many ways out of the province's point the sea zone is looked for.</summary>
	public const int Bearings = 64;

	/// <summary>How far out, in map pixels, before the sea zone's own point stands in.</summary>
	public const int Reach = 160;

	/// <summary>How far from the province's point the stack stands at least, in map pixels: about a neighbour's.</summary>
	public const int StandOff = 12;

	/// <summary>
	/// The point off a land province's coast in a sea zone: the way from the province's point (<see cref="CWikiMapPoint.Of"/>)
	/// that reaches the sea zone soonest, the first of those as near; along it, <see cref="StandOff"/> pixels out, or half
	/// that beyond the coast where the coast is further - back toward the coast where that is not the sea zone's, a narrow
	/// water. The sea zone's own point where it lies more than <see cref="Reach"/> pixels away every way. The search runs on
	/// across the map's seam, and the point is the copy beside the province's (<see cref="CWikiMapSeam.Nearest"/>): off a
	/// coast by the seam it may lie past the map's edge, as a view across the seam shows it.
	/// </summary>
	public static CWikiMapPoint Of(CMap map, int province, int sea)
	{
		CWikiMapPoint from = CWikiMapPoint.Of(map, province);
		int coast = int.MaxValue;
		double wayX = 0, wayY = 0;
		for (int bearing = 0; bearing < Bearings; bearing++)
		{
			double angle = 2 * Math.PI * bearing / Bearings, x = Math.Cos(angle), y = Math.Sin(angle);
			for (int step = 1; step <= Reach && step < coast; step++)
			{
				if (map.ProvinceAt(from.X + (int)Math.Round(x * step), from.Y + (int)Math.Round(y * step)) == sea)
				{
					coast = step;
					(wayX, wayY) = (x, y);
					break;
				}
			}
		}
		if (coast == int.MaxValue)
		{
			CWikiMapPoint own = CWikiMapPoint.Of(map, sea);
			return own with { X = CWikiMapSeam.Nearest(own.X, from.X, map.Width) };
		}
		int stand = Math.Max(StandOff, coast + StandOff / 2);
		while (stand > coast && map.ProvinceAt(from.X + (int)Math.Round(wayX * stand), from.Y + (int)Math.Round(wayY * stand)) != sea)
		{
			stand--;
		}
		return new CWikiMapPoint(from.X + (int)Math.Round(wayX * stand), from.Y + (int)Math.Round(wayY * stand), sea);
	}
}
