using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// A war candidate and a front-worthy enemy kept for a unit-AI pass (<c>CUnitAiPassKept</c>; <c>docs/performance.md</c>,
/// section 15): the answers the pass keeps are the ones worked out afresh, and a war declared after them - what no pass
/// does - is caught by the check.
/// </summary>
public sealed class FrontWorthyKeptTests
{
	private static readonly string[] Tags = { "GER", "ENG", "FRA", "ITA", "USA", "SOV", "POL" };

	private static CGameState World()
	{
		var countries = Tags.Select((tag, i) => new CCountry
		{
			Tag = new CCountryTag(tag), Name = tag, DefinitionFile = "",
			Faction = tag switch { "GER" or "ITA" => "axis", "ENG" or "FRA" => "allies", "SOV" => "comintern", _ => "" },
		}).ToArray();
		var state = new CGameState(new CDate(1940, 1, 1), new[] { new CProvince(0, "", isSea: false) }, countries);
		var war = new CWar("war");
		war.Attackers.Add(new CCountryTag("GER"));
		war.Defenders.AddRange(new[] { new CCountryTag("POL"), new CCountryTag("ENG") });
		state.Wars.Add(war);
		return state;
	}

	[Fact]
	public void What_a_pass_keeps_is_what_is_worked_out_afresh_for_every_pair()
	{
		CGameState state = World();
		foreach (CCountry country in state.Countries)
		{
			var pass = new CUnitAiPassKept(country, check: true);
			for (int ask = 0; ask < 2; ask++)
			{
				foreach (CCountry other in state.Countries)
				{
					Assert.Equal(CFrontWorthy.IsWarCandidateNow(state, country, other.Tag), pass.WarCandidate(state, other.Tag));
					Assert.Equal(CFrontWorthy.IsNow(state, country, other.Tag), pass.FrontWorthy(state, other.Tag));
				}
			}
		}
	}

	[Fact]
	public void A_war_declared_behind_a_passs_back_is_caught_by_the_check()
	{
		CGameState state = World();
		CCountry usa = state.Country(new CCountryTag("USA"))!;
		var germany = new CCountryTag("GER");
		var pass = new CUnitAiPassKept(usa, check: true);
		Assert.False(pass.WarCandidate(state, germany));

		var war = new CWar("another");
		war.Attackers.Add(germany);
		war.Defenders.Add(usa.Tag);
		state.Wars.Add(war);

		Assert.Throws<InvalidOperationException>(() => pass.WarCandidate(state, germany));
		Assert.True(new CUnitAiPassKept(usa, check: false).WarCandidate(state, germany));
	}
}
