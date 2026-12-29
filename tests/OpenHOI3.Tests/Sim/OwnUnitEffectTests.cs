using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// An enhanced game's own effects on units - <c>remove_unit</c>, <c>convert_brigade</c>, <c>upgrade_brigade</c> and
/// <c>damage_units</c> - against <c>docs/mechanics/effects.md</c>, sections 10.3 and 10.4. What the last two do in a battle
/// is in <see cref="LandCombatTests"/>.
/// </summary>
public class OwnUnitEffectTests
{
	private static readonly CCountryTag Ger = new("GER");
	private const int Berlin = 1;
	private const int Baltic = 2;

	private static readonly CTechnology Rifles = new("rifles", 9, new CModifier("rifles"));
	private static readonly CTechnology Boots = new("boots", 9, new CModifier("boots"));
	private static readonly CTechnology Tracks = new("tracks", 9, new CModifier("tracks"));

	private static CSubUnitType Type(string key, EUnitBranch branch, int strength, int organisation, params CTechnology[] technologies)
	{
		var type = new CSubUnitType(key, branch);
		type.Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(strength));
		type.Stats.Values.Set(CSubUnitType.DefaultOrganisation, CFixedPoint.FromInt(organisation));
		type.Stats.Values.Set(CSubUnitStats.BuildCostIc, CFixedPoint.FromInt(4));
		type.Stats.Values.Set(CSubUnitStats.BuildTime, CFixedPoint.FromInt(100));
		type.Technologies.AddRange(technologies);
		return type;
	}

	private static (CGameState State, CCountry Germany) World()
	{
		var germany = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = Berlin, Manpower = CFixedPoint.FromInt(100) };
		germany.TechnologyLevels["rifles"] = 5;
		germany.TechnologyLevels["tracks"] = 4;
		var types = new[]
		{
			Type("infantry_brigade", EUnitBranch.Land, 30, 40, Rifles, Boots), Type("armour_brigade", EUnitBranch.Land, 60, 20, Rifles, Tracks),
			Type("destroyer", EUnitBranch.Naval, 100, 30), Type("interceptor", EUnitBranch.Air, 100, 30),
		};
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(Berlin, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(Baltic, "Baltic", isSea: true),
			},
			new[] { germany }, technologies: new[] { Rifles, Boots, Tracks })
		{
			SubUnitTypes = types.ToDictionary(type => type.Key),
			LastUnitId = 100,
		};
		return (state, germany);
	}

	private static CUnit Unit(CGameState state, CCountry country, string name, string type, int brigades = 2, EUnitKind kind = EUnitKind.Division,
		int location = Berlin)
	{
		var unit = new CUnit(kind, country.Tag) { Id = ++state.LastUnitId, Name = name, Location = location, Base = kind == EUnitKind.Air ? location : 0 };
		for (int i = 1; i <= brigades; i++)
		{
			CSubUnitType of = state.SubUnitTypes[type];
			var brigade = new CSubUnit(of)
			{
				Id = ++state.LastUnitId, Name = $"{name} {i}", Unit = unit,
				Strength = of.Stats[CSubUnitType.MaxStrength], Highest = of.Stats[CSubUnitType.MaxStrength],
				Organisation = of.Stats[CSubUnitType.DefaultOrganisation], Experience = CFixedPoint.FromInt(12),
			};
			brigade.Stats.CopyFrom(of.Stats);
			unit.SubUnits.Add(brigade);
		}
		country.Units.Add(unit);
		state.ForgetPositions();
		return unit;
	}

	private static void Run(CGameState state, string text, int province = 0)
	{
		CEffects.Run(state, Effects(text), CEventScope.Start(Ger, province));
	}

	/// <summary>The effect as the reader makes it, the armour of these tests put in the place of the fixture's headquarters.</summary>
	private static List<CEffect> Effects(string text)
	{
		List<CEffect> effects = ScriptWorld.Effects(text.Replace("armour_brigade", "hq_brigade"), enhanced: true);
		foreach (CEffect effect in effects)
		{
			for (int i = 0; i < effect.Fields.Count; i++)
			{
				if (effect.Fields[i].Argument.Text == "hq_brigade")
				{
					effect.Fields[i] = new CScriptField(effect.Fields[i].Key, new CScriptArgument("armour_brigade", false));
				}
			}
		}
		return effects;
	}

	[Fact]
	public void A_unit_goes_at_the_hours_end_with_what_it_has_its_name_matched_whole()
	{
		(CGameState state, CCountry germany) = World();
		CUnit first = Unit(state, germany, "1. Division", "infantry_brigade");
		CUnit second = Unit(state, germany, "2. Division", "infantry_brigade");

		Run(state, "remove_unit = \"1. division\" remove_unit = \"3. Division\"");
		Assert.Empty(state.PendingUnitRemovals);
		Run(state, "remove_unit = \"1. Division\"");
		Assert.Contains(first, germany.Units);
		CPendingUnitRemovals.Drain(state);

		Assert.Equal(new[] { second }, germany.Units);
		Assert.True(first.IsRemoved);
	}

	[Fact]
	public void A_converted_brigade_keeps_its_place_its_experience_and_the_levels_both_types_know()
	{
		(CGameState state, CCountry germany) = World();
		CUnit unit = Unit(state, germany, "1. Division", "infantry_brigade");
		CSubUnit brigade = unit.SubUnits[0];
		brigade.TechnologyLevels["rifles"] = 2;                                 // three behind its country
		brigade.TechnologyLevels["boots"] = 1;
		brigade.Strength = CFixedPoint.FromInt(15);                             // half of 30
		brigade.Organisation = CFixedPoint.FromInt(10);                         // a quarter of 40
		int id = brigade.Id;

		Run(state, "convert_brigade = { name = \"1. Division 1\" type = armour_brigade new_name = \"Panzer\" }");

		Assert.Same(unit, brigade.Unit);
		Assert.Equal(2, unit.SubUnits.Count);
		Assert.Contains(brigade, unit.SubUnits);
		Assert.Equal((id, "Panzer", "armour_brigade"), (brigade.Id, brigade.Name, brigade.Type.Key));
		Assert.Equal(CFixedPoint.FromInt(12), brigade.Experience);
		Assert.Equal((2, 4), (brigade.TechnologyLevels["rifles"], brigade.TechnologyLevels["tracks"]));
		Assert.Equal(CFixedPoint.FromInt(30), brigade.Strength);                // half of 60
		Assert.Equal(CFixedPoint.FromInt(5), brigade.Organisation);             // a quarter of 20
		Assert.Empty(germany.Constructions);
		Assert.Equal(CFixedPoint.FromInt(100), germany.Manpower);
	}

	[Theory]
	[InlineData("0.4", 24)]
	[InlineData("1", 60)]
	[InlineData("7", 60)]
	[InlineData("-1", 0)]
	public void A_conversion_may_say_what_share_of_the_new_types_strength_the_brigade_has(string share, int strength)
	{
		(CGameState state, CCountry germany) = World();
		CSubUnit brigade = Unit(state, germany, "1. Division", "infantry_brigade").SubUnits[0];
		brigade.Strength = CFixedPoint.FromInt(15);
		brigade.Organisation = CFixedPoint.FromInt(10);

		Run(state, $"convert_brigade = {{ name = \"1. Division 1\" type = armour_brigade strength = {share} }}");

		Assert.Equal(CFixedPoint.FromInt(strength), brigade.Strength);
		Assert.True(brigade.Highest >= brigade.Strength);
		Assert.Equal(CFixedPoint.FromInt(5), brigade.Organisation);             // the share it had, a quarter
		Assert.Equal(CFixedPoint.FromInt(100), germany.Manpower);

		// One already of the type takes the strength all the same.
		Run(state, "convert_brigade = { name = \"1. Division 1\" type = armour_brigade strength = 0.5 }");
		Assert.Equal(CFixedPoint.FromInt(30), brigade.Strength);
	}

	[Theory]
	[InlineData("0.5", 8)]
	[InlineData("3", 16)]
	[InlineData("0", 0)]
	public void A_conversion_may_say_what_share_of_the_organisation_it_may_have_the_brigade_has(string share, int organisation)
	{
		(CGameState state, CCountry germany) = World();
		germany.OfficerRatio = CFixedPoint.Parse("0.8");                        // so the armour's 20 is 16 at the most
		CSubUnit brigade = Unit(state, germany, "1. Division", "infantry_brigade").SubUnits[0];
		brigade.Strength = CFixedPoint.FromInt(15);

		Run(state, $"convert_brigade = {{ name = \"1. Division 1\" type = armour_brigade organisation = {share} }}");

		Assert.Equal(CFixedPoint.FromInt(organisation), brigade.Organisation);
		Assert.Equal(CFixedPoint.FromInt(30), brigade.Strength);                // the share it had, a half
	}

	[Fact]
	public void An_upgraded_brigade_comes_back_at_full_strength_and_with_no_organisation()
	{
		(CGameState state, CCountry germany) = World();
		CUnit unit = Unit(state, germany, "1. Division", "infantry_brigade");
		unit.SubUnits[0].Strength = CFixedPoint.FromInt(15);
		Run(state, "upgrade_brigade = { name = \"1. Division 1\" type = armour_brigade progress = 1 }");

		OpenHOI3.Sim.Construction.CBuildQueue.Deliver(state, germany, germany.Constructions[0]);

		// This strip of ground has no area to place it in, so it waits, and is joined by hand as its line would join it.
		CUnit waiting = Assert.Single(germany.Deployments);
		OpenHOI3.Sim.Construction.CDeployment.Join(state, germany, waiting, unit);
		CSubUnit back = Assert.Single(unit.SubUnits, each => each.Type.Key == "armour_brigade");
		Assert.Equal((CFixedPoint.FromInt(60), CFixedPoint.Zero), (back.Strength, back.Organisation));
		Assert.Equal(CFixedPoint.FromInt(12), back.Experience);
	}

	[Fact]
	public void A_brigade_converted_without_a_new_name_keeps_its_own_and_one_to_another_arm_is_left_alone()
	{
		(CGameState state, CCountry germany) = World();
		CSubUnit brigade = Unit(state, germany, "1. Division", "infantry_brigade").SubUnits[0];
		CSubUnit ship = Unit(state, germany, "Fleet", "destroyer", kind: EUnitKind.Navy, location: Baltic).SubUnits[0];

		Run(state, "convert_brigade = { name = \"Fleet 1\" type = armour_brigade } convert_brigade = { name = \"1. Division 1\" type = armour_brigade }");

		Assert.Equal(("1. Division 1", "armour_brigade"), (brigade.Name, brigade.Type.Key));
		Assert.Equal("destroyer", ship.Type.Key);
	}

	[Fact]
	public void An_upgraded_brigade_goes_on_the_queue_under_its_new_name_with_the_share_of_the_work_done()
	{
		(CGameState state, CCountry germany) = World();
		CUnit unit = Unit(state, germany, "1. Division", "infantry_brigade");

		Run(state, "upgrade_brigade = { name = \"1. Division 1\" type = armour_brigade new_name = \"Panzer\" progress = 0.25 }");

		Assert.Single(unit.SubUnits);
		CConstruction line = Assert.Single(germany.Constructions);
		Assert.Equal((unit.Id, "Panzer", "armour_brigade"), (line.Target, line.Brigades[0].Name, line.Brigades[0].Type.Key));
		Assert.NotNull(line.Brigades[0].Upgrade);
		Assert.True(line.Duration > CFixedPoint.Zero);
		Assert.Equal(line.Duration * CFixedPoint.Parse("0.25"), line.Progress);
	}

	[Fact]
	public void Everything_in_a_province_is_hit_but_an_air_unit_away_from_its_base()
	{
		(CGameState state, CCountry germany) = World();
		CSubUnit brigade = Unit(state, germany, "1. Division", "infantry_brigade").SubUnits[0];
		CSubUnit wing = Unit(state, germany, "Wing", "interceptor", kind: EUnitKind.Air).SubUnits[0];
		CUnit flying = Unit(state, germany, "Away", "interceptor", kind: EUnitKind.Air);
		flying.Base = Baltic;
		CSubUnit ship = Unit(state, germany, "Fleet", "destroyer", kind: EUnitKind.Navy).SubUnits[0];
		CSubUnit elsewhere = Unit(state, germany, "Far", "destroyer", kind: EUnitKind.Navy, location: Baltic).SubUnits[0];

		Run(state, "damage_units = { strength = 0.2 organisation = 0.5 }", province: Berlin);

		Assert.Equal((CFixedPoint.FromInt(24), CFixedPoint.FromInt(20)), (brigade.Strength, brigade.Organisation));
		Assert.Equal((CFixedPoint.FromInt(80), CFixedPoint.FromInt(15)), (wing.Strength, wing.Organisation));
		Assert.Equal((CFixedPoint.FromInt(80), CFixedPoint.FromInt(15)), (ship.Strength, ship.Organisation));
		Assert.Equal(CFixedPoint.FromInt(100), flying.SubUnits[0].Strength);
		Assert.Equal(CFixedPoint.FromInt(100), elsewhere.Strength);
	}
}
