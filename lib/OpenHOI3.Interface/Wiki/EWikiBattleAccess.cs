namespace OpenHOI3.Interface.Wiki;

/// <summary>How much of a battle a reader of the Wiki may see under the game's intelligence rule.</summary>
public enum EWikiBattleAccess
{
	Hidden = 0,
	PublicSummary = 1,
	ParticipantLive = 2,
	Full = 3,
}
