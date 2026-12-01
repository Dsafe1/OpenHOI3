namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the march check did to a unit on its way (<c>docs/mechanics/moving.md</c>, section 9).</summary>
public enum EJournalMarch
{
	/// <summary>A long march: made a strategic redeployment.</summary>
	Redeployed,
	/// <summary>Fighting, its next step enemy land: stood down.</summary>
	BattleAhead,
	/// <summary>A headquarters whose way crosses enemy land in an area of more than three provinces: stood down.</summary>
	HeadquartersThroughEnemy,
	/// <summary>A division whose way crosses enemy land in an area of more than three provinces: cut to its next step.</summary>
	CutShort,
}
