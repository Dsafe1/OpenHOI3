using System.Collections.Generic;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// A decision as read: <c>docs/mechanics/script.md</c>, section 8. How one is taken is not
/// built yet.
/// </summary>
public sealed class CDecision
{
	public CDecision(string name, EDecisionGroup group, string file, int line)
	{
		Name = name;
		Group = group;
		File = file;
		Line = line;
	}

	public string Name { get; }

	public EDecisionGroup Group { get; }

	/// <summary>The file it was read from, relative to the install, and the line it starts on.</summary>
	public string File { get; }

	public int Line { get; }

	/// <summary>When it is shown at all; an <c>and</c>.</summary>
	public CTrigger Potential { get; } = CTrigger.All();

	/// <summary>
	/// An enhanced game's <c>target = { limit = { ... } }</c>: the decision is offered against each other country these hold
	/// for, asked of it with THIS and FROM as in the rest of the decision - THIS who takes it, FROM the target. Null for a
	/// decision without a target. See <c>docs/mechanics/events.md</c>, section 9.1.
	/// </summary>
	public CTrigger? Target { get; set; }

	/// <summary>When it may be taken; an <c>and</c>.</summary>
	public CTrigger Allow { get; } = CTrigger.All();

	public List<CEffect> Effects { get; } = new();

	public CMeanTimeToHappen AiWillDo { get; } = new();

	public bool Major { get; set; }

	/// <summary>
	/// The category of the decision list it is filed under, by an enhanced game's <c>openhoi_category = id</c> in its
	/// block; null where it names none, or in a faithful game, which reports the key as any unknown one. No rule reads
	/// it: the interface's <c>CDecisionCategoryConfig.Resolve</c> gives the category a decision falls in, with or
	/// without one.
	/// </summary>
	public string? Category { get; set; }
}
