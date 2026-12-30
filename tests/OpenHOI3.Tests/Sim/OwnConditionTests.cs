using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Sim;

/// <summary>An enhanced game's conditions of its own: <c>docs/mechanics/triggers.md</c>, section 9.</summary>
public class OwnConditionTests
{
	private static bool Holds(CGameState state, string text) =>
		CConditions.Holds(state, ScriptWorld.Condition(text, enhanced: true), CEventScope.Start(ScriptWorld.Ger));

	[Theory]
	[InlineData("value = 10", true)]
	[InlineData("value = 10.001", false)]
	[InlineData("min = 10 max = 10", true)]
	[InlineData("min = 5 max = 9.999", false)]
	[InlineData("min = 11 max = 20", false)]
	[InlineData("max = 10", true)]
	[InlineData("max = 9", false)]
	[InlineData("value = other", true)]
	[InlineData("min = other", true)]
	[InlineData("max = other", false)]
	[InlineData("min = other max = more", true)]
	[InlineData("value = never", true)]
	[InlineData("max = never", false)]
	public void A_variable_is_asked_for_a_least_and_a_most_each_a_number_or_another_variable(string asks, bool holds)
	{
		CGameState state = ScriptWorld.State();
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		germany.Variables["v"] = CFixedPoint.FromInt(10);
		germany.Variables["other"] = CFixedPoint.FromInt(7);
		germany.Variables["more"] = CFixedPoint.FromInt(12);

		Assert.Equal(holds, Holds(state, $"check_variable = {{ which = v {asks} }}"));
		// Named as a figure, a variable is not made by the asking.
		Assert.False(germany.Variables.ContainsKey("never"));
	}

	[Fact]
	public void A_post_is_asked_for_the_type_its_minister_is_in_that_post()
	{
		CGameState state = ScriptWorld.State();
		var minister = new CMinister(12, "A minister");
		minister.SetType("head_of_state", new CMinisterType(new OpenHOI3.Sim.Modifiers.CModifier("prince_of_terror")));
		minister.SetType("foreign_minister", new CMinisterType(new OpenHOI3.Sim.Modifiers.CModifier("silent_lawyer")));
		Assert.False(Holds(state, "head_of_state = prince_of_terror"));

		state.Country(ScriptWorld.Ger)!.Government["head_of_state"] = minister;
		Assert.True(Holds(state, "head_of_state = prince_of_terror"));
		Assert.False(Holds(state, "head_of_state = silent_lawyer"));
		Assert.True(Holds(state, "head_of_state = 12"));
		Assert.False(Holds(state, "head_of_state = 13"));
		// A faithful game reads the name as the number 0.
		Assert.False(CConditions.Holds(state, ScriptWorld.Condition("head_of_state = prince_of_terror", enhanced: false), CEventScope.Start(ScriptWorld.Ger)));
	}

	[Theory]
	[InlineData("prince_of_terror", true, 0, 0)]
	[InlineData("prince_of_terrors", true, 1, 0)]
	[InlineData("prince_of_terror", false, 0, 1)]
	public void A_minister_type_nobody_has_is_reported_and_a_faithful_game_wants_a_number(string value, bool enhanced, int unknown, int shape)
	{
		CScriptContext context = ScriptFixture.Context(enhanced);
		CTrigger all = CTrigger.All();
		CTriggerReader.ReadInto(all, ScriptFixture.Parse("head_of_state = " + value, context), context);
		Assert.Equal(unknown, ScriptFixture.Of(context, EScriptProblem.UnknownName).Length);
		Assert.Equal(shape, ScriptFixture.Of(context, EScriptProblem.WrongShape).Length);
	}

	[Fact]
	public void One_that_was_never_set_is_nought_and_below_nought_is_a_most_that_holds()
	{
		CGameState state = ScriptWorld.State();
		Assert.True(Holds(state, "check_variable = { which = unset max = 0 }"));
		state.Country(ScriptWorld.Ger)!.Variables["debt"] = CFixedPoint.FromInt(-4);
		Assert.True(Holds(state, "check_variable = { which = debt max = 0 }"));
		Assert.False(Holds(state, "check_variable = { which = debt value = 0 }"));
	}

	[Fact]
	public void A_check_that_names_no_figure_is_reported_and_a_faithful_game_knows_no_min()
	{
		CScriptContext context = ScriptFixture.Context(enhanced: true);
		CTrigger all = CTrigger.All();
		CTriggerReader.ReadInto(all, ScriptFixture.Parse("check_variable = { which = v }", context), context);
		Assert.Contains("'value' or 'min' or 'max'", Assert.Single(ScriptFixture.Of(context, EScriptProblem.WrongShape)));

		context = ScriptFixture.Context();
		CTriggerReader.ReadInto(all, ScriptFixture.Parse("check_variable = { which = v min = 2 } lost_unit = x", context), context);
		Assert.Equal(2, ScriptFixture.Of(context, EScriptProblem.UnknownKey).Length);
	}

	[Fact]
	public void No_unit_is_lost_but_while_on_unit_losts_events_are_asked()
	{
		CGameState state = ScriptWorld.State();
		Assert.False(Holds(state, "lost_unit = \"Bismarck\""));
		state.UnitLost = "Bismarck";
		Assert.True(Holds(state, "lost_unit = \"Bismarck\""));
		Assert.False(Holds(state, "lost_unit = \"bismarck\""));
	}
}
