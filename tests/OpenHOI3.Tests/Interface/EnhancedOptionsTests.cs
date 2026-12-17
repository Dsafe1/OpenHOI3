using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Saves;
using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Events;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The options an enhanced game adds, against <c>docs/mechanics/gameoptions.md</c>, section 5, and
/// <c>savegame.md</c>, section 11.1: their file, the rows' steps and words, the rows' elements copied from the autosave
/// row, the two extra autosaves' days and timer, the pointer at the screen's edge, and where an event's window stands.
/// </summary>
public class EnhancedOptionsTests
{
	// --- the file ---

	[Fact]
	public void The_window_mode_is_written_only_once_chosen_and_read_back()
	{
		var warnings = new List<string>();
		Assert.DoesNotContain("window_mode", CEnhancedSettingsFile.Write(CEnhancedSettings.Default));
		Assert.Null(CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(CEnhancedSettings.Default), "test", warnings.Add).WindowMode);

		foreach (EWindowMode mode in new[] { EWindowMode.Fullscreen, EWindowMode.Windowed, EWindowMode.Borderless })
		{
			CEnhancedSettings chosen = CEnhancedSettings.Default with { WindowMode = mode };
			Assert.Equal(chosen, CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(chosen), "test", warnings.Add));
		}
		Assert.Contains("window_mode = borderless", CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { WindowMode = EWindowMode.Borderless }));
		Assert.Empty(warnings);

		// A word that is no mode is told and leaves none chosen.
		Assert.Null(CEnhancedSettingsFile.Parse("window_mode = huge", "test", warnings.Add).WindowMode);
		Assert.Single(warnings);
	}

	[Fact]
	public void The_interface_scale_is_written_only_once_chosen_held_and_read_back()
	{
		var warnings = new List<string>();
		Assert.DoesNotContain("ui_scale", CEnhancedSettingsFile.Write(CEnhancedSettings.Default));
		Assert.Null(CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(CEnhancedSettings.Default), "test", warnings.Add).UiScale);

		CEnhancedSettings chosen = CEnhancedSettings.Default with { UiScale = 0.75f, WindowMode = EWindowMode.Borderless };
		Assert.Contains("ui_scale = 0.75\n", CEnhancedSettingsFile.Write(chosen));
		Assert.Equal(chosen, CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(chosen), "test", warnings.Add));
		// A figure beyond the range is held to it.
		Assert.Equal(1.5f, CEnhancedSettingsFile.Parse("ui_scale = 4", "test", warnings.Add).UiScale);
		Assert.Equal(0.5f, CEnhancedSettingsFile.Parse("ui_scale = 0.01", "test", warnings.Add).UiScale);
		Assert.Empty(warnings);

		// A word that is no figure is told and leaves none chosen.
		Assert.Null(CEnhancedSettingsFile.Parse("ui_scale = large", "test", warnings.Add).UiScale);
		Assert.Single(warnings);
	}

	[Fact]
	public void TheFileIsReadBackAsWrittenAndNoFileIsTheOriginalsBehaviour()
	{
		var settings = new CEnhancedSettings(2, 15, false, EEventWindowPlace.Centre);
		var warnings = new List<string>();
		Assert.Equal(settings, CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(settings), "test", warnings.Add));
		Assert.Empty(warnings);

		string none = Path.Combine(Path.GetTempPath(), "openhoi3-no-such-" + Guid.NewGuid().ToString("N") + ".txt");
		CEnhancedSettings defaults = CEnhancedSettingsFile.Read(none);
		Assert.Equal(0, defaults.PreMonthDays);
		Assert.Equal(0, defaults.TimedMinutes);
		Assert.True(defaults.EdgeScrolling);
		Assert.Equal(EEventWindowPlace.AsFiled, defaults.EventWindow);
	}

	[Fact]
	public void TheKeyAndTheLookOfAModsWindowsAreKeptInTheFileAndTheOptionsRowsLeaveThemAlone()
	{
		// A key's name with a space in it, which is why it is written in quotes.
		var settings = new CEnhancedSettings(0, 0, true, EEventWindowPlace.AsFiled, "Page Up", "light");
		var warnings = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(settings), "test", warnings.Add);
		Assert.Equal("Page Up", read.WindowKey);
		Assert.Equal("light", read.WindowTheme);
		Assert.Empty(warnings);

		// A file of before these two has neither: Insert and the dark look.
		CEnhancedSettings older = CEnhancedSettingsFile.Parse("edge_scrolling = no\n", "test", warnings.Add);
		Assert.Equal("Insert", older.WindowKey);
		Assert.Equal("dark", older.WindowTheme);
		// A look that is none is reported and left at the default.
		Assert.Equal("dark", CEnhancedSettingsFile.Parse("window_theme = purple\n", "test", warnings.Add).WindowTheme);
		Assert.Single(warnings);
		// The army green look, which is none of the drawing library's own, is one of them.
		Assert.Equal("army_green", CEnhancedSettingsFile.Parse("window_theme = army_green\n", "test", warnings.Add).WindowTheme);
		Assert.Single(warnings);

		// The game options' rows show neither, and applying them changes neither.
		var rows = new CEnhancedOptions();
		rows.Refresh(settings);
		CEnhancedSettings applied = rows.Apply(settings);
		Assert.Equal("Page Up", applied.WindowKey);
		Assert.Equal("light", applied.WindowTheme);
	}

	[Fact]
	public void ApplyLaysTheRowsOverTheFileAsItStandsNotAsItWasAtTheOpening()
	{
		// The options opened over a file of the defaults; a row stepped.
		var rows = new CEnhancedOptions();
		rows.Refresh(CEnhancedSettings.Default);
		rows.Step("edge", 1);

		// Meanwhile the Wiki's window and a mod's page wrote theirs into the file.
		var place = new CWindowPlace(40, 60, 900, 500);
		CEnhancedSettings now = CEnhancedSettings.Default with
		{
			WikiTheme = "light", WikiFontSize = "large", WikiExplanations = true, WikiWindow = place,
			WindowKey = "Page Up", MapPalette = "custom",
		};

		CEnhancedSettings applied = rows.Apply(now);
		Assert.Equal(now with { EdgeScrolling = false }, applied);
		Assert.Equal(place, applied.WikiWindow);
		Assert.Equal("large", applied.WikiFontSize);
	}

	[Fact]
	public void AFigureIsHeldToWhatItMayBeAndWhatIsNotUnderstoodIsReported()
	{
		var warnings = new List<string>();
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(
			"premonth_autosave_days = 40\ntimed_autosave_minutes = 900\nedge_scrolling = maybe\nevent_window = right\nsomething = 1\n",
			"test", warnings.Add);
		Assert.Equal(27, read.PreMonthDays);
		Assert.Equal(240, read.TimedMinutes);
		Assert.True(read.EdgeScrolling);
		Assert.Equal(EEventWindowPlace.AsFiled, read.EventWindow);
		Assert.Equal(3, warnings.Count);
	}

	// --- the rows ---

	[Fact]
	public void TheArrowsStepEachRowAndWrapAtItsEnds()
	{
		var options = new CEnhancedOptions();
		options.Refresh(CEnhancedSettings.Default);

		options.Step("premonth", -1);
		Assert.Equal(27, options.PreMonthDays);
		options.Step("premonth", 1);
		Assert.Equal(0, options.PreMonthDays);
		options.Step("premonth", 1);
		Assert.Equal(1, options.PreMonthDays);

		options.Step("timed", 1);
		Assert.Equal(5, options.TimedMinutes);
		options.Step("timed", -1);
		options.Step("timed", -1);
		Assert.Equal(240, options.TimedMinutes);
		options.Step("timed", 1);
		Assert.Equal(0, options.TimedMinutes);

		options.Step("edge", 1);
		Assert.False(options.EdgeScrolling);
		options.Step("edge", -1);
		Assert.True(options.EdgeScrolling);

		options.Step("event", 1);
		Assert.Equal(EEventWindowPlace.Left, options.EventWindow);
		options.Step("event", 1);
		Assert.Equal(EEventWindowPlace.Centre, options.EventWindow);
		options.Step("event", 1);
		Assert.Equal(EEventWindowPlace.AsFiled, options.EventWindow);
		options.Step("event", -1);
		Assert.Equal(EEventWindowPlace.Centre, options.EventWindow);

		Assert.Equal(new CEnhancedSettings(1, 0, true, EEventWindowPlace.Centre), options.Apply(CEnhancedSettings.Default));

		// The message popups' row steps through the same three places, on its own.
		options.Step("popup", 1);
		Assert.Equal(EEventWindowPlace.Left, options.MessagePopup);
		Assert.Equal(EEventWindowPlace.Centre, options.EventWindow);
		options.Step("popup", -1);
		options.Step("popup", -1);
		Assert.Equal(EEventWindowPlace.Centre, options.MessagePopup);
		Assert.Equal(CEnhancedSettings.Default with { PreMonthDays = 1, EventWindow = EEventWindowPlace.Centre, MessagePopup = EEventWindowPlace.Centre },
			options.Apply(CEnhancedSettings.Default));
	}

	[Fact]
	public void WhereMessagePopupsComeUpIsKeptInTheFileAndAnOlderFileLeavesThemWhereTheirFilePutsThem()
	{
		var warnings = new List<string>();
		var settings = CEnhancedSettings.Default with { MessagePopup = EEventWindowPlace.Left };
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(settings), "test", warnings.Add);
		Assert.Equal(EEventWindowPlace.Left, read.MessagePopup);
		Assert.Equal(EEventWindowPlace.AsFiled, read.EventWindow);
		Assert.Empty(warnings);

		Assert.Equal(EEventWindowPlace.Centre, CEnhancedSettingsFile.Parse("popup_window = centre\n", "test", warnings.Add).MessagePopup);
		Assert.Equal(EEventWindowPlace.AsFiled, CEnhancedSettingsFile.Parse("event_window = left\n", "test", warnings.Add).MessagePopup);
		Assert.Empty(warnings);
		Assert.Equal(EEventWindowPlace.AsFiled, CEnhancedSettingsFile.Parse("popup_window = right\n", "test", warnings.Add).MessagePopup);
		Assert.Single(warnings);

		// The row says its places in the event windows' words.
		var options = new CEnhancedOptions();
		options.Refresh(settings);
		Assert.Equal("OPENHOI_OPT_EVENT_LEFT", CEnhancedOptionsText.ValueKey("popup", options));
		Assert.Equal("OPENHOI_OPT_EVENT_DEFAULT", CEnhancedOptionsText.ValueKey("event", options));
	}

	[Fact]
	public void AMessagePopupStandsAtTheLeftOrInTheMiddleBeforeTheCascade()
	{
		// The default popup is 400 wide, its file putting it at 760 on a screen 1920 wide.
		Assert.Equal(760f, CPopupPlacement.WindowX(EEventWindowPlace.AsFiled, 760, 400, 1920));
		Assert.Equal(0f, CPopupPlacement.WindowX(EEventWindowPlace.Left, 760, 400, 1920));
		Assert.Equal(760f, CPopupPlacement.WindowX(EEventWindowPlace.Centre, 100, 400, 1920));
		Assert.Equal(560f, CPopupPlacement.WindowX(EEventWindowPlace.Centre, 100, 401, 1521));

		// The cascade counts from there: the third popup at the left stands 30 right of the edge.
		(float x, _) = CPopupPlacement.Place(CPopupPlacement.WindowX(EEventWindowPlace.Left, 760, 400, 1920), 200, 400, 300, 1920, 1080, 3);
		Assert.Equal(30f, x);
	}

	[Fact]
	public void ATimerTheFileSetBetweenTwoStepsGoesToTheStepBesideIt()
	{
		Assert.Equal(15, CEnhancedOptions.StepMinutes(12, 1));
		Assert.Equal(10, CEnhancedOptions.StepMinutes(12, -1));
		Assert.Equal(5, CEnhancedOptions.StepMinutes(3, 1));
		Assert.Equal(0, CEnhancedOptions.StepMinutes(3, -1));
	}

	[Fact]
	public void ARowShowsItsKeysTextFromTheLocalisationWithItsFigurePutIn()
	{
		var table = new Dictionary<string, string>
		{
			["OPENHOI_OPT_OFF"] = "Aus",
			["OPENHOI_OPT_ON"] = "An",
			["OPENHOI_OPT_PREMONTH_ONE"] = "Am letzten Tag",
			["OPENHOI_OPT_PREMONTH_DAYS"] = "$DAYS$ Tage vorher",
			["OPENHOI_OPT_TIMED_MINUTES"] = "Alle $MINUTES$ Minuten",
			["OPENHOI_OPT_EVENT_LEFT"] = "Links",
		};
		// As the localisation answers: a key no table has is itself.
		string Localise(string key) => table.TryGetValue(key, out string? text) ? text : key;

		var options = new CEnhancedOptions();
		options.Refresh(new CEnhancedSettings(2, 15, false, EEventWindowPlace.Left));
		Assert.Equal("2 Tage vorher", CEnhancedOptionsText.Value("premonth", options, Localise));
		Assert.Equal("Alle 15 Minuten", CEnhancedOptionsText.Value("timed", options, Localise));
		Assert.Equal("Aus", CEnhancedOptionsText.Value("edge", options, Localise));
		Assert.Equal("Links", CEnhancedOptionsText.Value("event", options, Localise));

		options.Refresh(new CEnhancedSettings(1, 0, true, EEventWindowPlace.Centre));
		Assert.Equal("Am letzten Tag", CEnhancedOptionsText.Value("premonth", options, Localise));
		Assert.Equal("Aus", CEnhancedOptionsText.Value("timed", options, Localise));
		Assert.Equal("An", CEnhancedOptionsText.Value("edge", options, Localise));
		// Nothing is worded by the engine: a text no table gives shows as its key.
		Assert.Equal("OPENHOI_OPT_EVENT_CENTRE", CEnhancedOptionsText.Value("event", options, Localise));
		options.Refresh(CEnhancedSettings.Default);
		Assert.Equal("OPENHOI_OPT_EVENT_DEFAULT", CEnhancedOptionsText.Value("event", options, Localise));
	}

	[Fact]
	public void TheRowsElementsAreFoundByTheNamesAModDeclaresThemUnder()
	{
		Assert.Equal("openhoi_game_options", CEnhancedOptionRows.WindowName);
		Assert.Equal("openhoi_timed_label", CEnhancedOptionRows.LabelName("timed"));
		Assert.Equal("openhoi_timed_value", CEnhancedOptionRows.ValueName("timed"));
		Assert.Equal("decrease_openhoi_timed_button", CEnhancedOptionRows.DecreaseName("timed"));
		Assert.Equal("increase_openhoi_timed_button", CEnhancedOptionRows.IncreaseName("timed"));
	}

	[Fact]
	public void AModsEnhancedInterfaceFolderIsReadOnlyWhereTheModeIsOn()
	{
		string root = Path.Combine(Path.GetTempPath(), "openhoi3-enhgui-" + Guid.NewGuid().ToString("N"));
		try
		{
			Directory.CreateDirectory(Path.Combine(root, "interface", "openhoi"));
			Directory.CreateDirectory(Path.Combine(root, "tfh", "common"));
			File.WriteAllText(Path.Combine(root, "interface", "core.gui"),
				"guiTypes = { windowType = { name = \"plain_window\" size = { x = 10 y = 10 } } }");
			File.WriteAllText(Path.Combine(root, "interface", "openhoi", "gameoptions.gui"),
				"guiTypes = { windowType = { name = \"openhoi_game_options\" size = { x = 240 y = 300 }\n"
				+ "guiButtonType = { name = \"increase_openhoi_edge_button\" position = { x = 165 y = 10 } quadTextureSprite = \"option_next\" } } }");
			var warnings = new List<string>();

			// A faithful game: the folder is not read, whatever lies in it.
			CGuiTypes faithful = CGuiTypes.Load(OpenHOI3.Content.CDirectorySettings.At(root), warnings.Add);
			Assert.NotNull(faithful.FindWindow("plain_window"));
			Assert.Null(faithful.FindWindow(CEnhancedOptionRows.WindowName));

			// An enhanced one: its declarations are there with the rest.
			File.WriteAllText(Path.Combine(root, "tfh", "common", "openhoi_enhanced.txt"), "");
			CGuiTypes enhanced = CGuiTypes.Load(OpenHOI3.Content.CDirectorySettings.At(root), warnings.Add);
			Assert.NotNull(enhanced.FindWindow("plain_window"));
			CGuiWindowType? window = enhanced.FindWindow(CEnhancedOptionRows.WindowName);
			Assert.NotNull(window);
			Assert.NotNull(window!.Find<CGuiButtonType>("increase_openhoi_edge_button"));
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}

	[Fact]
	public void AModsEnhancedLocalisationFolderIsReadOnlyWhereTheModeIsOnAndAfterTheRest()
	{
		string root = Path.Combine(Path.GetTempPath(), "openhoi3-enhloc-" + Guid.NewGuid().ToString("N"));
		try
		{
			Directory.CreateDirectory(Path.Combine(root, "localisation", "openhoi"));
			Directory.CreateDirectory(Path.Combine(root, "tfh", "common"));
			File.WriteAllText(Path.Combine(root, "localisation", "text.csv"), "PLAIN;Plain;;;;;;;;;;;;;x\nSHARED;The original's;;;;;;;;;;;;;x\n");
			File.WriteAllText(Path.Combine(root, "localisation", "openhoi", "options.csv"),
				"OPENHOI_OPT_OFF;Off;;;;;;;;;;;;;x\nSHARED;Ours;;;;;;;;;;;;;x\n");
			var warnings = new List<string>();

			// A faithful game: the folder is not read, as the original does not read it.
			var faithful = OpenHOI3.Content.CLocalisation.Load(OpenHOI3.Content.CDirectorySettings.At(root), warn: warnings.Add);
			Assert.Equal("Plain", faithful.Localise("PLAIN"));
			Assert.Null(faithful.Find("OPENHOI_OPT_OFF"));

			// An enhanced one: its tables after the rest, so a key both have keeps the first text, as between any two tables.
			File.WriteAllText(Path.Combine(root, "tfh", "common", "openhoi_enhanced.txt"), "");
			var enhanced = OpenHOI3.Content.CLocalisation.Load(OpenHOI3.Content.CDirectorySettings.At(root), warn: warnings.Add);
			Assert.Equal("Off", enhanced.Localise("OPENHOI_OPT_OFF"));
			Assert.Equal("Plain", enhanced.Localise("PLAIN"));
			Assert.Equal("The original's", enhanced.Localise("SHARED"));
		}
		finally
		{
			Directory.Delete(root, recursive: true);
		}
	}

	// --- the extra autosaves ---

	[Fact]
	public void ThePreMonthDayIsCountedBackFromEachMonthsOwnEnd()
	{
		Assert.True(CExtraAutosaves.IsPreMonthDay(new CDate(1936, 1, 30), 2));
		Assert.False(CExtraAutosaves.IsPreMonthDay(new CDate(1936, 1, 31), 2));
		// No leap years on the original's calendar: February has 28 days in 1936 too.
		Assert.True(CExtraAutosaves.IsPreMonthDay(new CDate(1936, 2, 27), 2));
		Assert.True(CExtraAutosaves.IsPreMonthDay(new CDate(1936, 4, 30), 1));
		Assert.True(CExtraAutosaves.IsPreMonthDay(new CDate(1936, 2, 2), 27));
		Assert.False(CExtraAutosaves.IsPreMonthDay(new CDate(1936, 1, 31), 0));
	}

	[Fact]
	public void ThePreMonthSaveIsAskedOnceOnItsDay()
	{
		var saves = new CExtraAutosaves();
		var settings = new CEnhancedSettings(PreMonthDays: 2);
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 29), 0));
		Assert.Equal(EExtraAutosave.PreMonth, saves.Decide(settings, new CDate(1936, 1, 30), 0));
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 30), 0));
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 31), 0));
		Assert.Equal(EExtraAutosave.PreMonth, saves.Decide(settings, new CDate(1936, 2, 27), 0));
		// With neither on, nothing is ever asked.
		Assert.Equal(EExtraAutosave.None, new CExtraAutosaves().Decide(CEnhancedSettings.Default, new CDate(1936, 1, 30), 0));
	}

	[Fact]
	public void TheTimerStartsOnTheFirstDayAndAsksOnceItsIntervalIsUp()
	{
		const long minute = 60_000;
		var saves = new CExtraAutosaves();
		var settings = new CEnhancedSettings(TimedMinutes: 15);
		// The first day starts the timer and asks nothing.
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 1), 100 * minute));
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 2), 114 * minute));
		Assert.Equal(EExtraAutosave.Timed, saves.Decide(settings, new CDate(1936, 1, 3), 115 * minute));
		// And counts afresh from the save.
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 4), 129 * minute));
		Assert.Equal(EExtraAutosave.Timed, saves.Decide(settings, new CDate(1936, 1, 5), 131 * minute));

		// Switched off, the timer stops: switched on again, the first day only starts it.
		Assert.Equal(EExtraAutosave.None, saves.Decide(CEnhancedSettings.Default, new CDate(1936, 1, 6), 500 * minute));
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 7), 900 * minute));
		Assert.Equal(EExtraAutosave.Timed, saves.Decide(settings, new CDate(1936, 1, 8), 915 * minute));
	}

	[Fact]
	public void APreMonthSaveComesFirstAndStartsTheTimerAfresh()
	{
		const long minute = 60_000;
		var saves = new CExtraAutosaves();
		var settings = new CEnhancedSettings(PreMonthDays: 2, TimedMinutes: 15);
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 29), 0));
		// The timer is up on the pre-month day: one save, the pre-month one.
		Assert.Equal(EExtraAutosave.PreMonth, saves.Decide(settings, new CDate(1936, 1, 30), 20 * minute));
		Assert.Equal(EExtraAutosave.None, saves.Decide(settings, new CDate(1936, 1, 31), 34 * minute));
		Assert.Equal(EExtraAutosave.Timed, saves.Decide(settings, new CDate(1936, 2, 1), 35 * minute));
	}

	[Fact]
	public void EachKindHasThreeFilesOfItsOwn()
	{
		Assert.Equal(new[] { "autosave_premonth.hoi3", "oldautosave_premonth.hoi3", "olderautosave_premonth.hoi3" }, CExtraAutosaves.PreMonthFiles);
		Assert.Equal(new[] { "autosave_timed.hoi3", "oldautosave_timed.hoi3", "olderautosave_timed.hoi3" }, CExtraAutosaves.FilesOf(EExtraAutosave.Timed));
		Assert.Empty(CExtraAutosaves.PreMonthFiles.Intersect(CAutosave.Files));
	}

	// --- the map and the event window ---

	[Fact]
	public void ThePointerWithinSixPixelsOfAnEdgeScrollsThatWay()
	{
		var view = new Vector2(1920, 1080);
		Assert.Equal(Vector2.Zero, CMapEdgeScroll.Direction(new Vector2(960, 540), view));
		Assert.Equal(new Vector2(-1, 0), CMapEdgeScroll.Direction(new Vector2(5, 540), view));
		Assert.Equal(Vector2.Zero, CMapEdgeScroll.Direction(new Vector2(6, 540), view));
		Assert.Equal(Vector2.Zero, CMapEdgeScroll.Direction(new Vector2(1913, 540), view));
		Assert.Equal(new Vector2(1, 0), CMapEdgeScroll.Direction(new Vector2(1914, 540), view));
		Assert.Equal(new Vector2(0, -1), CMapEdgeScroll.Direction(new Vector2(960, 0), view));
		Assert.Equal(new Vector2(1, 1), CMapEdgeScroll.Direction(new Vector2(1919, 1079), view));
		// Past an edge - off the window, on a second screen - it scrolls on as at the edge.
		Assert.Equal(new Vector2(-1, 0), CMapEdgeScroll.Direction(new Vector2(-3, 540), view));
		Assert.Equal(new Vector2(-1, 0), CMapEdgeScroll.Direction(new Vector2(-1500, 540), view));
		Assert.Equal(new Vector2(0, 1), CMapEdgeScroll.Direction(new Vector2(960, 1100), view));
		Assert.Equal(new Vector2(1, -1), CMapEdgeScroll.Direction(new Vector2(2500, -40), view));
	}

	[Fact]
	public void ACountryEventsWindowIsPutAtTheLeftOrInTheMiddleAndAProvincesNever()
	{
		var country = CEventScope.Start(new OpenHOI3.Sim.Countries.CCountryTag("GER"));
		Assert.Null(CEventWindowLayout.PlacedX(country, EEventWindowPlace.AsFiled, 522, 1920));
		Assert.Equal(0f, CEventWindowLayout.PlacedX(country, EEventWindowPlace.Left, 522, 1920));
		Assert.Equal(699f, CEventWindowLayout.PlacedX(country, EEventWindowPlace.Centre, 522, 1920));

		var province = CEventScope.Start(new OpenHOI3.Sim.Countries.CCountryTag("GER"), 1928);
		Assert.Null(CEventWindowLayout.PlacedX(province, EEventWindowPlace.Left, 522, 1920));
	}

	[Fact]
	public void The_Daltonic_map_colours_are_off_until_chosen_switched_by_their_row_and_read_back()
	{
		Assert.False(CEnhancedSettings.Default.DaltonicMapColours);
		var options = new CEnhancedOptions();
		options.Refresh(CEnhancedSettings.Default);
		Assert.Equal(CEnhancedOptionsText.Off, CEnhancedOptionsText.ValueKey("daltonic", options));
		options.Step("daltonic", 1);
		Assert.Equal(CEnhancedOptionsText.On, CEnhancedOptionsText.ValueKey("daltonic", options));
		CEnhancedSettings applied = options.Apply(CEnhancedSettings.Default);
		Assert.True(applied.DaltonicMapColours);
		string text = CEnhancedSettingsFile.Write(applied);
		Assert.Contains("daltonic_map_colours = yes", text);
		var warnings = new List<string>();
		Assert.True(CEnhancedSettingsFile.Parse(text, "test", warnings.Add).DaltonicMapColours);
		Assert.Empty(warnings);
	}
}
