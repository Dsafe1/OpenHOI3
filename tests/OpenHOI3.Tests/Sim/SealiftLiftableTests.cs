using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The enhanced fix <c>sealift_liftable</c>: a unit is shipped only where all its country's transports together can lift it
/// (<c>docs/mechanics/moving.md</c>, section 15; <c>docs/enhanced.md</c>). The weights are BlackICE's: a transport ship
/// carries 120, an infantry brigade weighs 20 and a garrison detachment 9020.
/// </summary>
public sealed class SealiftLiftableTests
{
	private static readonly CCountryTag Fra = new("FRA");

	private static int _nextId;

	private static CUnit Unit(CCountry country, EUnitKind kind, EUnitBranch branch, string key, string stat, int value, int count)
	{
		var type = new CSubUnitType(key, branch);
		type.Stats.Values.Set(stat, CFixedPoint.FromInt(value));
		var unit = new CUnit(kind, Fra) { Id = ++_nextId, Location = 1, Name = key };
		for (int index = 0; index < count; index++)
		{
			var brigade = new CSubUnit(type) { Id = ++_nextId, Unit = unit };
			CUnits.RebuildStats(brigade);
			unit.SubUnits.Add(brigade);
		}
		country.Units.Add(unit);
		return unit;
	}

	[Fact]
	public void A_unit_heavier_than_every_transport_together_is_not_liftable_and_a_division_of_the_line_is()
	{
		var france = new CCountry { Tag = Fra, Name = "FRA", DefinitionFile = "" };
		// Seven transports: 840 between them.
		Unit(france, EUnitKind.Navy, EUnitBranch.Naval, "transport_ship", "transport_capability", 120, 7);
		CUnit fortress = Unit(france, EUnitKind.Division, EUnitBranch.Land, "garrison_detachment", CSubUnitType.TransportWeight, 9020, 1);
		CUnit infantry = Unit(france, EUnitKind.Division, EUnitBranch.Land, "infantry_brigade", CSubUnitType.TransportWeight, 20, 3);

		Assert.Equal(840, CSealift.SumCapacity(france));
		Assert.False(CSealift.IsLiftable(france, fortress));
		Assert.True(CSealift.IsLiftable(france, infantry));
	}

	[Fact]
	public void With_no_transports_at_all_only_a_unit_that_weighs_nothing_is_liftable()
	{
		var france = new CCountry { Tag = Fra, Name = "FRA", DefinitionFile = "" };
		CUnit infantry = Unit(france, EUnitKind.Division, EUnitBranch.Land, "infantry_brigade", CSubUnitType.TransportWeight, 20, 3);
		CUnit weightless = Unit(france, EUnitKind.Division, EUnitBranch.Land, "headquarters", CSubUnitType.TransportWeight, 0, 1);

		Assert.False(CSealift.IsLiftable(france, infantry));
		Assert.True(CSealift.IsLiftable(france, weightless));
	}
}
