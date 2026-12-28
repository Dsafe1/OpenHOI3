namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// Two divisions that change places so that both are nearer their commands' sectors (<c>docs/mechanics/sectors.md</c>,
/// section 5.4): where each is now bound, how many kilometres nearer home they come together, and how many more they march.
/// </summary>
public sealed record CJournalRelief(long Hour, int Headquarters, int First, int FirstTo, int Second, int SecondTo, long Gain, long More)
	: CJournalEntry(Hour, Headquarters);
