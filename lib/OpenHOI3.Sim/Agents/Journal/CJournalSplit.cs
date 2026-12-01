using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The split of the committed divisions into garrisons and the line (<c>docs/mechanics/moving.md</c>, section 7.2): how many
/// divisions passed through the commitment, the positions, the front and the enemies counted as the split counts them, the
/// strong targets, the divisions with a garrison brigade, the garrisons and the line it came to, and the garrison targets in
/// their order.
/// </summary>
public sealed record CJournalSplit(long Hour, int Headquarters, int Divisions, int Positions, int Front, int Enemies, int Strong,
	int Brigaded, int Garrisons, int Line, IReadOnlyList<int> Targets) : CJournalEntry(Hour, Headquarters);
