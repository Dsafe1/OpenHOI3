using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>The fronts an enhanced mod's map look glows along (<c>docs/mechanics/mapdraw.md</c>, section 9).</summary>
public class MapFrontsTests
{
	// 16 x 4: provinces 1 (columns 0-7) and 2 (8-15).
	private static CMapFronts Fronts()
	{
		var raster = new ushort[16 * 4];
		for (int y = 0; y < 4; y++)
		{
			for (int x = 0; x < 16; x++)
			{
				raster[y * 16 + x] = (ushort)(x < 8 ? 1 : 2);
			}
		}
		return new CMapFronts(16, 4, raster);
	}

	[Fact]
	public void A_border_between_enemies_is_a_front()
	{
		CMapFronts fronts = Fronts();
		// controllers 0 and 1, at war
		byte[] bytes = fronts.Make(new[] { -1, 0, 1 }, new[] { false, true, true, false }, 2);
		Assert.Equal(8, fronts.Width);
		Assert.Equal(0, bytes[3]);
		Assert.Equal(0, bytes[4]);
		Assert.True(bytes[0] > bytes[2]);
	}

	[Fact]
	public void A_border_between_friends_is_none()
	{
		CMapFronts fronts = Fronts();
		byte[] bytes = fronts.Make(new[] { -1, 0, 1 }, new[] { false, false, false, false }, 2);
		Assert.All(bytes, b => Assert.Equal(255, b));
	}
}
