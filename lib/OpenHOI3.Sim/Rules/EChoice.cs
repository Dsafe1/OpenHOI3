namespace OpenHOI3.Sim.Rules;

/// <summary>
/// A rule of the enhanced mode that is a mod's choice and no fix: nothing of the original's is wrong where it differs, so
/// an enhanced game plays the original's rule unless its mod names the choice under <c>with</c> in
/// <c>common/openhoi_enhanced.txt</c> - the other way round from an <see cref="EFix"/>, which is on unless the mod names
/// it under <c>without</c>. A yes or no alone: a figure a mod chooses is a define. <c>docs/enhanced.md</c>,
/// <i>The shape</i>.
/// </summary>
public enum EChoice
{
	/// <summary>
	/// The AI lends no unit: one country's AI gives no expeditionary force to another's, and still gives a loaned one
	/// back. The original's AI lends (<c>docs/mechanics/agents.md</c>, section 10.5).
	/// </summary>
	AiLendsNoUnits,

	/// <summary>
	/// A division of exactly one brigade takes no place under its commander, whose units an enhanced game's defines
	/// limit (<c>docs/mechanics/attaching.md</c>).
	/// </summary>
	LoneBrigadeTakesNoPlace,

	/// <summary>
	/// A month of peace hands none of a country's war exhaustion to its neutrality; the figure goes back to nought all
	/// the same. The original hands it over (<c>docs/mechanics/warexhaustion.md</c>, section 2).
	/// </summary>
	NoExhaustionToNeutrality,

	/// <summary>
	/// Each attacking submarine rolls the surprise of a battle at sea for itself, and only those that win have the bonus.
	/// The original rolls once a fleet for the whole side (<c>docs/mechanics/navalcombat.md</c>, section 3).
	/// </summary>
	SubSurprisePerShip,
}
