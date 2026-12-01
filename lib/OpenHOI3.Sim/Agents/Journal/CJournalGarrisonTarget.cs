using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// A garrison target filled (<c>docs/mechanics/moving.md</c>, section 7.4): the province, how many it wanted - its share,
/// with what is bound for it from the sea where it is threatened, up to the stack - and had as the fill began, the
/// garrisons sent to it, the nearest first, and how many it still lacked when nobody else could come.
/// </summary>
public sealed record CJournalGarrisonTarget(long Hour, int Headquarters, int Province, int Want, int Had, bool Threatened,
	IReadOnlyList<int> Sent, int Short) : CJournalEntry(Hour, Headquarters);
