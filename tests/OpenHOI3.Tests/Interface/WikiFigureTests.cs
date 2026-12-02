using System.Collections.Generic;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Figures the Wiki states that must hold as the game holds them (<c>docs/mechanics/wiki.md</c>): how far a unit went, the
/// map wrapping east to west.
/// </summary>
public class WikiFigureTests
{
	private static readonly CCountryTag Eng = new("ENG");

	private static string Localise(string key) => key;

	/// <summary>A map 5,616 pixels across with a province near each edge and one in the middle, all on one line.</summary>
	private static CGameState Map(int mapWidth) => new(new CDate(1936, 1, 1),
		new[]
		{
			new CProvince(0, "", isSea: false),
			new CProvince(1, "East", isSea: false) { CentreX = 5580, CentreY = 1000 },
			new CProvince(2, "West", isSea: false) { CentreX = 22, CentreY = 1000 },
			new CProvince(3, "Middle", isSea: false) { CentreX = 2800, CentreY = 1000 },
		},
		new[] { new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "" } })
	{ MapWidth = mapWidth };

	[Fact]
	public void A_step_across_the_maps_edge_is_measured_the_short_way_round()
	{
		var record = new CWikiRecord(Map(5616), new CWikiWords(Localise));
		const double KmPerPixel = 40075.0 / 5616;

		// 5,580 to 22 is 58 pixels round the back, not 5,558 across the front.
		Assert.Equal(58 * KmPerPixel, record.Km(1, 2), 6);
		Assert.Equal(58 * KmPerPixel, record.Km(2, 1), 6);
		Assert.Equal(2780 * KmPerPixel, record.Km(1, 3), 6);
		Assert.Equal(2778 * KmPerPixel, record.Km(2, 3), 6);

		// A road east, across the edge and back: four steps, none of them the long way.
		var road = new List<(long Hour, int Province)> { (0, 3), (24, 1), (48, 2), (72, 1) };
		Assert.Equal((2780 + 58 + 58) * KmPerPixel, record.RoadKm(road), 6);
	}

	[Fact]
	public void A_state_with_no_maps_width_takes_its_easternmost_centre_and_does_not_wrap()
	{
		var record = new CWikiRecord(Map(0), new CWikiWords(Localise));
		Assert.Equal(5558 * (40075.0 / 5580), record.Km(1, 2), 6);
	}
}
