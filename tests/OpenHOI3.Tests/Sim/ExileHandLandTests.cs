using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// <c>form_government_in_exile</c>'s handing over as one run (<c>CExile.HandLand</c>; <c>war.md</c>, section 14;
/// <c>docs/performance.md</c>, section 15): each province goes where it went one at a time, and the supply network is made
/// once at the run's end, as the last change would have left it - not once for each province.
/// </summary>
public sealed class ExileHandLandTests
{
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Eng = new("ENG");

	[Fact]
	public void The_land_goes_to_the_host_at_war_with_its_owner_and_back_to_the_rest_and_the_network_is_made_once()
	{
		var provinces = new List<CProvince>
		{
			new(0, "", isSea: false),
			new(1, "London", isSea: false) { Owner = Eng, Controller = Eng, Continent = "europe" },
			// Polish land the exile holds, German land it holds, and land it holds elsewhere.
			new(2, "Warsaw", isSea: false) { Owner = Pol, Controller = Pol, Continent = "europe" },
			new(3, "Posen", isSea: false) { Owner = Pol, Controller = Pol, Continent = "europe" },
			new(4, "Breslau", isSea: false) { Owner = Ger, Controller = Pol, Continent = "europe" },
			new(5, "Haifa", isSea: false) { Owner = Eng, Controller = Pol, Continent = "asia" },
			new(6, "Danzig", isSea: false) { Owner = Ger, Controller = Pol, Continent = "europe" },
		};
		var poland = new CCountry { Tag = Pol, Name = "POL", DefinitionFile = "", Capital = 2 };
		var britain = new CCountry { Tag = Eng, Name = "ENG", DefinitionFile = "", Capital = 1 };
		var germany = new CCountry { Tag = Ger, Name = "GER", DefinitionFile = "", Capital = 4 };
		var state = new CGameState(new CDate(1939, 10, 1), provinces, new[] { germany, poland, britain });
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.AddRange(new[] { Pol, Eng });
		state.Wars.Add(war);
		CSupplyNetworks.Refresh(state);
		long made = state.SupplyNetworksMade;

		CExile.HandLand(state, poland, britain);

		Assert.Equal(Pol, state.Province(2).Controller);
		Assert.Equal(Pol, state.Province(3).Controller);
		Assert.Equal(Eng, state.Province(4).Controller);
		Assert.Equal(Pol, state.Province(5).Controller);
		Assert.Equal(Eng, state.Province(6).Controller);
		Assert.Equal(0, state.HandsBatchDepth);
		Assert.False(state.HandsNetworkPending);
		Assert.Equal(made + 1, state.SupplyNetworksMade);
		Assert.Same(state.SupplyNetwork, CSupplyNetworks.Refresh(state));
	}
}
