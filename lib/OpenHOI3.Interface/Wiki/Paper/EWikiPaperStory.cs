namespace OpenHOI3.Interface.Wiki.Paper;

/// <summary>What a newspaper story tells (<c>docs/mechanics/wiki.md</c>, section 4.2).</summary>
public enum EWikiPaperStory
{
	/// <summary>A battle on land that ended in the week, as the Wiki counts battles.</summary>
	Battle,

	/// <summary>An encirclement told in the week: one that has held a week.</summary>
	PocketFormed,

	/// <summary>An encirclement that ended in the week: destroyed, overrun, relieved or broken out of.</summary>
	PocketEnded,

	/// <summary>A war declared.</summary>
	WarBegun,

	/// <summary>Countries entering a war already being fought, on one side in one hour.</summary>
	WarJoined,

	/// <summary>A war ended by a peace.</summary>
	Peace,

	/// <summary>A war ended in another way than a peace, a surrender, an annexation or a puppet made, which tell it.</summary>
	WarOver,

	Surrender,

	Annexed,

	/// <summary>A country made another's puppet.</summary>
	Puppet,

	/// <summary>A country joining an alliance.</summary>
	Alliance,

	/// <summary>The ships one side lost in one battle.</summary>
	ShipsSunk,

	/// <summary>The convoy ships one country's raiders sank of another's in the week.</summary>
	Convoys,

	/// <summary>A pact made or ended between two countries: an alliance, a non-aggression pact, a guarantee, lend-lease.</summary>
	Pact,
}
