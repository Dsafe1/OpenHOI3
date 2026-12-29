using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Agents.Journal;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// What the AI debugger keeps of a country's decision journal (<c>docs/aidebug.md</c>, section 5): the entries of the last
/// days, taken from the game between its hours, found by the agent and hour they were made in and by the unit they are about.
/// </summary>
public sealed class CAiDebugJournal
{
	/// <summary>How many hours back the entries are kept: five days.</summary>
	public const long KeptHours = 5 * 24;

	private readonly List<CJournalEntry> _entries = new();

	public int Count => _entries.Count;

	/// <summary>Adds what was taken, and lets go of what is older than <see cref="KeptHours"/> before the hour now.</summary>
	public void Add(IEnumerable<CJournalEntry> entries, long now)
	{
		_entries.AddRange(entries);
		_entries.RemoveAll(entry => entry.Hour < now - KeptHours);
	}

	public void Clear() => _entries.Clear();

	/// <summary>The hours an agent decided anything in, in order.</summary>
	public List<long> Hours(int headquarters)
	{
		return _entries.Where(entry => IsOf(entry, headquarters)).Select(entry => entry.Hour).Distinct().OrderBy(hour => hour).ToList();
	}

	/// <summary>An agent's entries of one hour, in the order written, with the country's of that hour.</summary>
	public List<CJournalEntry> Of(int headquarters, long hour)
	{
		return _entries.Where(entry => entry.Hour == hour && IsOf(entry, headquarters)).ToList();
	}

	/// <summary>
	/// Whether an entry is the agent's - or the country's, headquarters 0: the invasions and their planner, which belong to no
	/// agent and are shown with every agent's hours.
	/// </summary>
	private static bool IsOf(CJournalEntry entry, int headquarters) => entry.Headquarters == headquarters || entry.Headquarters == 0;

	/// <summary>Every entry about a unit - the candidate it was, the attacks it was sent to, supported or stood down from, its moves - the newest first.</summary>
	public List<CJournalEntry> OfUnit(int unit)
	{
		var found = new List<CJournalEntry>();
		for (int index = _entries.Count - 1; index >= 0; index--)
		{
			if (IsAbout(_entries[index], unit))
			{
				found.Add(_entries[index]);
			}
		}
		return found;
	}

	private static bool IsAbout(CJournalEntry entry, int unit) => entry switch
	{
		CJournalCandidate candidate => candidate.Unit == unit,
		CJournalMove move => move.Unit == unit,
		CJournalAttack attack => attack.Sent.Contains(unit) || attack.Supporting.Contains(unit) || attack.StoodDown.Contains(unit),
		CJournalCommitment commitment => commitment.Unit == unit,
		CJournalGarrison garrison => garrison.Unit == unit,
		CJournalLine line => line.Unit == unit,
		CJournalPull pull => pull.Pulled == unit || pull.Reserves.Contains(unit),
		CJournalGarrisonTarget target => target.Sent.Contains(unit),
		CJournalReservePlace place => place.Unit == unit,
		CJournalRelief relief => relief.First == unit || relief.Second == unit,
		CJournalSectorCut cut => cut.Command == unit || cut.Shares.Any(share => share.Command == unit),
		CJournalFallBack fallBack => fallBack.Sent.Any(send => send.Unit == unit),
		CJournalMarch march => march.Unit == unit,
		CJournalParadrop paradrop => paradrop.Unit == unit || paradrop.Plane == unit,
		CJournalSealiftTarget target => target.Unit == unit,
		CJournalSealiftPick pick => pick.Picked == unit,
		CJournalSealiftBoard board => board.Boarded.Contains(unit) || board.Marching.Contains(unit) || board.TransportsSent.Contains(unit),
		CJournalSail sail => sail.Fleet == unit || sail.Escorts.Contains(unit),
		CJournalArrivalBoard arrival => arrival.Unit == unit || arrival.Fleet == unit,
		CJournalInvasion invasion => invasion.Fleet == unit,
		_ => false,
	};
}
