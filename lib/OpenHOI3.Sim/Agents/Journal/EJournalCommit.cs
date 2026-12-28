namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>What the commitment made of a division (<c>docs/mechanics/moving.md</c>, section 2).</summary>
public enum EJournalCommit
{
	/// <summary>Committed: its strength and organisation at or over the bars.</summary>
	Committed,
	/// <summary>Held back by the test: its strength under the factor or its organisation under 0.3.</summary>
	HeldBackByTest,
	/// <summary>Held back already, and kept so: the bar for coming back is never reached.</summary>
	KeptHeldBack,
	/// <summary>Held back as an airborne division, the frontier at war.</summary>
	HeldBackAirborne,
	/// <summary>Committed with the frontier not at war, as it was.</summary>
	CommittedAtPeace,
	/// <summary>Committed, outside the theatre's largest area, its mark cleared.</summary>
	CommittedOutside,
	/// <summary>Passed over: reserved for a sealift.</summary>
	ReservedForTransport,
	/// <summary>Passed over: airborne, with air transports about.</summary>
	AirborneWithTransports,
	/// <summary>The reserve's recall: the held-back division with the best strength and organisation, committed again.</summary>
	Recalled,
	/// <summary>The reserve's detach: the committed division with the highest score, held back.</summary>
	Detached,
	/// <summary>Held back for a quiet front's limit: the line has no room for it (<c>moving.md</c>, section 11.7).</summary>
	QuietSurplus,
}
