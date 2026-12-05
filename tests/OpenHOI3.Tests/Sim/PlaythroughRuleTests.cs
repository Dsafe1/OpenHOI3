using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The playthrough record behind the lobby's rule to collect statistics (<c>docs/mechanics/playthrough.md</c>, section
/// 1): with the rule off nothing is recorded or saved and there is no Wiki; a save's record is dropped as the rule is
/// turned off at Play, and begun at the load as it is turned on; a save that holds a record keeps its Wiki whatever its
/// rule says; and the player's notes stay in the save either way.
/// </summary>
public class PlaythroughRuleTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static CGameState State(bool collect = true)
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Potsdam", isSea: false) { Owner = Ger, Controller = Ger },
			},
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.GamePlay.CollectStatistics = collect;
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var unit = new CUnit(EUnitKind.Division, Ger) { Id = 1, Location = 1, Name = "1. Infanterie-Division" };
		unit.SubUnits.Add(new CSubUnit(infantry) { Id = 10, Unit = unit, Name = "Infanterie" });
		state.Country(Ger)!.Units.Add(unit);
		return state;
	}

	/// <summary>A new game made: its record started as <c>CGameStateLoader.LoadStart</c> starts it, and some hours played.</summary>
	private static CGameState NewGame(bool collect)
	{
		CGameState state = State(collect);
		state.Playthrough.Start(state);
		Hours(state, 50);
		return state;
	}

	private static void Hours(CGameState state, int hours)
	{
		for (int hour = 0; hour < hours; hour++)
		{
			CDate before = state.Date;
			state.AdvanceOneHour();
			state.Playthrough.RunHour(state, before);
		}
	}

	/// <summary>
	/// A save read into another game as the loader reads it: at the saved game's hour, what the history gave cleared, the
	/// save's own blocks in their order, and the record started on the game as loaded.
	/// </summary>
	private static CGameState Load(string save, CGameState saved)
	{
		CGameState loaded = State();
		loaded.SetClock(saved.TotalHours);
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		foreach (ClausewitzNode node in ClausewitzParser.Parse(save).Children)
		{
			CSaveTop.Read(loaded, node, report);
		}
		loaded.LoadedFromSave = true;
		loaded.Playthrough.Start(loaded);
		return loaded;
	}

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Localise(string key) => key == "GER" ? "Germany" : key;

	[Fact]
	public void With_the_rule_off_nothing_is_recorded_or_saved_and_there_is_no_wiki()
	{
		CGameState state = NewGame(collect: false);

		Assert.Equal(0, state.Playthrough.Rows);
		Assert.False(CWiki.Available(state));
		string save = CSaveWriter.Write(state);
		Assert.DoesNotContain(CSavePlaythrough.Key + "=", save);
		// The rule itself goes with the save, as before.
		Assert.Contains("collect=no", save);
		// And loaded, the game is as it was: no record, no Wiki.
		CGameState loaded = Load(save, state);
		Assert.False(loaded.GamePlay.CollectStatistics);
		Assert.Equal(0, loaded.Playthrough.Rows);
		Assert.False(CWiki.Available(loaded));
	}

	[Fact]
	public void A_saves_record_is_dropped_as_the_rule_is_turned_off_at_play()
	{
		CGameState state = NewGame(collect: true);
		string save = CSaveWriter.Write(state);
		Assert.Contains(CSavePlaythrough.Key + "=", save);

		CGameState loaded = Load(save, state);
		Assert.True(loaded.Playthrough.Rows > 0);
		// The host turns the rule off in the lobby, and presses Play.
		loaded.GamePlay.CollectStatistics = false;
		loaded.Playthrough.FollowRule(loaded);

		Assert.Equal(0, loaded.Playthrough.Rows);
		Assert.False(CWiki.Available(loaded));
		Hours(loaded, 5);
		Assert.Equal(0, loaded.Playthrough.Rows);
		string next = CSaveWriter.Write(loaded);
		Assert.DoesNotContain(CSavePlaythrough.Key + "=", next);
		Assert.Contains("collect=no", next);
	}

	[Fact]
	public void A_save_written_with_collect_no_beside_its_record_loads_with_its_wiki()
	{
		CGameState state = NewGame(collect: true);
		long rows = state.Playthrough.Rows;
		// As a save from before the record followed the rule: the rule off, the record kept all the same.
		string save = CSaveWriter.Write(state).Replace("collect=yes", "collect=no", StringComparison.Ordinal);
		Assert.Contains("collect=no", save);
		Assert.Contains(CSavePlaythrough.Key + "=", save);

		CGameState loaded = Load(save, state);
		Assert.True(loaded.GamePlay.CollectStatistics);
		Assert.Equal(rows, loaded.Playthrough.Rows);
		Assert.True(CWiki.Available(loaded));
		// Play with the rule as the lobby then shows it keeps the record, and its saves say so.
		loaded.Playthrough.FollowRule(loaded);
		Assert.Equal(rows, loaded.Playthrough.Rows);
		Assert.False(loaded.Playthrough.BeganAtLoad);
		Assert.Contains("collect=yes", CSaveWriter.Write(loaded));
		Assert.NotNull(new CWiki(Localise).Page(loaded, CWikiAddress.Main));
	}

	[Fact]
	public void The_rule_turned_on_for_a_save_without_a_record_begins_it_at_the_load()
	{
		CGameState state = NewGame(collect: false);
		CGameState loaded = Load(CSaveWriter.Write(state), state);
		Assert.Equal(0, loaded.Playthrough.Rows);

		// The host turns the rule on in the lobby, and presses Play: the record begins with the game as loaded.
		loaded.GamePlay.CollectStatistics = true;
		loaded.Playthrough.FollowRule(loaded);
		Assert.True(loaded.Playthrough.Rows > 0);
		Assert.True(loaded.Playthrough.BeganAtLoad);
		Assert.True(CWiki.Available(loaded));
		Assert.Equal(loaded.TotalHours, new CWikiRecord(loaded, new CWikiWords(Localise)).Began);
		Assert.Equal(new CDate(1936, 1, 3), loaded.Date);

		// Its pages call its first day the chronicle's, not the game's start.
		var wiki = new CWiki(Localise);
		CWikiPage main = wiki.Page(loaded, CWikiAddress.Main)!;
		Assert.Contains("\nThis chronicle begins on 3 January 1936; what happened in the game before it is not recorded.", Says(main.Lead));
		CWikiPage unit = wiki.Page(loaded, new CWikiAddress(EWikiKind.Unit, "1"))!;
		string unitText = string.Concat(unit.Sections.SelectMany(s => s.Blocks).Select(b => Says(b.Paragraph ?? new List<CWikiRun>())));
		Assert.Contains("in service when the chronicle began", unitText);
		Assert.DoesNotContain("when the game began", unitText);

		// Saved and loaded again, it is still the chronicle's start.
		Hours(loaded, 5);
		string again = CSaveWriter.Write(loaded);
		Assert.Contains("began_at_load=yes", again);
		CGameState reloaded = Load(again, loaded);
		Assert.True(reloaded.Playthrough.BeganAtLoad);
		Assert.Equal(loaded.Playthrough.Rows, reloaded.Playthrough.Rows);

		// A new game's record began with it, and says nothing of a load.
		CGameState fresh = NewGame(collect: true);
		Assert.False(fresh.Playthrough.BeganAtLoad);
		Assert.DoesNotContain("began_at_load", CSaveWriter.Write(fresh));
		Assert.DoesNotContain("This chronicle begins", Says(wiki.Page(fresh, CWikiAddress.Main)!.Lead));
	}

	[Fact]
	public void The_players_notes_stay_in_the_save_with_the_rule_off()
	{
		CGameState state = NewGame(collect: true);
		state.Notes.Write("wiki://country/GER", "Germany", "Watch the Rhineland.", false, state.Date.DayNumber);
		CGameState loaded = Load(CSaveWriter.Write(state), state);
		loaded.GamePlay.CollectStatistics = false;
		loaded.Playthrough.FollowRule(loaded);
		Hours(loaded, 5);

		string save = CSaveWriter.Write(loaded);
		Assert.DoesNotContain(CSavePlaythrough.Key + "=", save);
		Assert.Contains(CSaveNotes.Key + "=", save);
		CGameState again = Load(save, loaded);
		Assert.Equal(state.Notes.All(), again.Notes.All());
		Assert.Equal("Watch the Rhineland.", again.Notes.Get("wiki://country/GER")!.Text);
	}
}
