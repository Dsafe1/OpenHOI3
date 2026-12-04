using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The view of an encirclement's strip (<c>docs/mechanics/wiki.md</c>, section 5a): a small pocket framed close, with the
/// land beside it and two provinces more each way; a large one as half its size again on each side, as before.
/// </summary>
public class WikiPocketViewTests
{
	/// <summary>
	/// A field of square provinces <paramref name="size"/> pixels a side, <paramref name="across"/> by <paramref name="up"/>,
	/// numbered from 1 a row at a time from the map's corner; each the neighbour of the eight about it; none sea.
	/// </summary>
	private static (CProvinceShape[] Shapes, int[][] Neighbours) Field(int across, int up, int size)
	{
		var shapes = new CProvinceShape[across * up + 1];
		var neighbours = new int[across * up + 1][];
		neighbours[0] = Array.Empty<int>();
		for (int row = 0; row < up; row++)
		{
			for (int column = 0; column < across; column++)
			{
				int id = row * across + column + 1;
				shapes[id] = new CProvinceShape(column * size, row * size, column * size + size - 1, row * size + size - 1, size * size);
				var near = new List<int>();
				for (int dy = -1; dy <= 1; dy++)
				{
					for (int dx = -1; dx <= 1; dx++)
					{
						if ((dx != 0 || dy != 0) && column + dx >= 0 && column + dx < across && row + dy >= 0 && row + dy < up)
						{
							near.Add((row + dy) * across + column + dx + 1);
						}
					}
				}
				neighbours[id] = near.ToArray();
			}
		}
		return (shapes, neighbours);
	}

	[Fact]
	public void A_pocket_of_one_province_is_framed_by_the_land_beside_it_and_two_provinces_more_each_way()
	{
		// Provinces of 12 pixels, 40 by 30 of them; the pocket the one at column 20, row 15.
		(CProvinceShape[] shapes, int[][] neighbours) = Field(40, 30, 12);
		int pocket = 15 * 40 + 20 + 1;
		CWikiMapView view = CWikiPocketMap.View(shapes, neighbours, _ => false, new[] { new HashSet<int> { pocket } }, 480, 360);

		// The pocket and its ring 36 pixels, two provinces more each way 84; 3:2, 126 by 84 - not the far 165 by 110.
		Assert.Equal((126, 84), (view.Width, view.Height));
		// About the pocket's middle, at (246, 186).
		Assert.Equal((246 - 63, 186 - 42), (view.X, view.Y));
		// Every province beside it, where the encircler's counters stand, is in view.
		Assert.All(neighbours[pocket], n => Assert.True(view.X <= shapes[n].MinX && shapes[n].MaxX < view.X + view.Width
			&& view.Y <= shapes[n].MinY && shapes[n].MaxY < view.Y + view.Height));
	}

	[Fact]
	public void A_pocket_whose_far_view_is_more_than_its_least_keeps_it()
	{
		// Eight provinces across and four up, 96 by 48 pixels: 192 by 96 with half again each side, then 3:2, 192 by 128.
		(CProvinceShape[] shapes, int[][] neighbours) = Field(40, 30, 12);
		var land = new HashSet<int>();
		for (int row = 13; row < 17; row++)
		{
			for (int column = 16; column < 24; column++)
			{
				land.Add(row * 40 + column + 1);
			}
		}
		CWikiMapView view = CWikiPocketMap.View(shapes, neighbours, _ => false, new[] { land }, 480, 360);
		Assert.Equal(CWikiMapPainter.View(shapes, land, 480, 360), view);
		Assert.Equal((192, 128), (view.Width, view.Height));
	}

	[Fact]
	public void A_close_view_reaches_by_the_median_land_province_and_leaves_the_sea_beside_it_out_of_its_box()
	{
		// A pocket of one 10-pixel province on a coast: land west of it, a sea of one great province east.
		var shapes = new[]
		{
			default,
			new CProvinceShape(100, 100, 109, 109, 100),
			new CProvinceShape(90, 100, 99, 109, 100),
			new CProvinceShape(110, 0, 999, 999, 890_000),
		};
		var neighbours = new[] { Array.Empty<int>(), new[] { 2, 3 }, new[] { 1 }, new[] { 1 } };
		CWikiMapView view = CWikiPocketMap.View(shapes, neighbours, p => p == 3, new[] { new HashSet<int> { 1 } }, 2000, 1000);

		// The pocket and its western neighbour, 20 by 10, two 10-pixel provinces more each way: 60 by 50, 3:2 75 by 50.
		Assert.Equal((75, 50), (view.Width, view.Height));
		// About the middle of those two, (100, 105): its corner 62.5 west of it, rounded to even.
		Assert.Equal((62, 80), (view.X, view.Y));
	}
}
