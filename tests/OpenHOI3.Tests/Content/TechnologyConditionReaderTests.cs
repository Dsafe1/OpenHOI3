using System.Collections.Generic;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Sim;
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
}
