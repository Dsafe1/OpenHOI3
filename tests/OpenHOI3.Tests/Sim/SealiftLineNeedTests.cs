using System.Collections.Generic;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>The enhanced fix <c>sealift_line_need</c> (<c>docs/mechanics/moving.md</c>, section 15; <c>docs/enhanced.md</c>, AI).</summary>
public sealed class SealiftLineNeedTests
{
	private static readonly CCountryTag Ger = new("GER");

	[Fact]
	public void An_areas_need_is_raised_to_what_its_positions_want_and_never_lowered()
	{
		// East Prussia needs 10 by its own reckoning and its positions want 14; the mainland needs 41 and wants 32.
		var prussia = new CSupplyArea(Ger);
		prussia.Provinces.Add(1439);
		var mainland = new CSupplyArea(Ger);
		mainland.Provinces.Add(1479);
		var elsewhere = new CSupplyArea(Ger);
		elsewhere.Provinces.Add(2698);
		var areaOf = new Dictionary<int, CSupplyArea> { [1439] = prussia, [1440] = prussia, [1479] = mainland, [2698] = elsewhere };
		var need = new Dictionary<CSupplyArea, long> { [prussia] = 10, [mainland] = 41 };
		var positions = new List<CPosition>
		{
			new(1439, 50_000) { Want = 9 },
			new(1440, 40_000) { Want = 5 },
			new(1479, 60_000) { Want = 32 },
			// A small front's position wants -1000 and counts nothing; an area out of the theatre is not raised.
			new(1440, 10_000) { Want = -1000 },
			new(2698, 10_000) { Want = 7 },
		};
		CSealift.RaiseToLineWants(need, positions, province => areaOf.GetValueOrDefault(province));
		Assert.Equal(14, need[prussia]);
		Assert.Equal(41, need[mainland]);
		Assert.False(need.ContainsKey(elsewhere));
	}
}
