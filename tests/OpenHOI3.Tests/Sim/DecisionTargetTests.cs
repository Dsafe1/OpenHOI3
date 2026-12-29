using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A decision offered against other countries, an enhanced game's: <c>docs/mechanics/events.md</c>, section 9.1, on
/// <see cref="ScriptWorld"/>'s strip of ground.
/// </summary>
public class DecisionTargetTests
{
	private static readonly CCountryTag Ger = ScriptWorld.Ger;
	private static readonly CCountryTag Pol = ScriptWorld.Pol;
	private static readonly CCountryTag Ita = ScriptWorld.Ita;

	private static List<CDecision> Read(string text, out CScriptContext context, bool enhanced = true)
	{
		context = ScriptFixture.Context(enhanced);
		context.Names.AddCountry(Pol);
		var read = new List<CDecision>();
		CDecisionReader.ReadFile(ScriptFixture.Parse("diplomatic_decisions = { " + text + " }", context), read, context, enhanced);
		return read;
	}

	private static CGameState World(string text)
	{
		CGameState state = ScriptWorld.State();
		state.Decisions = Read(text, out CScriptContext context);
		Assert.Empty(context.Problems.All);
		return state;
	}

	private static IEnumerable<(string, CCountryTag?, bool)> Offered(CGameState state, CCountryTag country) =>
		CDecisions.Offered(state, country).Select(o => (o.Decision.Name, o.Target, o.MayTake));

	private const string Trade = @"
		plain = { effect = { set_country_flag = plain } }
		trade = {
			potential = { tag = GER }
			target = { limit = { NOT = { has_country_flag = shut } } }
			allow = { NOT = { FROM = { has_country_flag = busy } } }
			effect = { set_country_flag = traded FROM = { set_country_flag = sold } }
		}";

	[Fact]
	public void A_figure_may_be_a_variable_of_FROMs_or_THISs_country()
	{
		CGameState state = World(@"trade = {
			potential = { tag = GER }
			target = { limit = { check_variable = { which = stock value = THIS.wanted } } }
			allow = { check_variable = { which = cash value = from.price } }
			effect = {
				set_variable = { which = seller value = FROM.number }
				FROM = { set_variable = { which = buyer value = THIS.number } }
			}
		}");
		state.Country(Ger)!.Variables["wanted"] = CFixedPoint.FromInt(3);
		state.Country(Ger)!.Variables["cash"] = CFixedPoint.FromInt(10);
		state.Country(Ger)!.Variables["number"] = CFixedPoint.FromInt(42);
		state.Country(Pol)!.Variables["stock"] = CFixedPoint.FromInt(3);
		state.Country(Pol)!.Variables["price"] = CFixedPoint.FromInt(10);
		state.Country(Pol)!.Variables["number"] = CFixedPoint.FromInt(88);
		state.Country(Ita)!.Variables["stock"] = CFixedPoint.FromInt(2);

		Assert.Equal(new[] { ("trade", (CCountryTag?)Pol, true) }, Offered(state, Ger));
		state.Country(Pol)!.Variables["price"] = CFixedPoint.FromInt(11);
		Assert.Equal(new[] { ("trade", (CCountryTag?)Pol, false) }, Offered(state, Ger));

		CEffects.Run(state, state.Decisions[0].Effects, CDecisions.ScopeOf(Ger, Pol));
		Assert.Equal(CFixedPoint.FromInt(88), state.Country(Ger)!.Variables["seller"]);
		Assert.Equal(CFixedPoint.FromInt(42), state.Country(Pol)!.Variables["buyer"]);
	}

	[Fact]
	public void It_is_offered_once_for_each_country_its_limit_holds_for_in_the_countries_order()
	{
		CGameState state = World(Trade);

		// Slovakia and the rebels own nothing; Germany is never its own target.
		Assert.Equal(new[] { ("trade", (CCountryTag?)Pol, true), ("trade", Ita, true), ("plain", null, true) }, Offered(state, Ger));
		Assert.Equal(new[] { ("plain", (CCountryTag?)null, true) }, Offered(state, Pol));

		state.Country(Pol)!.Flags.Set("busy");
		Assert.Equal(new[] { ("trade", (CCountryTag?)Ita, true), ("plain", null, true), ("trade", Pol, false) }, Offered(state, Ger));

		List<CDecisionOffer> shown = CDecisions.Offered(state, Ger);
		state.Country(Ita)!.Flags.Set("shut");
		Assert.Equal(new[] { ("plain", (CCountryTag?)null, true), ("trade", Pol, false) }, Offered(state, Ger));
		Assert.False(CDecisions.SameOffer(shown, CDecisions.Offered(state, Ger)));
	}

	[Fact]
	public void In_the_limit_THIS_is_who_takes_it_and_FROM_the_target()
	{
		CGameState state = World("x = { target = { limit = { tag = FROM THIS = { tag = GER } neighbour = THIS } } }");

		Assert.Equal(new[] { Pol }, CDecisions.Offered(state, Ger).Select(o => o.Target!.Value));
		Assert.Empty(CDecisions.Offered(state, Ita));
	}

	[Fact]
	public void Taken_against_one_its_effects_have_the_target_as_FROM()
	{
		CGameState state = World(Trade);
		var command = new CExecuteDecisionCommand("trade", CDecisions.ScopeOf(Ger, Pol));

		Assert.True(command.MayExecute(state));
		command.Execute(state);

		Assert.True(state.Country(Ger)!.Flags.IsSet("traded"));
		Assert.True(state.Country(Pol)!.Flags.IsSet("sold"));
		Assert.False(state.Country(Ita)!.Flags.IsSet("sold"));
	}

	[Fact]
	public void It_is_refused_against_nobody_against_the_taker_and_against_one_that_is_no_target()
	{
		CGameState state = World(Trade);
		state.Country(Ita)!.Flags.Set("shut");
		state.Country(Pol)!.Flags.Set("busy");

		foreach (CCountryTag? target in new CCountryTag?[] { null, Ger, Ita, Pol, ScriptWorld.Slo })
		{
			Assert.False(new CExecuteDecisionCommand("trade", CDecisions.ScopeOf(Ger, target)).MayExecute(state));
		}
	}

	[Fact]
	public void A_history_cannot_take_one_and_says_so()
	{
		CGameState state = World(Trade);
		state.Country(Ger)!.HistoryDecisions.Add("trade");

		Assert.Contains("takes a target", Assert.Single(CDecisions.TakeHistoryAtNewGame(state)));
		Assert.False(state.Country(Ger)!.Flags.IsSet("traded"));
	}

	[Fact]
	public void A_list_cannot_take_one_and_says_so()
	{
		CGameState state = World(Trade);
		var said = new List<string>();

		Assert.Empty(CListedDecisions.Take(state, Ger, new[] { "trade" }, _ => true, said.Add));
		Assert.Contains("takes a target", Assert.Single(said));
	}

	[Fact]
	public void What_is_written_wrong_is_reported_and_a_faithful_game_knows_no_target()
	{
		Read("x = { target = { tag = GER } }", out CScriptContext context);
		Assert.Contains("limit = { }", Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey)));
		Assert.Contains("every other country", Assert.Single(ScriptFixture.Of(context, EScriptProblem.WrongShape)));

		CDecision read = Assert.Single(Read("x = { target = { limit = { tag = GER } } }", out context, enhanced: false));
		Assert.Null(read.Target);
		Assert.Contains("'target'", Assert.Single(ScriptFixture.Of(context, EScriptProblem.UnknownKey)));
	}
}
