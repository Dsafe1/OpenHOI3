using System.Collections.Generic;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Content;

public class TechnologyConditionReaderTests
{
	[Fact]
	public void AConditionalBlockGivesItsTypesTheTechnologyAndReportsWhatItCannotTake()
	{
		var destroyer = new CSubUnitType("destroyer_actual", EUnitBranch.Naval);
		var cruiser = new CSubUnitType("heavy_cruiser", EUnitBranch.Naval);
		var oxygen = new CTechnology("pure_oxygen_powered_torpedo", 1, new CModifier("pure_oxygen_powered_torpedo"));
		oxygen.UnitEffects["destroyer_actual"] = new CSubUnitStats();
		destroyer.Technologies.Add(oxygen);
		var types = new Dictionary<string, CSubUnitType>(System.StringComparer.OrdinalIgnoreCase)
		{
			[destroyer.Key] = destroyer,
			[cruiser.Key] = cruiser,
		};
		var warnings = new List<string>();
		ClausewitzNode root = ClausewitzParser.Parse(
			"pure_oxygen_powered_torpedo = {\n" +
			"\ttrigger = { has_country_flag = cruiser_torpedo_upgrade_flag }\n" +
			"\ttext = OPENHOI_CRUISER_TORPEDOES\n" +
			"\theavy_cruiser = { sea_attack = 0.5 }\n" +
			"\tdestroyer_actual = { sea_attack = 1 }\n" +
			"\tbattleship = { sea_attack = 1 }\n" +
			"}\n" +
			"no_such_technology = { heavy_cruiser = { sea_attack = 1 } }\n");

		CTechnologyConditionReader.Read(root, new[] { oxygen }, types, null, warnings.Add);

		Assert.Contains(oxygen, cruiser.Technologies);
		Assert.True(CTechnologyConditions.IsConditional(oxygen, "heavy_cruiser"));
		Assert.Equal(CFixedPoint.Parse("0.5"), oxygen.UnitEffects["heavy_cruiser"]["sea_attack"]);
		Assert.Equal("OPENHOI_CRUISER_TORPEDOES", oxygen.UnitConditionText);
		// The technology's own type is left as its file has it; an unknown type and an unknown technology are said.
		Assert.False(CTechnologyConditions.IsConditional(oxygen, "destroyer_actual"));
		Assert.Single(destroyer.Technologies);
		Assert.Equal(3, warnings.Count);
		Assert.Contains(warnings, warning => warning.Contains("already changes"));
		Assert.Contains(warnings, warning => warning.Contains("'battleship'"));
		Assert.Contains(warnings, warning => warning.Contains("'no_such_technology' is no technology"));
	}

	[Fact]
	public void ASharedBlockGivesEachOfItsTechnologiesTypesWhatEachGivesTheTypeItIsLike()
	{
		var destroyer = new CSubUnitType("destroyer_actual", EUnitBranch.Naval);
		var heavy = new CSubUnitType("heavy_cruiser", EUnitBranch.Naval);
		var light = new CSubUnitType("light_cruiser", EUnitBranch.Naval);
		CTechnology Torpedoes(string name, string range)
		{
			var technology = new CTechnology(name, 1, new CModifier(name));
			var stats = new CSubUnitStats();
			stats.Values.Set("openhoi_torpedo_distance", CFixedPoint.Parse(range));
			technology.UnitEffects["destroyer_actual"] = stats;
			destroyer.Technologies.Add(technology);
			return technology;
		}
		CTechnology upgrade = Torpedoes("torpedo_upgrade", "0.01");
		CTechnology oxygen = Torpedoes("pure_oxygen_powered_torpedo", "0.1");
		var other = new CTechnology("acoustic_torpedo", 1, new CModifier("acoustic_torpedo"));
		var types = new Dictionary<string, CSubUnitType>(System.StringComparer.OrdinalIgnoreCase)
		{
			[destroyer.Key] = destroyer,
			[heavy.Key] = heavy,
			[light.Key] = light,
		};
		var warnings = new List<string>();
		ClausewitzNode root = ClausewitzParser.Parse(
			"torpedo_cruisers = {\n" +
			"\ttechnologies = { torpedo_upgrade pure_oxygen_powered_torpedo acoustic_torpedo no_such }\n" +
			"\ttrigger = { torpedo_cruisers = 1 }\n" +
			"\ttext = OPENHOI_TORPEDO_CRUISERS\n" +
			"\tlike = destroyer_actual\n" +
			"\ttypes = { heavy_cruiser light_cruiser }\n" +
			"}\n" +
			"torpedo_upgrade = { heavy_cruiser = { sea_attack = 1 } }\n");

		CTechnologyConditionReader.Read(root, new[] { upgrade, oxygen, other }, types, null, warnings.Add);

		Assert.Equal(CFixedPoint.Parse("0.01"), upgrade.UnitEffects["light_cruiser"]["openhoi_torpedo_distance"]);
		Assert.Equal(CFixedPoint.Parse("0.1"), oxygen.UnitEffects["heavy_cruiser"]["openhoi_torpedo_distance"]);
		Assert.True(CTechnologyConditions.IsConditional(oxygen, "heavy_cruiser"));
		Assert.Contains(oxygen, light.Technologies);
		Assert.Equal("OPENHOI_TORPEDO_CRUISERS", upgrade.UnitConditionText);
		Assert.Equal("torpedo_cruisers", oxygen.UnitConditionBlock);
		// A technology with nothing for the type it is like, one that is none, and a second condition are each said.
		Assert.Empty(other.ConditionalTypes);
		Assert.Equal(3, warnings.Count);
		Assert.Contains(warnings, warning => warning.Contains("acoustic_torpedo gives 'destroyer_actual' nothing"));
		Assert.Contains(warnings, warning => warning.Contains("'no_such' is no technology"));
		Assert.Contains(warnings, warning => warning.Contains("already has its condition from 'torpedo_cruisers'"));
	}

	[Fact]
	public void ASharedBlocksTriggerIsGivenToEachOfItsTechnologies()
	{
		var cruiser = new CSubUnitType("heavy_cruiser", EUnitBranch.Naval);
		var upgrade = new CTechnology("torpedo_upgrade", 1, new CModifier("torpedo_upgrade"));
		var oxygen = new CTechnology("pure_oxygen_powered_torpedo", 1, new CModifier("pure_oxygen_powered_torpedo"));
		var types = new Dictionary<string, CSubUnitType>(System.StringComparer.OrdinalIgnoreCase) { [cruiser.Key] = cruiser };
		const string text =
			"torpedo_cruisers = {\n" +
			"\ttechnologies = { torpedo_upgrade pure_oxygen_powered_torpedo }\n" +
			"\ttrigger = { has_country_flag = cruisers }\n" +
			"\theavy_cruiser = { sea_attack = 1 }\n" +
			"}\n";
		var warnings = new List<string>();
		CTechnologyConditionReader.Read(ClausewitzParser.Parse(text), new[] { upgrade, oxygen }, types, null, warnings.Add);
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) },
			System.Array.Empty<CCountry>(), technologies: new[] { upgrade, oxygen });
		var context = new CScriptContext(new CScriptNames());

		CTechnologyConditionTriggerReader.ReadText(text, state, context);

		Assert.Empty(warnings);
		Assert.Empty(context.Problems.All);
		Assert.NotNull(upgrade.UnitCondition);
		Assert.Same(upgrade.UnitCondition, oxygen.UnitCondition);
	}
}
