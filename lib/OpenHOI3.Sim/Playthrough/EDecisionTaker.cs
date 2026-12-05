namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// Who took a decision, as the playthrough record tells it (<c>decision</c>'s <c>by</c>; <c>docs/mechanics/playthrough.md</c>,
/// section 3): told from the game as the order runs (<see cref="Commands.CExecuteDecisionCommand"/>). The figures are
/// <see cref="EEventAnswerer"/>'s for the same two.
/// </summary>
public enum EDecisionTaker
{
	/// <summary>
	/// Not known: a decision recorded before the record kept who took it (5 December 2026), or one taken for a country a
	/// person plays whose diplomacy he has handed to the AI - either of them may have.
	/// </summary>
	Unknown,

	/// <summary>The AI: for a country nobody plays, or a headless game's stand-in.</summary>
	Ai,

	/// <summary>A person, from the diplomacy screen: a country a person plays, its diplomacy his own.</summary>
	Person,
}
