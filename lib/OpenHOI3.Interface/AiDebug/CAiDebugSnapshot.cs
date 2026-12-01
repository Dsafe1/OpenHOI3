using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// What the AI debugger shows of one country, copied out of the game between its hours (<c>docs/aidebug.md</c>, section
/// 2): its agents, and its land units with what their agents made of them.
/// </summary>
public sealed class CAiDebugSnapshot
{
	public required CCountryTag Country { get; init; }

	public required string Name { get; init; }

	/// <summary>The hour it was taken at, counted from the game's start.</summary>
	public required long Hour { get; init; }

	public required CDate Date { get; init; }

	public required int HourOfDay { get; init; }

	/// <summary>A player plays it: the AI binds none of its agents and judges nothing of its units (<c>agents.md</c>, section 1).</summary>
	public bool Played { get; init; }

	/// <summary>Its AI runs its units - not stopped by <c>aipause</c> or a revolt.</summary>
	public bool RunsUnits { get; init; }

	/// <summary>The country's AI is waiting at the gate for its theatres' headquarters (<c>agents.md</c>, section 2).</summary>
	public bool Waiting { get; init; }

	public IReadOnlyList<CAiDebugTheatre> Theatres { get; init; } = new List<CAiDebugTheatre>();

	/// <summary>Its land units, by id.</summary>
	public IReadOnlyDictionary<int, CAiDebugUnit> Units { get; init; } = new Dictionary<int, CAiDebugUnit>();
}
