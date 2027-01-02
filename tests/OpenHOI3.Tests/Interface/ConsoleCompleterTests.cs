using System.Linq;
using OpenHOI3.Interface.Console;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Revolts;

namespace OpenHOI3.Tests.Interface;

/// <summary>Tab in the console, against <c>docs/mechanics/console.md</c>, section 1.</summary>
public class ConsoleCompleterTests
{
	private static CGameState World()
	{
		CCountry[] countries = new[] { "GER", "GRE", "ENG", "---" }
			.Select(tag => new CCountry { Tag = new CCountryTag(tag), Name = tag, DefinitionFile = "" }).ToArray();
		var berlin = new CProvince(1, "Berlin", isSea: false) { Owner = new CCountryTag("GER") };
		return new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false), berlin }, countries);
	}

	private static CConsoleCompletion? Tab(string text, int? caret = null) => CConsoleCompleter.Complete(World(), text, caret ?? text.Length);

	[Fact]
	public void TheOneCommandThatFitsIsFilledInWithASpaceAfterIt()
	{
		CConsoleCompletion completion = Tab("mon")!;
		Assert.Equal((0, "money "), (completion.From, completion.Word));
		Assert.Empty(completion.Choices);
		Assert.Equal("money ", Tab("MON")!.Word);
		Assert.Equal("manpower ", Tab("manp")!.Word);
	}

	[Fact]
	public void SeveralAreFilledInAsFarAsTheyAgreeAndThenListed()
	{
		CConsoleCompletion first = Tab("ins")!;
		Assert.Equal("instant", first.Word);
		Assert.Empty(first.Choices);
		CConsoleCompletion second = Tab("instant")!;
		Assert.Equal("instant", second.Word);
		Assert.Equal(new[] { "instantconstruction", "instantproduction", "instantresearch" }, second.Choices);
	}

	[Fact]
	public void TheDevelopersRowsAndUnknownWordsGiveNothing()
	{
		Assert.Null(Tab("cras"));
		Assert.Null(Tab("nonsense"));
		Assert.Null(Tab("nonsense G"));
		Assert.Null(Tab("money 5"));
	}

	[Fact]
	public void ATagIsFoundWithoutItsCaseAndOnlyWithLandToBePlayed()
	{
		CConsoleCompletion played = Tab("tag g")!;
		Assert.Equal((4, "GER "), (played.From, played.Word));
		CConsoleCompletion any = Tab("conquerall g")!;
		Assert.Equal("G", any.Word);
		Assert.Equal(new[] { "GER", "GRE" }, any.Choices);
		Assert.Equal(new[] { "ENG", "GER", "GRE" }, Tab("conquerall ")!.Choices);
		Assert.Equal("ENG ", Tab("surrender GER e")!.Word);
		Assert.Null(Tab("surrender GER ENG g"));
		Assert.Contains("all", Tab("aipause ")!.Choices);
	}

	[Fact]
	public void DebugsWordsAndWhatTheyTake()
	{
		Assert.Equal("wireframe ", Tab("debug w")!.Word);
		Assert.Equal("Borders ", Tab("debug render bo")!.Word);
		Assert.Equal("ENG ", Tab("debug ai e")!.Word);
		Assert.Null(Tab("debug fow e"));
	}

	[Fact]
	public void TheRebelTypesAreTheGames()
	{
		CGameState state = World();
		state.RebelTypes = new[] { new CRebelType("nationalist_rebels", 0) };
		Assert.Equal("nationalist_rebels ", CConsoleCompleter.Complete(state, "revolt n", 8)!.Word);
	}

	[Fact]
	public void TheWordBeforeTheCaretIsTheOneFilledIn()
	{
		// What follows the caret stays, and its space is not doubled.
		CConsoleCompletion completion = Tab("surrender ge ENG", 12)!;
		Assert.Equal((10, "GER"), (completion.From, completion.Word));
		Assert.Equal((2, "money "), (Tab("  mon")!.From, Tab("  mon")!.Word));
	}

	[Fact]
	public void TheListIsLaidOutInRowsThatFit()
	{
		string[] words = { "aaa", "bbb", "ccc", "dddddddddddddd" };
		Assert.Equal(new[] { "aaa  bbb", "ccc", "dddddddddddddd" }, CConsoleCompleter.Rows(words, text => text.Length, 10));
	}
}
