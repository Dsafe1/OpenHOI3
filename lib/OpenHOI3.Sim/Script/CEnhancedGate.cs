using System;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// The gate a mod's script puts beside a condition the original does not know: <c>has_global_flag =
/// openhoi_enhanced</c>, which holds in an enhanced game whatever the game's flags are, and which the original answers
/// false, nothing there setting the flag. The original drops a condition it does not know, and a dropped condition is
/// an absent one - an <c>AND</c> of it alone holds - so <c>AND = { has_global_flag = openhoi_enhanced new_condition =
/// yes }</c> is false there and asks the new condition here. Nothing is stored: the flag is not among the game's, not
/// in a save, and no script clears it. A faithful game answers by its flags, as the original does. See
/// <c>docs/mechanics/effects.md</c>, section 3.1.
/// </summary>
public static class CEnhancedGate
{
	/// <summary>The name of the global flag that is the gate.</summary>
	public const string Flag = "openhoi_enhanced";

	/// <summary>Whether <c>has_global_flag</c> of this name holds as the gate: an enhanced game's, the name matched without case.</summary>
	public static bool Holds(CGameState state, string name)
	{
		return state.Rules.Enhanced && name.Equals(Flag, StringComparison.OrdinalIgnoreCase);
	}
}
