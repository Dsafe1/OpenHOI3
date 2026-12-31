using System;
using System.Collections.Generic;

namespace OpenHOI3.Interface.Input;

/// <summary>
/// What an Escape puts away, of windows that stand in and over one another: <b>what lies on top, one thing a press</b>
/// (<c>docs/mechanics/uilanguage.md</c>, section 16). Windows are drawn in the order they stand, each over the one before it and
/// what stands in one over the window itself, so they are asked from the last to the first, what is in a window before it.
/// </summary>
public static class CEscapeOrder
{
	/// <summary>Asks one after another, from the top, until one takes the key or holds it; what that one answered, or that none did.</summary>
	/// <param name="under">What everything stands in.</param>
	/// <param name="standsIn">What stands in one and can be seen, in the order it is drawn.</param>
	/// <param name="ask">Asks one, which acts as it answers.</param>
	public static EEscapeAnswer Ask<T>(T under, Func<T, IReadOnlyList<T>> standsIn, Func<T, EEscapeAnswer> ask)
	{
		IReadOnlyList<T> inside = standsIn(under);
		for (int at = inside.Count - 1; at >= 0; at--)
		{
			EEscapeAnswer answer = Ask(inside[at], standsIn, ask);
			if (answer != EEscapeAnswer.Passed)
			{
				return answer;
			}
		}
		return ask(under);
	}
}
