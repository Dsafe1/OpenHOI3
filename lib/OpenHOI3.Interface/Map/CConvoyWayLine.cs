using System.Collections.Generic;
using System.Numerics;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The line of a convoy's way as the convoy tool draws it: from harbour to harbour through the middles of its seas, bent
/// as an arrow is, and in one piece over the map's east and west edge, its points then lying beyond it. In the positions
/// file's frame, y counting north. Ours; the arrows of the convoys there are, are <see cref="CConvoyArrows"/>.
/// </summary>
public static class CConvoyWayLine
{
	/// <summary>The corners of the way: each province's middle, a harbour's its naval base's place.</summary>
	public static List<Vector2> Corners(CGameState state, IReadOnlyList<int> path, IReadOnlyList<CMapPosition> navalBases, int mapWidth)
	{
		var corners = new List<Vector2>(path.Count);
		foreach (int id in path)
		{
			Vector2 corner = PlaceOf(state, id, navalBases);
			if (corners.Count > 0)
			{
				float last = corners[^1].X;
				while (corner.X - last > mapWidth / 2f)
				{
					corner.X -= mapWidth;
				}
				while (last - corner.X > mapWidth / 2f)
				{
					corner.X += mapWidth;
				}
			}
			corners.Add(corner);
		}
		return corners;
	}

	/// <summary>The points of the curve through a way's corners, both ends among them; none for a way of fewer than two.</summary>
	public static List<Vector2> Through(IReadOnlyList<Vector2> corners)
	{
		var line = new List<Vector2>();
		foreach (CArrowSample cut in CArrowBand.Build(corners))
		{
			line.Add((cut.Left + cut.Right) / 2f);
		}
		if (line.Count > 0)
		{
			line.Add(corners[^1]);
		}
		return line;
	}

	/// <summary>Where a harbour stands, or the middle of a sea.</summary>
	public static Vector2 PlaceOf(CGameState state, int id, IReadOnlyList<CMapPosition> navalBases)
	{
		CProvince province = state.Province(id);
		// A harbour the positions file gives no place for stands in its province's middle.
		return !province.IsSea && id < navalBases.Count && navalBases[id] is { } place && (place.X != 0 || place.Y != 0)
			? new Vector2(place.X, place.Y)
			: new Vector2(province.CentreX, province.CentreY);
	}
}
