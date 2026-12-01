using System.Collections.Generic;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The sailing step for a transport at embark (<c>docs/mechanics/moving.md</c>, section 15): the fleet, how many are aboard,
/// whether anyone bound for debark is still to come and whether one would fit, the hours the nearest that fits needs, whether
/// the fleet may stand in debark, the decision, where it sails - 0 where it does not - and the escorts sent to join it.
/// </summary>
public sealed record CJournalSail(long Hour, int Headquarters, int Fleet, int Aboard, int Debark, bool Waiting, bool Fits, float Hours,
	bool MayStand, EJournalSail Outcome, int Target, IReadOnlyList<int> Escorts) : CJournalEntry(Hour, Headquarters);
