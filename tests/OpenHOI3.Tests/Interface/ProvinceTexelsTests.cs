using System.Linq;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Each province's texels of a generated map texture (<see cref="CProvinceTexels"/>): what lets the sea's rasters and the fog
/// be written again only where a province changed, and come out as a whole writing would (docs/performance.md, section 18).
/// </summary>
public class ProvinceTexelsTests
{
	[Fact]
	public void A_raster_of_one_sample_a_texel_lists_each_texel_under_its_province_in_order()
	{
		ushort[] samples = { 0, 1, 2, 1, 3, 2, 9 };
		CProvinceTexels texels = CProvinceTexels.Of(samples, 1, 4);

		Assert.Equal(new[] { 1, 3 }, texels.Of(1).ToArray());
		Assert.Equal(new[] { 2, 5 }, texels.Of(2).ToArray());
		Assert.Equal(new[] { 4 }, texels.Of(3).ToArray());
		// Nought, and a number past the provinces, list nothing.
		Assert.True(texels.Of(0).IsEmpty);
		Assert.True(texels.Of(9).IsEmpty);
	}

	[Fact]
	public void A_texel_of_four_samples_is_listed_once_under_each_province_among_them()
	{
		ushort[] samples =
		{
			1, 1, 2, ushort.MaxValue,   // texel 0: provinces 1 and 2, and the mark for no province near one
			2, 2, 2, 2,                 // texel 1: province 2 alone
			0, 3, 1, 3,                 // texel 2: provinces 3 and 1
		};
		CProvinceTexels texels = CProvinceTexels.Of(samples, 4, 4);

		Assert.Equal(new[] { 0, 2 }, texels.Of(1).ToArray());
		Assert.Equal(new[] { 0, 1 }, texels.Of(2).ToArray());
		Assert.Equal(new[] { 2 }, texels.Of(3).ToArray());
	}

	[Fact]
	public void Writing_only_the_changed_provinces_texels_gives_what_a_whole_writing_gives()
	{
		// A raster of 64 texels over five provinces, written whole for one set of colours, then for another by province.
		var samples = new ushort[64];
		for (int i = 0; i < samples.Length; i++)
		{
			samples[i] = (ushort)(i * 7 % 6);
		}
		CProvinceTexels texels = CProvinceTexels.Of(samples, 1, 6);
		uint[] before = { 0, 10, 20, 30, 40, 50 };
		uint[] after = { 0, 10, 21, 30, 44, 50 };
		uint[] Whole(uint[] colours) => samples.Select(id => id > 0 ? colours[id] : 999u).ToArray();

		uint[] written = Whole(before);
		foreach (int id in new[] { 2, 4 })
		{
			foreach (int at in texels.Of(id))
			{
				written[at] = after[id];
			}
		}

		Assert.Equal(Whole(after), written);
	}
}
