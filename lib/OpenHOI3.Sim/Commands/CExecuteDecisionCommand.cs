using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A decision taken, by its name, in a scope: asked again just before it runs - <c>potential</c> and
/// <c>allow</c> - then its effects run and the country's modifier is made again. Nothing records it,
/// so it may be taken again. See <c>docs/mechanics/events.md</c>, section 9.
/// </summary>
public sealed class CExecuteDecisionCommand : CCommand
{
	public CExecuteDecisionCommand(string decision, CEventScope scope)
	{
		Decision = decision;
		Scope = scope;
	}

	public string Decision { get; }

	public CEventScope Scope { get; }

	public override bool MayExecute(CGameState state)
	{
		return CDecisions.Find(state, Decision) is { } decision && CDecisions.MayTake(state, decision, Scope);
	}

	public override void Execute(CGameState state)
	{
		if (CDecisions.Find(state, Decision) is not { } decision)
		{
			return;
		}
		// Its message goes out before its effects run.
		state.RaiseDecisionTaken(decision, Scope, Taker(state));
		Scope.ResetToSeed();
		CEffects.Run(state, decision.Effects, Scope);
		// The scope's province, where it has one, made again: no other (modifiers.md, section 3).
		if (Scope.Province != 0)
		{
			CProvinceModifiers.RebuildOne(state, state.Province(Scope.Province));
		}
		if (state.Country(Scope.Country) is { } country)
		{
			CCountryModifiers.RebuildOne(state, country);
		}
	}

	/// <summary>
	/// Who took it, for the playthrough record, read from the game as the order runs, which every machine and a replay hold
	/// alike: the AI for a country nobody plays or a stand-in; a person for a country he plays whose diplomacy he keeps - the
	/// AI's foreign minister works for a played country only where it is handed over (<see cref="Settings.CAutomation.AiRuns"/>);
	/// and not known where it is, the minister and the person both able to take one.
	/// </summary>
	private Playthrough.EDecisionTaker Taker(CGameState state)
	{
		if (Scope.Country is not { } country || !state.Played.Contains(country) || state.StandIns.Contains(country))
		{
			return Playthrough.EDecisionTaker.Ai;
		}
		return Settings.CAutomation.HandedOver(state, country, Settings.EAutomation.Diplomacy) ? Playthrough.EDecisionTaker.Unknown : Playthrough.EDecisionTaker.Person;
	}
}
