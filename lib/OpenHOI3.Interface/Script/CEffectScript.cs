using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Script;

/// <summary>
/// An effect as its script writes it - <c>war = POL</c>, <c>relation = { who = ITA value = 15 }</c>, <c>any_owned = { … }</c> -
/// for a text told as written (<see cref="CScriptWords.AsWritten"/>) where its words would need the game as it stands. A
/// block's own keys are written out; the effects and conditions inside a block are not, an ellipsis in their place.
/// </summary>
public static class CEffectScript
{
	public static string Written(CEffect effect)
	{
		if (effect.Children.Count > 0 || effect.Limit is not null)
		{
			return effect.Key + " = { … }";
		}
		if (effect.Fields.Count > 0)
		{
			return effect.Key + " = { " + Fields(effect.Fields) + " }";
		}
		return effect.Key + " = " + effect.Argument;
	}

	private static string Fields(IEnumerable<CScriptField> fields) =>
		string.Join(" ", fields.Select(f => f.Trigger is not null ? f.Key + " = { … }" : f.Fields.Count > 0 ? f.Key + " = { " + Fields(f.Fields) + " }" : f.Key + " = " + f.Argument));
}
