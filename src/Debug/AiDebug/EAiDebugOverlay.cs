using System;

namespace OpenHOI3.Debug.AiDebug;

/// <summary>What the AI debugger draws on the map, each turned on and off in its Map tab (<c>docs/aidebug.md</c>, section 4).</summary>
[Flags]
public enum EAiDebugOverlay
{
	None = 0,
	/// <summary>The provinces coloured: the area of operations, the rest of the theatre, the front; targets and threatened striped.</summary>
	Colours = 1,
	/// <summary>Each scored position's score and the line's want, have and cap.</summary>
	Positions = 2,
	/// <summary>Beneath each province's counters, the theatre's divisions there by role.</summary>
	Roles = 4,
	/// <summary>The plan's objectives and its axis.</summary>
	Objectives = 8,
	/// <summary>The hold provinces with their scores.</summary>
	HoldProvinces = 16,
	/// <summary>The command province the headquarters is wanted in.</summary>
	CommandProvince = 32,
	/// <summary>The unit chosen in the Unit tab: a ring, its way and where the AI has it bound.</summary>
	ChosenUnit = 64,
	All = Colours | Positions | Roles | Objectives | HoldProvinces | CommandProvince | ChosenUnit,
}
