using System;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Who took a decision, as the playthrough record tells it (<c>decision</c>'s <c>by</c>; <c>docs/mechanics/playthrough.md</c>,
/// section 3): the AI for a country nobody plays or a stand-in, a person for a country he plays whose diplomacy he keeps,
/// not known for one whose diplomacy he handed over - read from the game as the order runs; and the column kept through a
/// save and a load, on <see cref="ScriptWorld"/>'s ground.
/// </summary>
public class PlaythroughDecisionTakerTests
{
	private static CGameState World()
	{
		CGameState state = ScriptWorld.State();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Decisions = new[] { new CDecision("test_decision", EDecisionGroup.Diplomatic, "decisions/test.txt", 1) };
		state.Playthrough.Start(state);
		return state;
	}

	private static void Take(CGameState state, OpenHOI3.Sim.Countries.CCountryTag country) =>
		new CExecuteDecisionCommand("test_decision", CDecisions.ScopeOf(country)).Execute(state);

	private static EDecisionTaker[] Takers(CGameState state)
	{
		CPlaythroughTable taken = state.Playthrough.TableNamed("decision")!;
		return Enumerable.Range(0, taken.Count).Select(row => (EDecisionTaker)taken[row, taken.ColumnOf("by")]).ToArray();
	}

	[Fact]
	public void A_decision_is_told_as_the_ais_a_persons_or_not_known_by_who_runs_its_country()
	{
		CGameState state = World();
		Take(state, ScriptWorld.Ger);
		state.Played.Add(ScriptWorld.Pol);
		Take(state, ScriptWorld.Pol);
		state.StandIns.Add(ScriptWorld.Ita);
		Take(state, ScriptWorld.Ita);
		// Diplomacy handed to the AI: its minister and the person may both take one.
		state.Automation.Flags[(int)EAutomation.Diplomacy] = 1;
		Take(state, ScriptWorld.Pol);
		Assert.Equal(new[] { EDecisionTaker.Ai, EDecisionTaker.Person, EDecisionTaker.Ai, EDecisionTaker.Unknown }, Takers(state));
	}

	[Fact]
	public void Who_took_a_decision_is_kept_through_a_save_and_a_load()
	{
		CGameState state = World();
		state.Played.Add(ScriptWorld.Pol);
		Take(state, ScriptWorld.Ger);
		Take(state, ScriptWorld.Pol);
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);

		CGameState loaded = World();
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(writer.Text).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		Assert.Equal(new[] { EDecisionTaker.Ai, EDecisionTaker.Person }, Takers(loaded));
		CPlaythroughTable taken = loaded.Playthrough.TableNamed("decision")!;
		Assert.Equal("test_decision", loaded.Playthrough.Texts.Text(taken[1, taken.ColumnOf("decision")]));
	}

	[Fact]
	public void An_older_rows_two_figures_read_with_who_not_known()
	{
		CGameState state = World();
		CPlaythroughTable taken = state.Playthrough.TableNamed("decision")!;
		taken.Add(state.TotalHours, state.Playthrough.Texts.Of("GER"), state.Playthrough.Texts.Of("test_decision"));
		Assert.Equal(new[] { EDecisionTaker.Unknown }, Takers(state));
	}
}
