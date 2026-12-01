using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// A unit as the AI debugger shows it: where it is, what its agent made of it and where the AI has it going
/// (<c>docs/aidebug.md</c>, section 3). <see cref="Theatre"/> is the index in the snapshot's theatres of the agent at or above
/// it, -1 for none. Strength and organisation are the mean of its brigades' shares, in thousandths.
/// </summary>
public sealed record CAiDebugUnit(
	int Id,
	string Name,
	EUnitKind Kind,
	int Location,
	int ParentId,
	int Theatre,
	EAiDebugRole Role,
	int AiBound,
	int Destination,
	EUnitOrder Order,
	bool Fighting,
	long Strength,
	long Organisation,
	long AttackDelay,
	int SealiftTarget);
