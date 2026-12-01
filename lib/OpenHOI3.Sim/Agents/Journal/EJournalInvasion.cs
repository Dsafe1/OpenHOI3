namespace OpenHOI3.Sim.Agents.Journal;

/// <summary>A step of an invasion's hour that decided something (<c>docs/mechanics/moving.md</c>, section 16).</summary>
public enum EJournalInvasion
{
	/// <summary>Over: no fleet or no land force left.</summary>
	OverNoForce,
	/// <summary>Over: every unit of the force can walk there.</summary>
	OverAllAshore,
	/// <summary>Over: the fleets cannot carry the smallest unit of the force.</summary>
	OverNoRoom,
	/// <summary>Over: the objective is held by nobody it fights, and not by a friend or itself.</summary>
	OverObjectiveNotEnemy,
	/// <summary>Over: the lone fleet invading a defended landing carries a unit worn under the bar.</summary>
	OverWeak,
	/// <summary>Over: no embarkation port can be found.</summary>
	NoPort,
	/// <summary>An embarkation port chosen, which becomes the meeting place.</summary>
	PortChosen,
	/// <summary>Two or more fleets at the meeting place merged; the hour ends.</summary>
	Merged,
	/// <summary>The force loaded at the meeting place, as much as fits.</summary>
	Loaded,
	/// <summary>Waiting: units still walking to the meeting place, and the smallest of them would fit.</summary>
	WaitingForWalkers,
	/// <summary>A transport to the embarkation port, which becomes the meeting place.</summary>
	ToPort,
	/// <summary>A transport to an objective no enemy holds.</summary>
	CarriedToObjective,
	/// <summary>The invasion ordered on the landing picked.</summary>
	Landing,
	/// <summary>Over: no landing left in the objective's area, which fails for the month.</summary>
	NoLanding,
	/// <summary>Over: the objective lies in no area.</summary>
	NoArea,
}
