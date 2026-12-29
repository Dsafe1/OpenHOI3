using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// A figure an enhanced game's effect or condition takes as a number or as the name of a variable of the scope's country, read
/// as it is asked: <c>docs/mechanics/effects.md</c>, section 10.2. <c>FROM.name</c> is the variable of FROM's country and
/// <c>THIS.name</c> that of the country the scope started in. A variable never set is nought, and so is every one of no country.
/// </summary>
public static class CScriptValue
{
	private const string From = "FROM.";

	private const string This = "THIS.";

	public static CFixedPoint Of(CGameState state, CScriptArgument argument, CEventScope scope)
	{
		string name = argument.Variable;
		if (name.Length == 0)
		{
			return argument.Amount;
		}
		CCountryTag? whose = scope.Country;
		if (IsAnothers(name))
		{
			whose = name.StartsWith(From, StringComparison.OrdinalIgnoreCase) ? scope.FromCountry : scope.Root.Country;
			name = name[From.Length..];
		}
		return state.Country(whose)?.Variables.GetValueOrDefault(name) ?? CFixedPoint.Zero;
	}

	/// <summary>Whether a variable's name says whose it is: <c>FROM.</c> or <c>THIS.</c> before it, in either case.</summary>
	public static bool IsAnothers(string name)
	{
		return name.StartsWith(From, StringComparison.OrdinalIgnoreCase) || name.StartsWith(This, StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>One of a block's own keys as such a figure, or null where it was not written.</summary>
	public static CFixedPoint? Field(CGameState state, CEffect effect, string key, CEventScope scope)
	{
		return CEffects.Field(effect, key) is { } argument ? Of(state, argument, scope) : null;
	}
}
