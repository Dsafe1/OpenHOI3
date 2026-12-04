namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// A pact between two countries as the playthrough record tells it (<c>pact</c>; <c>docs/mechanics/playthrough.md</c>,
/// section 3): what the game holds of two countries that one may make, the other accept and either end. Numbered from
/// nought in this order, which the pages' <c>Names()</c> gives by place: a value is added at the end alone.
/// </summary>
public enum EPact
{
	/// <summary>An alliance (<c>CGameState.Alliances</c>): the two in the order the game keeps them.</summary>
	Alliance,

	/// <summary>A non-aggression pact (<c>CGameState.Naps</c>): the two in the order the game keeps them.</summary>
	NonAggression,

	/// <summary>The country guarantees the other (<c>CGameState.Guarantees</c>).</summary>
	Guarantee,

	/// <summary>The country's units may enter the other's land (<c>CDiplomacyStatus.HasMilitaryAccess</c>).</summary>
	MilitaryAccess,

	/// <summary>The country embargoes the other (<c>CGameState.Embargoes</c>).</summary>
	Embargo,

	/// <summary>The country's faction influences the other (<c>CGameState.Influences</c>).</summary>
	Influence,

	/// <summary>The country aligns towards the other's faction (<c>CGameState.Aligns</c>).</summary>
	Align,

	/// <summary>The country sends goods to the other on a trade route, one or more (<c>CGameState.TradeRoutes</c>).</summary>
	Trade,

	/// <summary>The country gives the other lend-lease (<c>CCountry.LendLeaseGiving</c>).</summary>
	LendLease,

	/// <summary>The country shares technology with the other, a category or more (<c>CCountry.TechnologyShares</c>).</summary>
	TechnologySharing,

	/// <summary>The country may run a debt with the other while at war (<c>CDiplomacyStatus.AllowDebts</c>).</summary>
	Debt,
}
