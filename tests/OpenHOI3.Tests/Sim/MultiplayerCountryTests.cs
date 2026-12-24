using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Multiplayer;
using OpenHOI3.Sim.Provinces;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Who plays a country, changed in play (<c>docs/multiplayer.md</c>, sections 2 and 4.1): a player given one nobody
/// plays, one who drops, and one who comes back and takes another.
/// </summary>
public class MultiplayerCountryTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Eng = new("ENG");

	private static CGameState State()
	{
		var countries = new[]
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
			new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
			new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "" },
		};
		return new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger, SeaIndex = -1 },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol, SeaIndex = -1 },
			},
			countries);
	}

	[Fact]
	public void ACountryTakenUpIsPlayedAndOneLeftIsTheAisAgain()
	{
		CGameState state = State();
		CCountry germany = state.Country(Ger)!;
		germany.UnitAi.RunsUnits = true;

		var take = new CSetPlayedCommand(Ger, played: true);
		Assert.True(take.MayExecute(state));
		take.Execute(state);
		Assert.Contains(Ger, state.Played);
		Assert.False(germany.UnitAi.RunsUnits);
		// Taken already: nothing to do.
		Assert.False(take.MayExecute(state));

		new CSetPlayedCommand(Ger, played: false).Execute(state);
		Assert.DoesNotContain(Ger, state.Played);
		Assert.True(germany.UnitAi.RunsUnits);
		Assert.True(germany.PoliticsCountdown >= 1);
	}

	/// <summary>A theatre of Germany's whose headquarters the AI runs.</summary>
	private static OpenHOI3.Sim.Units.CUnit Theatre(CGameState state)
	{
		CCountry germany = state.Country(Ger)!;
		var unit = new OpenHOI3.Sim.Units.CUnit(OpenHOI3.Sim.Units.EUnitKind.Theatre, Ger) { Id = 7, Location = 1 };
		germany.Units.Add(unit);
		var theatre = new OpenHOI3.Sim.Theatres.CTheatre(5, Ger) { Headquarters = 7 };
		state.Theatres[5] = theatre;
		germany.Strategy.Theatres.Add(theatre);
		unit.Plan.Active = true;
		return unit;
	}

	[Fact]
	public void ACountryTakenUpHasItsHeadquartersBackBeforeTheAisNextPass()
	{
		CGameState state = State();
		OpenHOI3.Sim.Units.CUnit headquarters = Theatre(state);
		CSetPlayedCommand.Take(state, state.Country(Ger)!);
		// Off at once: the AI's pass takes up every headquarters it finds switched on with no agent.
		Assert.False(headquarters.Plan.Active);
		OpenHOI3.Sim.Agents.CAgents.Adopt(state, state.Country(Ger)!);
		Assert.Empty(state.Country(Ger)!.UnitAi.Agents);
	}

	[Fact]
	public void AHeadquartersTakenBackFromTheAiIsNotTakenUpAgain()
	{
		CGameState state = State();
		OpenHOI3.Sim.Units.CUnit headquarters = Theatre(state);
		state.Played.Add(Ger);
		new CAutomateUnitCommand(Ger, 7).Execute(state);
		Assert.False(headquarters.Plan.Active);
		OpenHOI3.Sim.Agents.CAgents.Adopt(state, state.Country(Ger)!);
		Assert.Null(headquarters.Agent);
	}

	[Fact]
	public void ACountryWaitedForIsRunByNoAiAsTheGameIsEnteredAndIsNobodysAfter()
	{
		CGameState state = State();
		OpenHOI3.Sim.Units.CUnit headquarters = Theatre(state);
		_ = new CSimulation(state, arriving: new[] { Ger });
		Assert.False(headquarters.Plan.Active);
		Assert.Empty(state.Country(Ger)!.UnitAi.Agents);
		Assert.DoesNotContain(Ger, state.Played);
		Assert.True(state.Country(Ger)!.UnitAi.RunsUnits);
	}

	[Fact]
	public void AHeadquartersItsPlayerGaveTheAiStaysWithItWhereTheSaveSaysAPersonPlayed()
	{
		CGameState state = State();
		OpenHOI3.Sim.Units.CUnit headquarters = Theatre(state);
		CCountry germany = state.Country(Ger)!;
		germany.UnitAi.PlayersPlansHour = state.TotalHours;
		CSetPlayedCommand.Take(state, germany);
		Assert.True(headquarters.Plan.Active);
		Assert.False(germany.UnitAi.RunsUnits);
		Assert.Empty(state.Outbox);

		// Left to the AI, every plan is the AI's: the next player begins with none on.
		CSetPlayedCommand.Leave(state, germany);
		CSetPlayedCommand.Take(state, germany);
		Assert.False(headquarters.Plan.Active);
	}

	[Fact]
	public void ACountryWaitedForKeepsItsPlayersHeadquartersAndTheSaveSentSaysAPersonPlaysIt()
	{
		CGameState state = State();
		OpenHOI3.Sim.Units.CUnit headquarters = Theatre(state);
		CCountry germany = state.Country(Ger)!;
		germany.UnitAi.PlayersPlansHour = state.TotalHours;
		state.Country(Pol)!.UnitAi.PlayersPlansHour = state.TotalHours;
		_ = new CSimulation(state, arriving: new[] { Ger });
		Assert.True(headquarters.Plan.Active);
		// Poland's player is not there: it is the AI's.
		Assert.Equal(-1, state.Country(Pol)!.UnitAi.PlayersPlansHour);
		string text = OpenHOI3.Content.Saves.CSaveWriter.Write(state);
		Assert.Contains("GER=\r\n{\r\n\thuman=yes", text);
		Assert.DoesNotContain("POL=\r\n{\r\n\thuman=yes", text);
	}

	[Fact]
	public void APlayerIsGivenACountryNobodyPlaysAndToldSo()
	{
		CGameState state = State();
		var run = new CSimulation(state);
		var host = new CHostSession(run);
		var told = new List<string>();
		CHostPeer peer = host.Add("A", told.Add);

		// Those that own land and nobody plays; the United Kingdom owns none here.
		Assert.Equal(new[] { Ger, Pol }, host.Unplayed());

		Assert.True(host.Assign(peer, Pol));
		run.Pump();
		Assert.Contains(Pol, state.Played);
		Assert.Equal(Pol, peer.Country);
		Assert.Contains("a POL", told);
		Assert.Equal(new[] { Ger }, host.Unplayed());

		// A country somebody plays is nobody else's to take.
		CHostPeer other = host.Add("B", _ => { });
		Assert.False(host.Assign(other, Pol));
	}

	[Fact]
	public void APlayerWhoDropsLeavesHisCountryToTheAiAndOneWhoComesBackMayTakeAnother()
	{
		CGameState state = State();
		var run = new CSimulation(state);
		var host = new CHostSession(run);
		CHostPeer peer = host.Add("A", _ => { });
		host.Assign(peer, Pol);
		run.Pace.Set(paused: false, 2);
		run.Pump();

		host.Drop(peer);
		run.Pump();
		Assert.True(run.Pace.Paused);
		Assert.DoesNotContain(Pol, state.Played);

		// Back, and offered every country nobody plays - the one he had among them.
		CHostPeer back = host.Add("A", _ => { });
		Assert.Equal(new[] { Ger, Pol }, host.Unplayed());
		Assert.True(host.Assign(back, Ger));
		run.Pump();
		Assert.Contains(Ger, state.Played);
		Assert.DoesNotContain(Pol, state.Played);
	}

	[Fact]
	public void TakingAnotherCountryLeavesTheOneHeldToTheAi()
	{
		CGameState state = State();
		var run = new CSimulation(state);
		var host = new CHostSession(run);
		CHostPeer peer = host.Add("A", _ => { });
		host.Assign(peer, Pol);
		run.Pump();

		Assert.True(host.Assign(peer, Ger));
		run.Pump();
		Assert.Contains(Ger, state.Played);
		Assert.DoesNotContain(Pol, state.Played);
		Assert.Equal(Ger, peer.Country);
	}
}
