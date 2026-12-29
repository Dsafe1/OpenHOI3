using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Content;

/// <summary>Reading an enhanced game's own effects, against <c>docs/mechanics/effects.md</c>, section 10.</summary>
public class OwnEffectReaderTests
{
	private static (List<CEffect> Effects, CScriptContext Context) Read(string text, bool enhanced = true)
	{
		CScriptContext context = ScriptFixture.Context(enhanced);
		var effects = new List<CEffect>();
		CEffectReader.ReadInto(effects, ScriptFixture.Parse(text, context), context);
		return (effects, context);
	}

	[Fact]
	public void Every_one_of_them_is_unknown_to_a_faithful_game_and_none_is_a_name_of_the_originals()
	{
		foreach (string keyword in COwnEffectKeywords.All.Keys)
		{
			bool originals = keyword is "set_variable" or "change_variable";
			Assert.Equal(originals, CEffectKeywords.Find(keyword) is not null);
			if (!originals)
			{
				(List<CEffect> effects, CScriptContext context) = Read($"{keyword} = 1", enhanced: false);
				Assert.Empty(effects);
				Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey));
			}
		}
	}

	[Fact]
	public void All_of_them_as_the_documents_write_them_are_read_without_a_word()
	{
		(List<CEffect> effects, CScriptContext context) = Read("""
			if = { limit = { ai = yes } money = 5 else = { money = -5 } }
			set_variable = { which = a value = 3 }
			change_variable = { which = a value = a }
			multiply_variable = { which = a value = 1.5 }
			cap_variable = { which = a max = 10 }
			count_buildings = { which = a building = industry limit = { ai = yes } }
			damage_building = { building = industry damage = 2 }
			damage_building = { building = all share = 0.5 }
			damage_stockpile = { resource = all share = 0.25 }
			damage_stockpile = { resource = crude_oil share = 0.25 }
			damage_units = { strength = 0.2 organisation = 0.5 }
			remove_unit = "I. Armeekorps"
			convert_brigade = { name = "1st" type = infantry_brigade new_name = "2nd" }
			convert_brigade = { name = "1st" type = infantry_brigade strength = 0.5 organisation = 0.5 }
			upgrade_brigade = { name = "1st" type = infantry_brigade new_name = "2nd" progress = 0.4 }
			set_technology = { name = infantry_activation level = a }
			add_leader_trait = { leader = 5 trait = old_guard }
			remove_leader_trait = { leader = 5 trait = old_guard }
			change_leader_skill = { leader = 5 value = -1 }
			change_leader_skill = { leader = 5 value = 1 include_inactive = yes }
			add_leader_trait = { leader = 5 trait = old_guard include_inactive = yes }
			change_leader_skill = { leader = all value = 1 }
			add_leader_trait = { leader = all trait = old_guard include_inactive = yes }
			change_law = free_press
			add_nukes = 1
			add_convoys = { transports = 5 escorts = 2 }
			""");
		CScriptLoader.CheckAcrossFiles(new List<CEvent>(), new List<CDecision>(), context);

		Assert.Equal(26, effects.Count);
		Assert.Equal(0, context.Problems.Count);
	}

	[Fact]
	public void An_ifs_limit_its_effects_and_its_elses_are_told_apart()
	{
		CEffect effect = Read("if = { limit = { ai = yes } money = 5 else = { money = -5 prestige = 1 } }", true).Effects.Single();

		Assert.NotNull(effect.Limit);
		Assert.Equal(new[] { "money" }, effect.Children.Select(child => child.Keyword));
		Assert.Equal(CFixedPoint.FromInt(-5), effect.Otherwise![0].Argument.Amount);
	}

	[Fact]
	public void An_else_anywhere_but_in_an_if_is_unknown_and_an_if_that_asks_nothing_is_reported()
	{
		Assert.NotEmpty(ScriptFixture.Of(Read("random = { chance = 5 else = { money = 1 } }").Context, EScriptProblem.UnknownKey));
		Assert.Contains("no 'limit'", Assert.Single(ScriptFixture.Of(Read("if = { money = 1 }").Context, EScriptProblem.WrongShape)));
	}

	[Fact]
	public void An_event_may_be_written_as_its_number_or_as_a_block_with_its_days()
	{
		(List<CEffect> effects, CScriptContext context) = Read("country_event = 7 country_event = { id = 8 days = 30 } province_event = { id = 9 }");

		Assert.Equal(new long[] { 7, 8, 9 }, effects.Select(effect => CConditions.WholeOf(effect.Argument.Amount)));
		Assert.Equal(CFixedPoint.FromInt(30), CEffects.Field(effects[1], "days")!.Amount);
		Assert.Equal(new[] { 7, 8, 9 }, context.EventReferences.Select(reference => reference.Id));
		Assert.Equal(0, context.Problems.Count);

		Assert.Empty(Read("country_event = { days = 30 }").Effects);
		Assert.NotEmpty(ScriptFixture.Of(Read("country_event = { id = 8 days = 30 }", enhanced: false).Context, EScriptProblem.WrongShape));
	}

	[Fact]
	public void A_key_a_block_does_nothing_without_is_asked_for()
	{
		Assert.Contains("'damage' or 'share'",
			Assert.Single(ScriptFixture.Of(Read("damage_building = { building = industry }").Context, EScriptProblem.WrongShape)));
		Assert.Contains("'type'",
			Assert.Single(ScriptFixture.Of(Read("convert_brigade = { name = \"1st\" }").Context, EScriptProblem.WrongShape)));
	}

	[Fact]
	public void A_name_that_is_none_is_reported_a_building_a_good_a_law_and_a_variable_nobody_sets()
	{
		foreach (string text in new[]
		{
			"damage_building = { building = castle damage = 1 }", "damage_stockpile = { resource = gold share = 0.5 }", "change_law = no_press",
			"add_leader_trait = { leader = 5 trait = clown }",
		})
		{
			Assert.Single(ScriptFixture.Of(Read(text).Context, EScriptProblem.UnknownName));
		}

		CScriptContext context = Read("set_variable = { which = a value = b }").Context;
		Assert.Equal(0, context.Problems.Count);
		CScriptLoader.CheckAcrossFiles(new List<CEvent>(), new List<CDecision>(), context);
		Assert.Contains("'b' is neither a number nor a variable", Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownName)));
	}
}
