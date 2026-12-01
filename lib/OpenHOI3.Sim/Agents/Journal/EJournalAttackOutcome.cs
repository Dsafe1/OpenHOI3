namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What an attack on one target came to (<c>docs/mechanics/moving.md</c>, section 11.2, the decision).</summary>
public enum EJournalAttackOutcome
{
	/// <summary>Launched: the units that need not stay march in, those that must support.</summary>
	Launched,
	/// <summary>Called off: the odds under the cancel bar before and after, the units bound for it stood down.</summary>
	CalledOff,
	/// <summary>Not launched, the target may not be attacked.</summary>
	MayNotAttack,
	/// <summary>Not launched, the odds under the attack bar.</summary>
	OddsUnderBar,
	/// <summary>Not launched, every unit joined must stay.</summary>
	AllMustStay,
	/// <summary>Not launched and nothing called off: no unit joined, or nothing was bound for it.</summary>
	Nothing,
}
