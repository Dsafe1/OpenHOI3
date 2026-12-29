using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Sim.Events;

/// <summary>
/// Which decisions a country is offered and may take, and finding one by name. Only the
/// diplomatic decisions are ever offered. See <c>docs/mechanics/events.md</c>, sections 9 and 12.
/// </summary>
public static class CDecisions
{
	/// <summary>
	/// The decisions offered to a country - the diplomatic ones whose <c>potential</c> holds - in the
	/// order the list shows them: those that may be taken first, in reverse file order, then those
	/// that may not, in file order. One that takes a target is offered once for each it has, together, in the countries' order.
	/// </summary>
	public static List<CDecisionOffer> Offered(CGameState state, CCountryTag country)
	{
		var taken = new List<CDecisionOffer>();
		var refused = new List<CDecisionOffer>();
		foreach (CDecision decision in state.Decisions)
		{
			if (decision.Group != EDecisionGroup.Diplomatic)
			{
				continue;
			}
			CEventScope scope = ScopeOf(country);
			if (!CConditions.Holds(state, decision.Potential, scope))
			{
				continue;
			}
			if (decision.Target is not null)
			{
				int first = 0;
				foreach (CCountryTag target in Targets(state, decision, scope))
				{
					if (CConditions.Holds(state, decision.Allow, ScopeOf(country, target)))
					{
						taken.Insert(first++, new CDecisionOffer(decision, true, target));
					}
					else
					{
						refused.Add(new CDecisionOffer(decision, false, target));
					}
				}
			}
			else if (CConditions.Holds(state, decision.Allow, scope))
			{
				taken.Insert(0, new CDecisionOffer(decision, true));
			}
			else
			{
				refused.Add(new CDecisionOffer(decision, false));
			}
		}
		taken.AddRange(refused);
		return taken;
	}

	/// <summary>
	/// Whether two lists of offered decisions are the same decisions, in the same order, each taken or not as before:
	/// what an enhanced game's fix <c>fresh_screens</c> asks each hour to know whether the list on the screen is still
	/// the one to show (<c>docs/mechanics/events.md</c>, section 12).
	/// </summary>
	public static bool SameOffer(IReadOnlyList<CDecisionOffer> shown, IReadOnlyList<CDecisionOffer> offered)
	{
		if (shown.Count != offered.Count)
		{
			return false;
		}
		for (int index = 0; index < shown.Count; index++)
		{
			if (shown[index].Decision != offered[index].Decision || shown[index].MayTake != offered[index].MayTake
				|| shown[index].Target != offered[index].Target)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// The scope a country's decisions are asked and taken in: the country, a seed of nought and nothing else - but the
	/// target as FROM, for a decision that takes one.
	/// </summary>
	public static CEventScope ScopeOf(CCountryTag country, CCountryTag? target = null)
	{
		return CEventScope.Start(country, fromCountry: target, randomState: 0);
	}

	/// <summary>
	/// The countries a decision that takes a target has for the scope's country now, in the order the countries are declared:
	/// every other that owns a province and that its <c>target</c> block holds for. Its <c>potential</c> is not asked here.
	/// </summary>
	public static List<CCountryTag> Targets(CGameState state, CDecision decision, CEventScope scope)
	{
		var targets = new List<CCountryTag>();
		foreach (CCountry other in state.Countries)
		{
			if (IsTarget(state, decision, scope, other.Tag))
			{
				targets.Add(other.Tag);
			}
		}
		return targets;
	}

	/// <summary>Whether a country is one of the decision's targets, asked in its own scope with THIS who takes it and FROM itself.</summary>
	public static bool IsTarget(CGameState state, CDecision decision, CEventScope scope, CCountryTag other)
	{
		if (decision.Target is not { } limit || other == scope.Country || CCountryLists.OwnedCount(state, other) <= 0)
		{
			return false;
		}
		CEventScope taker = Against(scope, other);
		return CConditions.Holds(state, limit, taker.With(other, 0));
	}

	/// <summary>A scope of the same country and state of chance, a target its FROM.</summary>
	public static CEventScope Against(CEventScope scope, CCountryTag? target)
	{
		return CEventScope.Start(scope.Country, scope.Province, target, randomState: scope.Seed);
	}

	/// <summary>A decision by its name: the diplomatic ones first, then the political.</summary>
	public static CDecision? Find(CGameState state, string name)
	{
		return Find(state, name, EDecisionGroup.Diplomatic) ?? Find(state, name, EDecisionGroup.Political);
	}

	/// <summary>
	/// What a new game does with the decisions each country's history says it has taken (<c>decision = name</c>, less
	/// any <c>remove_decision</c>, by the start date): for each, in the history's order, the decision of that name - the
	/// political ones looked in first, then the diplomatic, the reverse of <see cref="Find(CGameState, string)"/> - and
	/// its effect run in the country's scope, one scope for all the country's decisions so that each draws on where the
	/// one before left its chance. Neither <c>potential</c> nor <c>allow</c> is asked, and nothing is told. Answers the
	/// names no decision has, each with its country, for the caller to report. See <c>docs/mechanics/events.md</c>,
	/// section 13.
	/// </summary>
	public static List<string> TakeHistoryAtNewGame(CGameState state)
	{
		var unknown = new List<string>();
		foreach (CCountry country in state.Countries)
		{
			if (country.HistoryDecisions.Count == 0)
			{
				continue;
			}
			CEventScope scope = ScopeOf(country.Tag);
			foreach (string name in country.HistoryDecisions)
			{
				if ((Find(state, name, EDecisionGroup.Political) ?? Find(state, name, EDecisionGroup.Diplomatic)) is { } decision)
				{
					if (decision.Target is not null)
					{
						unknown.Add($"{country.Tag} has decision '{name}', which takes a target a history cannot name");
						continue;
					}
					CEffects.Run(state, decision.Effects, scope);
				}
				else
				{
					unknown.Add($"{country.Tag} has unknown decision '{name}'");
				}
			}
		}
		return unknown;
	}

	/// <summary>
	/// Whether it may be taken now: its state of chance set back to its seed, then <c>potential</c> and <c>allow</c>. One that
	/// takes a target asks its <c>potential</c> with no FROM, as it is offered, and then whether the scope's FROM is a target.
	/// </summary>
	public static bool MayTake(CGameState state, CDecision decision, CEventScope scope)
	{
		scope.ResetToSeed();
		if (decision.Target is not null)
		{
			return scope.FromCountry is { } target && CConditions.Holds(state, decision.Potential, Against(scope, null))
				&& IsTarget(state, decision, scope, target) && CConditions.Holds(state, decision.Allow, scope);
		}
		return CConditions.Holds(state, decision.Potential, scope) && CConditions.Holds(state, decision.Allow, scope);
	}

	private static CDecision? Find(CGameState state, string name, EDecisionGroup group)
	{
		foreach (CDecision decision in state.Decisions)
		{
			if (decision.Group == group && decision.Name.Equals(name, StringComparison.Ordinal))
			{
				return decision;
			}
		}
		return null;
	}
}
