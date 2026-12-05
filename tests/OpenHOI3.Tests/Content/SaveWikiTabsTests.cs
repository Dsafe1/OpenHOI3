using System;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The Wiki window's open tabs in an enhanced save, as <c>docs/mechanics/savegame.md</c>, section 28, has them: written
/// where the client gives them, read into the load's report through the loader's own dispatch of the top level, and
/// never into the game.
/// </summary>
public class SaveWikiTabsTests
{
	private static CGameState State(bool enhanced = true)
	{
		var state = new CGameState(new CDate(1940, 5, 10),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Sedan", isSea: false) },
			new[] { new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" } });
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state;
	}

	private static readonly CSavedWikiTabs Tabs = new(new[]
	{
		new CSavedWikiTab("wiki://main", "Main page", 0),
		// A past revision's day, and a search typed in another alphabet with quotes and braces in it.
		new CSavedWikiTab("wiki://country/GER@1938-03-09", "Germany", 1240),
		new CSavedWikiTab("wiki://search/Вперёд \"x\" {y}", "Search", 17),
	}, Front: 1);

	/// <summary>The save's text read back as the loader reads its top level: every key through <see cref="CSaveTop.Read"/>.</summary>
	private static (CGameState State, CSaveReport Report) Load(string save)
	{
		CGameState state = State();
		var report = new CSaveReport();
		foreach (ClausewitzNode node in ClausewitzParser.Parse(save).Children)
		{
			if (node.Key == CSaveWikiTabs.Key)
			{
				Assert.True(CSaveTop.Read(state, node, report));
			}
		}
		return (state, report);
	}

	[Fact]
	public void The_tabs_go_through_the_save_and_come_back_the_same()
	{
		CGameState state = State();
		string save = CSaveWriter.Write(state, wikiTabs: Tabs);
		Assert.Contains(CSaveWikiTabs.Key + "=", save);

		(CGameState loaded, CSaveReport report) = Load(save);
		Assert.Empty(report.UnreadKeys);
		CSavedWikiTabs back = report.WikiTabs!;
		Assert.Equal(Tabs.Tabs, back.Tabs);
		Assert.Equal(1, back.Front);
		// Written again from what was read: the same, word for word.
		Assert.Equal(save, CSaveWriter.Write(loaded, wikiTabs: back));
	}

	[Fact]
	public void The_tabs_are_not_the_games()
	{
		CGameState state = State();
		string with = CSaveWriter.Write(state, wikiTabs: Tabs);
		string without = CSaveWriter.Write(state);
		// The save with them is the one without, and their block.
		int start = with.IndexOf(CSaveWikiTabs.Key + "=", StringComparison.Ordinal);
		int end = with.IndexOf("\r\n}\r\n", start, StringComparison.Ordinal) + "\r\n}\r\n".Length;
		Assert.Equal(without, with.Remove(start, end - start));
		// And loaded, the game is the same as the one loaded without them: written again with none given, no block.
		(CGameState loaded, _) = Load(with);
		Assert.Equal(CSaveWriter.Write(Load(without).State), CSaveWriter.Write(loaded));
	}

	[Fact]
	public void A_save_without_the_block_has_no_tabs_and_a_faithful_game_writes_none()
	{
		(_, CSaveReport report) = Load(CSaveWriter.Write(State()));
		Assert.Null(report.WikiTabs);
		Assert.DoesNotContain(CSaveWikiTabs.Key, CSaveWriter.Write(State(enhanced: false), wikiTabs: Tabs));
		Assert.DoesNotContain(CSaveWikiTabs.Key, CSaveWriter.Write(State(), wikiTabs: new CSavedWikiTabs(Array.Empty<CSavedWikiTab>(), 0)));
	}

	[Fact]
	public void A_line_that_is_no_tab_is_reported_and_the_front_held_to_the_tabs_read()
	{
		// Two tabs written, the second in front; two lines that are no tab put before them, and the front read as past them.
		string save = CSaveWriter.Write(State(), wikiTabs: new CSavedWikiTabs(new[] { Tabs.Tabs[0], Tabs.Tabs[1] }, 1));
		Assert.Contains("front=1", save);
		string broken = save.Replace("front=1", "front=5\r\nt={ 1 2 }\r\nt={ notletters tx 0 }", StringComparison.Ordinal);
		(_, CSaveReport report) = Load(broken);
		Assert.Equal(2, report.UnreadKeys[(CSaveWikiTabs.Key, "t")]);
		Assert.Equal(2, report.WikiTabs!.Tabs.Count);
		Assert.Equal(1, report.WikiTabs.Front);
	}
}
