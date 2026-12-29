using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Script;

/// <summary>
/// What each of an enhanced game's own conditions writes of itself (<c>docs/mechanics/scripttext.md</c>, section 4.1): one
/// line, its words the localisation's under a key of ours - with <see cref="Not"/> after it inside a <c>not</c> - and
/// nothing where the localisation has not got it. A variable asked for at least a figure is worded as the original's is,
/// the figure being another variable's now where one is named.
/// </summary>
public static class COwnConditionLines
{
	private const string Y = CScriptWords.Yellow;
	private const string W = CScriptWords.White;

	/// <summary>Put after a key for its wording inside a <c>not</c>.</summary>
	public const string Not = "_NOT";

	/// <summary><c>$VARIABLE$</c>, <c>$MIN$</c> and <c>$MAX$</c>: a variable from one figure to another, both included.</summary>
	public const string VariableRangeKey = "OPENHOI_CONDITION_VARIABLE_RANGE";

	/// <summary><c>$VARIABLE$</c> and <c>$MAX$</c>: a variable at most a figure.</summary>
	public const string VariableMostKey = "OPENHOI_CONDITION_VARIABLE_MOST";

	/// <summary><c>$NAME$</c>.</summary>
	public const string LostUnitKey = "OPENHOI_CONDITION_LOST_UNIT";

	/// <summary>Whether a <c>check_variable</c> asks for more than the original's: a least or a most, or another variable.</summary>
	public static bool IsOwn(CTrigger trigger)
	{
		return trigger.Fields.Exists(field => field.Key is "min" or "max" || field.Argument.Variable.Length != 0);
	}

	public static string For(CScriptWords words, CTrigger trigger, CEventScope scope, bool redWhen)
	{
		if (trigger.Keyword == "lost_unit")
		{
			return Line(words, LostUnitKey, redWhen, ("NAME", Y + trigger.Argument.Text + W));
		}
		string which = "";
		CFixedPoint? least = null;
		CFixedPoint? most = null;
		foreach (CScriptField field in trigger.Fields)
		{
			switch (field.Key)
			{
				case "which":
					which = field.Argument.Text;
					break;
				case "max":
					most = CScriptValue.Of(words.State, field.Argument, scope);
					break;
				default:
					CFixedPoint from = CScriptValue.Of(words.State, field.Argument, scope);
					least = least is { } other && other > from ? other : from;
					break;
			}
		}
		if (most is not { } to)
		{
			return words.Localise("VARIABLE") + which + words.Localise(redWhen ? "IS_EQUAL_OR_LESS_THAN" : "IS_GREATER_THAN")
				+ Y + CScriptWords.Cut(least ?? CFixedPoint.Zero, 2) + W + "\n";
		}
		string named = Y + words.Localise(which) + W;
		return least is { } at
			? Line(words, VariableRangeKey, redWhen, ("VARIABLE", named), ("MIN", Figure(at)), ("MAX", Figure(to)))
			: Line(words, VariableMostKey, redWhen, ("VARIABLE", named), ("MAX", Figure(to)));
	}

	private static string Figure(CFixedPoint value) => Y + CScriptWords.Trimmed(value) + W;

	private static string Line(CScriptWords words, string key, bool redWhen, params (string Key, string Value)[] values)
	{
		string asked = redWhen ? key + Not : key;
		return words.Localise(asked) == asked ? "" : words.T(asked, values) + "\n";
	}
}
