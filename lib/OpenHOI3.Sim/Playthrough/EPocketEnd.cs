namespace OpenHOI3.Sim.Playthrough;

/// <summary>How an encirclement ended, as the playthrough record tells it (<c>docs/mechanics/playthrough.md</c>).</summary>
public enum EPocketEnd
{
	/// <summary>Neither of the others: its land and units went some other way.</summary>
	Other,

	/// <summary>
	/// Its land joined its side's home again: land in one piece with a capital its holders' side holds - its own, or an
	/// ally's (Japan's armies in China joined to Manchukuo's).
	/// </summary>
	Relieved,

	/// <summary>Its land was lost, but units that were in it stand on their side's home land.</summary>
	BrokeOut,

	/// <summary>Every unit that was in it is out of the game.</summary>
	Destroyed,

	/// <summary>Its land was taken, units that were in it still in the game elsewhere.</summary>
	Overrun,

	/// <summary>Its land went on as part of another pocket: two met, and the larger goes on.</summary>
	Joined,
}
