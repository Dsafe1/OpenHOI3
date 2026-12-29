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
	/// <summary>
	/// The attack of the hour shown: each target's rank, odds against the bar and what it came to, and a line from each
	/// candidate - green joined, dashed blue supporting, grey passed over with the test's word.
	/// </summary>
	Attacks = 128,
	/// <summary>With the attack, faint lines from the units beside a target that were no candidates, with the reason.</summary>
	NotCandidates = 256,
	/// <summary>Each command's sector, a colour to each, and a line home from its divisions that are outside it.</summary>
	Sectors = 512,
	/// <summary>Of the sectors, only those of the units selected on the map and of what is under them.</summary>
	SectorsOfSelected = 1024,
	All = Colours | Positions | Roles | Objectives | HoldProvinces | CommandProvince | ChosenUnit | Attacks | Sectors,
	/// <summary>What the window opens with: those that do not lie on each other along a front.</summary>
	Default = Colours | CommandProvince | ChosenUnit | Attacks,
}
