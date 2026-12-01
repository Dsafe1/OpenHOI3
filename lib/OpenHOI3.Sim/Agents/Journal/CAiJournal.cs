using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>
/// The AI debugger's decision journal (<c>docs/aidebug.md</c>, section 5): what one country's land AI decided, each decision
/// with what it weighed and the test that settled it, kept for a developer's window while it asks for them. Set on the
/// game as <see cref="CGameState.AiJournal"/>; null - as it is unless the window asks - it costs nothing.
///
/// **It changes nothing.** The AI writes into it only figures it has worked out anyway, and it is no part of the game: not
/// saved, not hashed, not sent between machines. The country's pass may run on a worker thread beside others', so what
/// is written is kept behind a lock; only the one country's pass writes.
/// </summary>
public sealed class CAiJournal
{
	private readonly object _lock = new();
	private List<CJournalEntry> _written = new();

	public CAiJournal(CCountryTag country)
	{
		Country = country;
	}

	/// <summary>The country whose decisions are written.</summary>
	public CCountryTag Country { get; }

	/// <summary>Whether a country's decisions are written: the journal's own country's.</summary>
	public bool Wants(CCountry country) => country.Tag == Country;

	public void Write(CJournalEntry entry)
	{
		lock (_lock)
		{
			_written.Add(entry);
		}
	}

	/// <summary>What was written since the last taking, in the order written; the journal is left empty.</summary>
	public List<CJournalEntry> Take()
	{
		lock (_lock)
		{
			List<CJournalEntry> taken = _written;
			_written = new List<CJournalEntry>();
			return taken;
		}
	}

	/// <summary>The headquarters of the agent at or above a unit, the nearest; 0 where there is none.</summary>
	public static int HeadquartersOf(Units.CUnit unit)
	{
		for (Units.CUnit? at = unit; at is not null; at = at.Parent)
		{
			if (at.Agent is { } agent)
			{
				return agent.Unit?.Id ?? 0;
			}
		}
		return 0;
	}

	/// <summary>A caller as the compiler gives it, as its class and function: <c>CLandAttack.Attack</c>.</summary>
	public static string By(string file, string member)
	{
		return System.IO.Path.GetFileNameWithoutExtension(file.Replace('\\', '/')) + "." + member;
	}

	/// <summary>The journal of a country's decisions, where the game keeps one for it; null otherwise.</summary>
	public static CAiJournal? Of(CGameState state, CCountry country)
	{
		return state.AiJournal is { } journal && journal.Wants(country) ? journal : null;
	}
}
