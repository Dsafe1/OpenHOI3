using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// The conditions on what script has left - flags, variables and the modifiers an event gave:
/// <c>docs/mechanics/effects.md</c>, sections 3 and 6.
/// </summary>
public static class CMarkConditions
{
	public static bool TryAnswer(CGameState state, CTrigger trigger, CEventScope scope, out bool answer)
	{
		CCountry? country = state.Country(scope.Country);
		CProvince here = CConditions.Here(state, scope);
		string name = trigger.Argument.Text;
		switch (trigger.Keyword)
		{
			case "has_country_flag":
				answer = country?.Flags.IsSet(name) ?? false;
				return true;
			case "has_global_flag":
				// Ours: the enhanced mode's gate holds without being set (CEnhancedGate).
				answer = state.Flags.IsSet(name) || CEnhancedGate.Holds(state, name);
				return true;
			case "has_province_flag":
				answer = here.Flags.IsSet(name);
				return true;
			case "check_variable":
				answer = country is not null && CheckVariable(state, country, trigger, scope);
				return true;
			case "lost_unit":
				// An enhanced game's: the brigade, ship or wing an on_unit_lost is being asked about; none at any other time.
				answer = name.Length > 0 && name.Equals(state.UnitLost, System.StringComparison.Ordinal);
				return true;
			case "has_country_modifier":
				// Its time is not looked at.
				answer = country is not null && state.FindStaticModifier(name) is { } forCountry
					&& CMarkEffects.Holds(country.EventModifiers, forCountry);
				return true;
			case "has_province_modifier":
				answer = state.FindStaticModifier(name) is { } forProvince && CMarkEffects.Holds(here.EventModifiers, forProvince);
				return true;
			default:
				answer = false;
				return false;
		}
	}

	/// <summary>
	/// The variable is at least the value; one that is not there is made, at nought, by asking. An enhanced game's block may
	/// give a <c>min</c> and a <c>max</c> too, both of them included, and any of the three as another variable of the
	/// country's, or of FROM's or THIS's - which asking does not make.
	/// </summary>
	private static bool CheckVariable(CGameState state, CCountry country, CTrigger trigger, CEventScope scope)
	{
		string which = "";
		CFixedPoint? least = null;
		CFixedPoint? most = null;
		foreach (CScriptField field in trigger.Fields)
		{
			if (field.Key == "which")
			{
				which = field.Argument.Text;
			}
			else if (field.Key == "value")
			{
				least = Higher(least, CScriptValue.Of(state, field.Argument, scope));
			}
			else if (field.Key == "min")
			{
				least = Higher(least, CScriptValue.Of(state, field.Argument, scope));
			}
			else if (field.Key == "max")
			{
				most = CScriptValue.Of(state, field.Argument, scope);
			}
		}
		if (!country.Variables.TryGetValue(which, out CFixedPoint held))
		{
			held = CFixedPoint.Zero;
			// The AI's scripts running side by side only read: what their asking would make is kept aside and made once
			// the runs are over, in their order (CGameState.VariablesAsked).
			if (state.VariablesAsked?.Value is { } aside)
			{
				aside.Add((country, which));
			}
			// Made by a command's asking alone: a screen's - a decision's tooltip, the music's pick - keeps nothing
			// (CGameState.LooksOnly).
			else if (!state.LooksOnly)
			{
				country.Variables[which] = held;
			}
		}
		// Only a max is asked for nothing else; with neither it is at least nought, as the original's without a value is.
		return (least is { } from ? held >= from : most is not null || held >= CFixedPoint.Zero) && (most is not { } to || held <= to);
	}

	private static CFixedPoint Higher(CFixedPoint? one, CFixedPoint other) => one is { } first && first > other ? first : other;
}
