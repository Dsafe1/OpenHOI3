namespace OpenHOI3.Interface.AiDebug;

/// <summary>What a land unit is to its agent, as the AI debugger tags it (<c>docs/aidebug.md</c>, section 3).</summary>
public enum EAiDebugRole
{
	/// <summary>Not looked at by an agent: another kind of unit, or under no agent.</summary>
	None,
	/// <summary>A headquarters: a command above a division.</summary>
	Command,
	/// <summary>A division the commitment put to the line (<c>moving.md</c>, section 2), in or bound for a place of it or attacking.</summary>
	Committed,
	/// <summary>One the commitment put to the line that has no place there, as behind a front whose places a mod limits: it waits.</summary>
	Waiting,
	/// <summary>A division the commitment held back, or the reserve detached (<c>moving.md</c>, section 2).</summary>
	HeldBack,
	/// <summary>A division the land block made a garrison (<c>moving.md</c>, section 7.2).</summary>
	Garrison,
	/// <summary>A division under an agent that is neither committed nor held back: reserved for a sealift, or not sorted yet.</summary>
	Other,
}
