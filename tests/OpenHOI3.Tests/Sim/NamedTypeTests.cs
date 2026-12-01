using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The original's named unit types, against <c>docs/mechanics/units.md</c>, section 10: the thirty-three keys, a type
/// knowing which of them it is, and the count of a unit's parts by them.
/// </summary>
public class NamedTypeTests
{
	[Fact]
	public void There_are_thirty_three_and_each_has_a_key_of_its_own()
	{
		ENamedType[] all = Enum.GetValues<ENamedType>();
		Assert.Equal(CNamedTypes.Count, all.Length);
		Assert.Equal(33, all.Select(CNamedTypes.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
		foreach (ENamedType named in all)
		{
			Assert.Equal(named, CNamedTypes.Of(CNamedTypes.Key(named)));
		}
	}

	[Theory]
	[InlineData("infantry_brigade", ENamedType.InfantryBrigade)]
	[InlineData("hq_brigade", ENamedType.HqBrigade)]
	[InlineData("bergsjaeger_brigade", ENamedType.BergsjaegerBrigade)]
	[InlineData("cas", ENamedType.Cas)]
	[InlineData("cag", ENamedType.Cag)]
	[InlineData("multi_role", ENamedType.MultiRole)]
	[InlineData("transport_ship", ENamedType.TransportShip)]
	[InlineData("assault_ship", ENamedType.AssaultShip)]
	[InlineData("carrier", ENamedType.Carrier)]
	public void A_type_knows_which_named_type_it_is_by_its_key(string key, ENamedType named)
	{
		Assert.Equal(named, new CSubUnitType(key, EUnitBranch.Land).Named);
		// As the game's list of types finds a key: without case.
		Assert.Equal(named, new CSubUnitType(key.ToUpperInvariant(), EUnitBranch.Land).Named);
	}

	[Theory]
	[InlineData("engineer_brigade")]
	[InlineData("invasion_transport_ship")]
	[InlineData("escort_carrier")]
	[InlineData("infantry")]
	public void Any_other_type_is_none_of_them(string key)
	{
		Assert.Null(new CSubUnitType(key, EUnitBranch.Land).Named);
	}

	[Fact]
	public void The_type_standing_for_a_named_type_is_the_one_under_its_key()
	{
		var marines = new CSubUnitType("marine_brigade", EUnitBranch.Land);
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new OpenHOI3.Sim.Provinces.CProvince(0, "", isSea: false) },
			Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			SubUnitTypes = new Dictionary<string, CSubUnitType>(StringComparer.OrdinalIgnoreCase) { [marines.Key] = marines },
		};
		Assert.Same(marines, CNamedTypes.Find(state, ENamedType.MarineBrigade));
		Assert.Null(CNamedTypes.Find(state, ENamedType.AssaultShip));
	}

	[Fact]
	public void A_units_parts_are_counted_by_named_type_and_in_all()
	{
		var unit = new CUnit(EUnitKind.Air, new OpenHOI3.Sim.Countries.CCountryTag("GER"));
		foreach (string key in new[] { "interceptor", "interceptor", "cas", "rocket_interceptor" })
		{
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType(key, EUnitBranch.Air)));
		}
		CNamedCounts counts = CNamedCounts.Of(unit);
		Assert.Equal(2, counts[ENamedType.Interceptor]);
		Assert.Equal(1, counts[ENamedType.Cas]);
		Assert.Equal(0, counts[ENamedType.Cag]);
		// A type the original does not name is in the whole and in no named count.
		Assert.Equal(4, counts.Total);

		counts.Add(unit.SubUnits[0].Type, -1);
		Assert.Equal(1, counts[ENamedType.Interceptor]);
		Assert.Equal(3, counts.Total);

		CNamedCounts both = counts.With(CNamedCounts.Of(unit));
		Assert.Equal(3, both[ENamedType.Interceptor]);
		Assert.Equal(7, both.Total);
	}

	[Fact]
	public void What_a_type_counts_as_is_the_ais_and_every_other_rule_goes_by_the_types_own_key()
	{
		// As an enhanced game's unit file would have it: a named corps' own brigade counting as the headquarters brigade.
		var corps = new CSubUnitType("eng_i_corps", EUnitBranch.Land) { Named = ENamedType.HqBrigade };
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var pocket = new CSubUnitType("pocket_battleship", EUnitBranch.Naval) { Named = ENamedType.HeavyCruiser };
		var destroyer = new CSubUnitType("destroyer", EUnitBranch.Naval);
		Assert.Null(corps.OwnNamed);
		Assert.Equal(ENamedType.InfantryBrigade, infantry.OwnNamed);

		var owner = new OpenHOI3.Sim.Countries.CCountry
		{
			Tag = new OpenHOI3.Sim.Countries.CCountryTag("ENG"), Name = "Britain", DefinitionFile = "",
		};
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new OpenHOI3.Sim.Provinces.CProvince(0, "", isSea: false) },
			new[] { owner })
		{
			SubUnitTypes = new[] { corps, infantry, pocket, destroyer }.ToDictionary(type => type.Key, StringComparer.OrdinalIgnoreCase),
		};
		var unit = new CUnit(EUnitKind.Corps, owner.Tag);
		unit.SubUnits.Add(new CSubUnit(corps));
		unit.SubUnits.Add(new CSubUnit(infantry));
		owner.Units.Add(unit);

		// The AI's: a headquarters.
		Assert.Equal(CArmyRole.Headquarters, CArmyRole.Of(unit));
		// A script's count of brigades leaves out the original's own headquarters brigade alone, and so counts both.
		Assert.Equal(2, OpenHOI3.Sim.Script.CCountryConditions.Brigades(owner));
		// The player may split it, as the original lets him: it has no brigade keyed hq_brigade.
		Assert.True(CUnitSplit.MaySplit(unit));
		// The builders' ration: a ship that is no capital ship is in the destroyer's group, whatever the AI takes it for.
		Assert.Same(destroyer, CUnitTypeGroup.Of(state, pocket));
	}
}
