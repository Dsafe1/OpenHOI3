namespace OpenHOI3.Sim.Countries;

/// <summary>
/// What the original's <c>CCountry::RebuildNeighbours</c> and <c>CCountry_AfterDiplomacyChange</c> make of one country, as
/// far as it is held here as a count and not worked out when asked: its war record and <c>lost_IC</c>, in the Arcade game
/// mode what its units use of supplies and fuel (<see cref="Supply.CArcadeUsage"/>), its cores' victory
/// points, <c>lost_national</c> and its cores' building levels, its most-threatening country, and the balance of its
/// pacts as first party on the day's terms. The day makes them for every country before any country's own; a battle's
/// capture makes them for the province's old holder and then its new one at once, as the original's change of hands does
/// (<c>docs/mechanics/landcombat.md</c>, section 7). Its neighbours, allies, puppets and provinces in revolt are worked
/// out when asked, and need nothing.
/// </summary>
public static class CNeighbourRebuild
{
	public static void Rebuild(CGameState state, CCountry country)
	{
		CWarRecord.Count(state, country);
		Supply.CArcadeUsage.Count(state, country);
		Wars.CSurrender.CountVictoryPointsOf(state, country);
		Diplomacy.CThreat.UpdateMostThreateningOf(state, country);
		Agreements.CNapBalance.UpdateFor(state, country);
	}
}
