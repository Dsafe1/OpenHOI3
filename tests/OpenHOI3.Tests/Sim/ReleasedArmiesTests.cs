using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The army a mod gives a released country (<c>docs/mechanics/rebels.md</c>, section 12.1): Slovakia freed on
/// <see cref="RebelWorld"/>'s ground, its capital Posen (3) with one factory, Frankfurt (2) with four.
/// </summary>
public sealed class ReleasedArmiesTests
{
	private static CGameState World(string file, bool enhanced = true)
	{
		CGameState state = RebelWorld.State();
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		}
		CSubUnitType infantry = state.SubUnitTypes["infantry_brigade"];
		infantry.Technologies.Add(RebelWorld.Smallarms);
		infantry.Flags[CUnitAvailability.Active] = true;
		var held = new CSubUnitType("held_back", EUnitBranch.Land);
		held.Flags[CUnitAvailability.Active] = false;
		((Dictionary<string, CSubUnitType>)state.SubUnitTypes)[held.Key] = held;
		state.Province(2).SetBuildingLevel(RebelWorld.Factory, CFixedPoint.FromInt(4));
		CCountry slovakia = state.Country(RebelWorld.Slo)!;
		foreach ((string name, string[] brigades) in new[]
		{
			("line", new[] { "infantry_brigade", "held_back", "partisan_brigade" }), ("reserve", new[] { "partisan_brigade" }),
			("locked", new[] { "held_back", "infantry_brigade" }),
		})
		{
			var template = new CDivisionTemplate(name);
			template.Brigades.AddRange(brigades);
			slovakia.Templates.Add(template);
		}
		CScriptContext context = ScriptFixture.Context(enhanced: true);
		state.ReleasedArmies.AddRange(CReleasedArmyReader.ReadFile(ScriptFixture.Parse(file, context), state, context));
		Assert.Empty(context.Problems.All);
		return state;
	}

	/// <summary>Slovakia freed with the provinces, and its divisions: where each stands and of what.</summary>
	private static string[] Freed(CGameState state, bool byRebels = false, params int[] provinces)
	{
		CRelease.Release(state, provinces.Select(id => state.Province(id)).ToArray(), RebelWorld.Slo, byRebels);
		return Units(state).Select(unit => $"{unit.Location}: {string.Join(" ", unit.SubUnits.Select(brigade => brigade.Type.Key.Replace("_brigade", "")))}").ToArray();
	}

	private static List<CUnit> Units(CGameState state) => state.Country(RebelWorld.Slo)!.Units;

	private const string Original = "infantry infantry infantry";

	[Fact]
	public void Without_an_entry_or_in_a_faithful_game_the_originals_three_infantry_come_in_each_province_with_industry()
	{
		string[] three = { $"2: {Original}", $"3: {Original}" };
		Assert.Equal(three, Freed(World(""), false, 1, 2, 3));
		Assert.Equal(three, Freed(World("all = { division = { template = reserve } }", enhanced: false), false, 1, 2, 3));
		Assert.Equal(three, Freed(World("none = { trigger = { tag = GER } division = { template = reserve } }"), false, 1, 2, 3));
	}

	[Fact]
	public void A_template_is_raised_the_capital_first_without_the_brigades_the_country_may_not_use()
	{
		Assert.Equal(new[] { "3: infantry partisan", "2: infantry partisan" }, Freed(World("all = { division = { template = LINE } }"), false, 1, 2, 3));
		Assert.Equal(new[] { "3: infantry partisan" }, Freed(World("all = { division = { template = line } max_divisions = 1 }"), false, 1, 2, 3));
	}

	[Fact]
	public void An_entry_with_nothing_the_country_can_raise_leaves_it_to_the_next()
	{
		Assert.Equal(new[] { "3: partisan" }, Freed(World(@"
			first = { division = { template = locked } }
			second = { division = { brigade = held_back } }
			third = { division = { template = locked } division = { brigade = partisan_brigade } }"), false, 3));
	}

	[Fact]
	public void The_least_is_raised_without_industry_too_and_goes_round_the_provinces()
	{
		Assert.Equal(new[] { "3: partisan" }, Freed(WithoutIndustry("all = { division = { template = reserve } min_divisions = 1 }"), false, 1, 3));
		Assert.Equal(new[] { "1: partisan" }, Freed(World("all = { division = { template = reserve } min_divisions = 1 }"), false, 1));
		Assert.Empty(Freed(World("all = { division = { template = reserve } }"), false, 1));
		Assert.Equal(new[] { "3: partisan", "2: partisan", "3: partisan" },
			Freed(World("all = { division = { template = reserve } min_divisions = 3 }"), false, 2, 3));
	}

	private static CGameState WithoutIndustry(string file)
	{
		CGameState state = World(file);
		state.Province(3).SetBuildingLevel(RebelWorld.Factory, CFixedPoint.Zero);
		return state;
	}

	[Fact]
	public void No_army_at_all_is_an_answer()
	{
		Assert.Empty(Freed(World("none = { max_divisions = 0 } all = { division = { template = reserve } }"), false, 2, 3));
	}

	[Fact]
	public void Weights_mix_the_divisions_with_nothing_drawn()
	{
		CGameState state = World(@"all = { min_divisions = 8
			division = { template = reserve weight = 3 } division = { brigade = infantry_brigade } }");
		uint seed = state.Seed;
		Assert.Equal(new[] { "partisan", "partisan", "infantry", "partisan", "partisan", "partisan", "infantry", "partisan" },
			Freed(state, false, 3).Select(line => line[3..]));
		Assert.Equal(seed, state.Seed);
	}

	[Fact]
	public void An_entry_for_rebels_is_passed_over_for_anyone_else()
	{
		const string File = "rebels = { cause = rebels division = { template = reserve } } all = { division = { template = line } }";
		Assert.Equal(new[] { "3: partisan" }, Freed(World(File), true, 3));
		Assert.Equal(new[] { "3: infantry partisan" }, Freed(World(File), false, 3));
	}

	[Fact]
	public void The_trigger_is_asked_of_the_released_country_with_the_former_owner_as_FROM()
	{
		const string File = "wrong = { trigger = { tag = GER } max_divisions = 0 } all = { "
			+ "trigger = { NOT = { tag = GER } FROM = { tag = GER } } division = { template = reserve } }";
		Assert.Equal(new[] { "3: partisan" }, Freed(World(File), false, 3));
	}

	[Fact]
	public void Strength_and_technology_are_the_entrys()
	{
		CGameState state = World("all = { division = { brigade = infantry_brigade } strength = 0.5 technology = yes }");
		// Over the 100 a new brigade is made with.
		state.SubUnitTypes["infantry_brigade"].Stats.Values.Set(CSubUnitType.MaxStrength, CFixedPoint.FromInt(130));
		Freed(state, false, 3);
		CSubUnit half = Units(state)[0].SubUnits[0];
		// Slovakia has Germany's three levels by then.
		Assert.Equal(3, half.TechnologyLevels[RebelWorld.Smallarms.Name]);
		CGameState plain = World("all = { division = { brigade = infantry_brigade } }");
		Freed(plain, false, 3);
		CSubUnit whole = Units(plain)[0].SubUnits[0];
		Assert.Equal(0, whole.TechnologyLevels[RebelWorld.Smallarms.Name]);
		Assert.Equal(CFixedPoint.FromInt(100), whole.Strength);
		Assert.Equal(CFixedPoint.FromInt(65), half.Strength);
	}

	[Theory]
	[InlineData("", 0, 0)]
	[InlineData("officers = 0.5", 0, 100)]
	[InlineData("officers = 1", 0, 200)]
	[InlineData("officers = 0.5", 150, 150)]
	public void Officers_are_brought_up_to_a_share_of_what_the_units_call_for_and_never_down(string key, int before, int after)
	{
		CGameState state = World($"all = {{ division = {{ brigade = infantry_brigade brigade = infantry_brigade }} {key} }}");
		state.Defines.Set(OpenHOI3.Sim.Economy.CManpower.MilitarySection, COfficers.MostRatio, CFixedPoint.Parse("1.4"));
		CSubUnitStats stats = state.SubUnitTypes["infantry_brigade"].Stats;
		stats.Values.Set(CSubUnitType.Officers, CFixedPoint.FromInt(100));
		stats.Values.Set(CSubUnitType.DefaultOrganisation, CFixedPoint.FromInt(60));
		CCountry slovakia = state.Country(RebelWorld.Slo)!;
		slovakia.Officers = CFixedPoint.FromInt(before);
		Freed(state, false, 3);
		Assert.Equal(CFixedPoint.FromInt(after), slovakia.Officers);
		// Beginning with what the next hour's count leaves it.
		CFixedPoint begun = Units(state)[0].SubUnits[0].Organisation;
		COfficers.Update(state);
		if (key.Length > 0)
		{
			Assert.True(begun > CFixedPoint.Zero);
			Assert.Equal(COrganisation.Ceiling(state, slovakia, Units(state)[0].SubUnits[0]), begun);
		}
	}

	[Fact]
	public void The_file_reports_what_it_cannot_read()
	{
		CGameState state = World("");
		CScriptContext context = ScriptFixture.Context(enhanced: true);
		List<CReleasedArmyEntry> read = CReleasedArmyReader.ReadFile(ScriptFixture.Parse(@"
			good = { division = { template = line weight = 0 } min_divisions = 1 max_divisions = 6 strength = 50 officers = 50 misspelt = 1 }
			nobody = { division = { template = nowhere } division = { brigade = nothing } }
			turned_round = { division = { template = line } min_divisions = 5 max_divisions = 4 }
			cause = { cause = weather division = { template = line } }
			both = { division = { template = line brigade = infantry_brigade } }", context), state, context);
		Assert.Equal(new[] { "good", "both" }, read.Select(entry => entry.Name));
		Assert.Equal((1, 6, CFixedPoint.One, 1),
			(read[0].MinDivisions, read[0].MaxDivisions, read[0].Strength, read[0].Divisions[0].Weight));
		Assert.Null(read[0].Officers);
		Assert.Empty(read[1].Divisions[0].Brigades);
		Assert.Equal(2, ScriptFixture.Of(context, EScriptProblem.UnknownName).Length);
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey));
		// The weight, the strength, the officers, two divisions of nothing, their entry, the figures, the cause, and both at once.
		Assert.Equal(9, ScriptFixture.Of(context, EScriptProblem.WrongShape).Length);
	}
}
