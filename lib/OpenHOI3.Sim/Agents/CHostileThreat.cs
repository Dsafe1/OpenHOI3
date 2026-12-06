using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// How much a neighbour threatens the country, as the AI's land weighs it: the area of operations' second chance and
/// whether a province's forts are near (<c>docs/mechanics/agents.md</c>, sections 7.6 and 8.2). The original reads the
/// neighbour's strategy - its fear of the country - with the country's antagonism of it added; an enhanced game's fix
/// <c>hostile_threat</c> reads the country's own fear of the neighbour, and only of one that antagonises it back and is no
/// friend of it.
/// </summary>
public static class CHostileThreat
{
	/// <summary>
	/// The threat from <paramref name="other"/> towards the country, with the country's antagonism of it where
	/// <paramref name="withAntagonism"/> - the original's figure, or the fix's.
	/// </summary>
	public static int Of(CGameState state, CCountry country, CCountryTag other, bool withAntagonism)
	{
		if (!state.Rules.Has(Rules.EFix.HostileThreat))
		{
			int theirs = state.Country(other)?.Strategy.Threat.WeightOf(country.Tag) ?? 0;
			return withAntagonism ? theirs + country.Strategy.Antagonize.WeightOf(other) : theirs;
		}
		if (state.Country(other) is not { } neighbour || neighbour.Strategy.Antagonize.WeightOf(country.Tag) <= 0
			|| CCountryLists.IsFriend(state, country, other, withAccess: true))
		{
			return 0;
		}
		int ours = country.Strategy.Threat.WeightOf(other);
		return withAntagonism ? ours + country.Strategy.Antagonize.WeightOf(other) : ours;
	}
}
