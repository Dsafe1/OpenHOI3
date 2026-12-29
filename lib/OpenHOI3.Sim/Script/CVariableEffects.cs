using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// An enhanced game's arithmetic on a country's variables - <c>multiply_variable</c>, <c>cap_variable</c> and
/// <c>count_buildings</c>: <c>docs/mechanics/effects.md</c>, section 10.2.
/// </summary>
public static class CVariableEffects
{
	public static bool TryRun(CGameState state, CEffect effect, CEventScope scope, CScriptReport? report)
	{
		if (effect.Keyword is not ("multiply_variable" or "cap_variable" or "count_buildings"))
		{
			return false;
		}
		if (state.Country(scope.Country) is not { } country || CEffects.Field(effect, "which")?.Text is not { } which)
		{
			return true;
		}
		CFixedPoint held = country.Variables.GetValueOrDefault(which);
		switch (effect.Keyword)
		{
			case "multiply_variable":
				if (CScriptValue.Field(state, effect, "value", scope) is { } factor)
				{
					country.Variables[which] = held * factor;
				}
				break;
			case "cap_variable":
				if (CScriptValue.Field(state, effect, "min", scope) is { } least)
				{
					held = CFixedPoint.Max(held, least);
				}
				if (CScriptValue.Field(state, effect, "max", scope) is { } most)
				{
					held = CFixedPoint.Min(held, most);
				}
				country.Variables[which] = held;
				break;
			default:
				country.Variables[which] = CountBuildings(state, effect, scope, report);
				break;
		}
		return true;
	}

	/// <summary>
	/// The whole levels built of a building, damaged or not, in the provinces the country controls that the block's limit
	/// lets through, each asked in a copy of the scope as <c>any_controlled</c> asks it.
	/// </summary>
	private static CFixedPoint CountBuildings(CGameState state, CEffect effect, CEventScope scope, CScriptReport? report)
	{
		if (CDamageEffects.Building(state, CEffects.Field(effect, "building")) is not { } building)
		{
			return CFixedPoint.Zero;
		}
		long levels = 0;
		foreach (CProvince province in CCountryLists.Controlled(state, scope.Country))
		{
			long built = CConditions.WholeOf(province.BuildingMaxLevel(building));
			if (built > 0 && CEffects.Passes(state, effect, scope.With(scope.Country, province.Id), report))
			{
				levels += built;
			}
		}
		return CFixedPoint.FromInt(levels);
	}
}
