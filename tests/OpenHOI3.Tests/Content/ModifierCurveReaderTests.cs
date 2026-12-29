using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// A triggered modifier whose values go with a variable, an enhanced game's: <c>docs/mechanics/modifiers.md</c>, section 5.1.
/// </summary>
public class ModifierCurveReaderTests
{
	private const string Labs = @"
		research_labs = {
			trigger = { always = yes }
			scale_by = lab_count
			research_efficiency = { 1 = 0.02 10 = 0.2 50 = 0.6 }
			ic = 0.1
		}";

	private static List<CTriggeredModifier> Read(string text, out CScriptContext context, bool enhanced = true)
	{
		context = ScriptFixture.Context(enhanced);
		var read = new List<CTriggeredModifier>();
		CTriggeredModifierReader.ReadFile(ScriptFixture.Parse(text, context), read, context);
		return read;
	}

	[Theory]
	[InlineData("-3", "0")]
	[InlineData("0", "0")]
	[InlineData("0.5", "0.01")]
	[InlineData("1", "0.02")]
	[InlineData("2", "0.04")]
	[InlineData("3.333", "0.066")]
	[InlineData("10", "0.2")]
	[InlineData("30", "0.4")]
	[InlineData("50", "0.6")]
	[InlineData("900", "0.6")]
	public void Between_two_points_the_value_is_on_the_line_and_beyond_them_it_is_the_ends(string at, string value)
	{
		CTriggeredModifier labs = Assert.Single(Read(Labs, out CScriptContext context));
		Assert.Empty(context.Problems.All);
		Assert.Equal("lab_count", labs.ScaleBy);

		Assert.Equal(CFixedPoint.Parse(value), Assert.Single(labs.Curves).ValueAt(CFixedPoint.Parse(at)));
	}

	[Fact]
	public void A_country_has_the_kinds_that_scale_at_its_variable_and_the_rest_as_written()
	{
		CGameState state = ScriptWorld.State();
		var germany = state.Country(ScriptWorld.Ger)!;
		CTriggeredModifier labs = Assert.Single(Read(Labs, out _));
		state.TriggeredModifiers.Add(labs);

		CCountryModifiers.RebuildOne(state, germany);
		CTriggeredModifiers.Update(state, germany);
		CFixedPoint before = germany.Modifier["research_efficiency"];
		Assert.False(labs.For(germany).Values.ContainsKey("research_efficiency"));
		Assert.Equal(CFixedPoint.Parse("0.1"), labs.For(germany)["ic"]);

		germany.Variables["lab_count"] = CFixedPoint.FromInt(10);
		CCountryModifiers.RebuildOne(state, germany);

		Assert.Equal(CFixedPoint.Parse("0.2"), germany.Modifier["research_efficiency"] - before);
		// Another country's variable is another's.
		Assert.Equal(CFixedPoint.Zero, labs.For(state.Country(ScriptWorld.Pol)!)["research_efficiency"]);
	}

	[Fact]
	public void Nought_may_be_worth_something_and_figures_may_be_below_it()
	{
		CTriggeredModifier read = Assert.Single(Read("x = { scale_by = v ic = { -10 = -0.5 0 = 0.1 10 = 0.2 } }", out CScriptContext context));

		Assert.Empty(context.Problems.All);
		CModifierCurve curve = Assert.Single(read.Curves);
		Assert.Equal(CFixedPoint.Parse("0.1"), curve.ValueAt(CFixedPoint.Zero));
		Assert.Equal(CFixedPoint.Parse("-0.2"), curve.ValueAt(CFixedPoint.FromInt(-5)));
	}

	[Theory]
	[InlineData("x = { ic = { 1 = 0.1 } }", EScriptProblem.WrongShape, "no 'scale_by'")]
	[InlineData("x = { scale_by = v ic = 0.1 }", EScriptProblem.WrongShape, "no value that goes with it")]
	[InlineData("x = { scale_by = v ic = { 1 = 0.1 lots = 0.2 } }", EScriptProblem.WrongShape, "is not a figure")]
	[InlineData("x = { scale_by = v ic = { 1 = 0.1 1 = 0.2 } }", EScriptProblem.Structure, "again")]
	[InlineData("x = { scale_by = v ic = 0.1 ic = { 1 = 0.2 } }", EScriptProblem.Structure, "again")]
	public void What_is_written_wrong_is_reported(string text, EScriptProblem kind, string says)
	{
		Read(text, out CScriptContext context);
		Assert.Contains(ScriptFixture.Of(context, kind), message => message.Contains(says));
	}

	[Fact]
	public void A_faithful_game_knows_neither()
	{
		CTriggeredModifier read = Assert.Single(Read(Labs, out CScriptContext context, enhanced: false));

		Assert.Empty(read.Curves);
		Assert.Contains("scale_by", Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey)));
		Assert.Single(ScriptFixture.Of(context, EScriptProblem.WrongShape));
		Assert.Equal(CFixedPoint.Parse("0.1"), read.Modifier["ic"]);
	}
}
