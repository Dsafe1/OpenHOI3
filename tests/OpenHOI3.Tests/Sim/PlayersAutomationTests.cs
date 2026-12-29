using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Multiplayer;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Settings;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What each player of a game between machines hands to the AI is his own country's alone
/// (<c>docs/multiplayer.md</c>, section 16).
/// </summary>
public class PlayersAutomationTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Eng = new("ENG");

	/// <summary>Germany the host's, the United Kingdom taken up by another machine's player.</summary>
	private static CGameState Two()
	{
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) }, new[]
		{
			new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
			new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "" },
		});
		state.Played.Add(Ger);
		CSetPlayedCommand.Take(state, state.Country(Eng)!);
		return state;
	}

	private static bool AiRuns(CGameState state, CCountryTag tag, EAutomation area) => CAutomation.AiRuns(state, state.Country(tag)!, area);

	[Theory]
	[InlineData("GER", "ENG")]
	[InlineData("ENG", "GER")]
	public void OnePlayersAreasHandedOverLeaveTheOthersAlone(string hands, string keeps)
	{
		CGameState state = Two();
		var one = new CCountryTag(hands);
		var other = new CCountryTag(keeps);
		foreach (EAutomation area in new[] { EAutomation.Diplomacy, EAutomation.Production, EAutomation.Technology, EAutomation.Politics, EAutomation.Intelligence })
		{
			new CSetAutomationCommand(one, area, 1).Execute(state);
			Assert.True(AiRuns(state, one, area));
			Assert.False(AiRuns(state, other, area));
		}
		new CSetAutomationCommand(one, EAutomation.Deployment, 1).Execute(state);
		Assert.False(state.AutomationOf(other).Has(EAutomation.Deployment));
		Assert.True(state.Country(one)!.ProductionCountdown > 0);
		Assert.Equal(0, state.Country(other)!.ProductionCountdown);
		new CSetSliderAutomationCommand(one, 2).Execute(state);
		Assert.Equal((2, 0), (state.AutomationOf(one).Sliders, state.AutomationOf(other).Sliders));
	}

	[Fact]
	public void ACountryTakenUpHasNothingHandedOverWhateverTheHostHas()
	{
		CGameState state = Two();
		CSetPlayedCommand.Leave(state, state.Country(Eng)!);
		new CSetAutomationCommand(Ger, EAutomation.Production, 1).Execute(state);

		CSetPlayedCommand.Take(state, state.Country(Eng)!);

		Assert.False(AiRuns(state, Eng, EAutomation.Production));
	}

	[Fact]
	public void ACountryLeftTakesItsPlayersAutomationWithIt()
	{
		CGameState state = Two();
		new CSetAutomationCommand(Eng, EAutomation.Production, 1).Execute(state);
		state.AutomateTrade.Add(Eng);

		CSetPlayedCommand.Leave(state, state.Country(Eng)!);
		CSetPlayedCommand.Take(state, state.Country(Eng)!);

		Assert.False(AiRuns(state, Eng, EAutomation.Production));
		Assert.DoesNotContain(Eng, state.AutomateTrade);
	}

	[Fact]
	public void AnotherPlayersAutomationIsNoClientsToSet()
	{
		Assert.True(COrderCheck.MayGive(new CSetAutomationCommand(Eng, EAutomation.Production, 1), Eng));
		Assert.False(COrderCheck.MayGive(new CSetAutomationCommand(Ger, EAutomation.Production, 1), Eng));
		Assert.False(COrderCheck.MayGive(new CSetSliderAutomationCommand(Ger, 1), Eng));
	}

	private static string Written(CGameState state)
	{
		var writer = new CSaveTextWriter();
		writer.OpenRoot();
		writer.Begin("ENG");
		CSaveAutomation.Write(writer, state, Eng);
		writer.End();
		return writer.Text;
	}

	[Fact]
	public void AnotherPlayersAutomationComesBackFromASave()
	{
		CGameState state = Two();
		// Nothing handed over writes nothing.
		Assert.DoesNotContain(CSaveAutomation.Key, Written(state));
		new CSetAutomationCommand(Eng, EAutomation.Politics, 1).Execute(state);
		new CSetAutomationCommand(Eng, EAutomation.Technology, 3).Execute(state);
		new CSetSliderAutomationCommand(Eng, 2).Execute(state);
		state.AutomateTrade.Add(Eng);

		CGameState read = Two();
		CCountry england = read.Country(Eng)!;
		CSaveAutomation.Read(read, Eng, ClausewitzParser.Parse(Written(state)).Get("ENG")!);
		england.UnitAi.PlayersPlansHour = read.TotalHours;
		CSetPlayedCommand.Take(read, england);

		CPlayerAutomation own = read.AutomationOf(Eng);
		Assert.Equal(state.AutomationOf(Eng).Flags, own.Flags);
		Assert.Equal((2, 3, 7), (own.Sliders, own.Technology, own.ArmiesLevel));
		Assert.Contains(Eng, read.AutomateTrade);
		Assert.True(read.Automation.IsFresh);
	}

	/// <summary>A save's game as it is loaded: Germany its own player's, with production handed over and its trade automated.</summary>
	private static CGameState Saved(bool severalPlayed)
	{
		CGameState state = Two();
		CSetPlayedCommand.Leave(state, state.Country(Eng)!);
		new CSetAutomationCommand(Ger, EAutomation.Production, 1).Execute(state);
		state.AutomateTrade.Add(Ger);
		state.Country(Ger)!.UnitAi.PlayersPlansHour = state.TotalHours;
		if (severalPlayed)
		{
			state.Country(Eng)!.UnitAi.PlayersPlansHour = state.TotalHours;
			state.OtherAutomation[Eng] = new CPlayerAutomation { Sliders = 2 };
		}
		return state;
	}

	[Fact]
	public void AnotherPlayerHostingASaveLeavesEachCountryItsOwnAutomation()
	{
		CGameState state = Saved(severalPlayed: true);
		CPlayerAutomation shown = new();
		shown.CopyFrom(CAutomation.OfSave(state, Eng));
		Assert.Equal(2, shown.Sliders);

		CSetPlayedCommand.TakeUpLoaded(state, Eng, () => state.Automation.CopyFrom(shown));
		CSetPlayedCommand.Take(state, state.Country(Ger)!);

		Assert.False(AiRuns(state, Eng, EAutomation.Production));
		Assert.Equal(2, state.AutomationOf(Eng).Sliders);
		Assert.True(AiRuns(state, Ger, EAutomation.Production));
		Assert.Equal(new[] { Ger }, state.AutomateTrade);
	}

	[Fact]
	public void TheSameHostHasTheLobbysChoicesAndTheOtherPlayerHisOwn()
	{
		CGameState state = Saved(severalPlayed: true);
		CSetPlayedCommand.TakeUpLoaded(state, Ger, () => state.Automation.Flags[(int)EAutomation.Politics] = 1);
		CSetPlayedCommand.Take(state, state.Country(Eng)!);

		Assert.True(AiRuns(state, Ger, EAutomation.Production));
		Assert.True(AiRuns(state, Ger, EAutomation.Politics));
		Assert.False(AiRuns(state, Eng, EAutomation.Politics));
		Assert.Equal(2, state.AutomationOf(Eng).Sliders);
		Assert.Equal(new[] { Ger }, state.AutomateTrade);
	}

	[Fact]
	public void APlayersOwnSaveTakesHisAutomationToTheCountryHeChooses()
	{
		CGameState state = Saved(severalPlayed: false);
		CSetPlayedCommand.TakeUpLoaded(state, Eng, () => { });

		Assert.True(AiRuns(state, Eng, EAutomation.Production));
		Assert.Equal(new[] { Eng }, state.AutomateTrade);
		Assert.Empty(state.OtherAutomation);
	}

	[Theory]
	[InlineData("0 1 0")]
	[InlineData("0 2 0 0 0 7 0 0 0 0")]
	[InlineData("0 1 0 0 0 7 0 0 9 0")]
	public void ALineThatIsNoAutomationHandsNothingOver(string line)
	{
		CGameState state = Two();
		CSaveAutomation.Read(state, Eng, ClausewitzParser.Parse($"ENG = {{ {CSaveAutomation.Key} = \"{line}\" }}").Get("ENG")!);
		Assert.True(state.AutomationOf(Eng).IsFresh);
	}
}
