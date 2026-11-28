using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Tests.Interface;

/// <summary>The game options window's rules, against <c>docs/mechanics/gameoptions.md</c>.</summary>
public class GameOptionsTests
{
	private static readonly CDisplayMode[] Modes =
	{
		new(1024, 768, new[] { 60, 75 }),
		new(1920, 1080, new[] { 144, 60, 120 }),
	};

	private static readonly CGameOptionsSliders Sliders = new(50f, 100f, 100f, 100f, 50f, 50f, false);

	private static CUserSettings Settings => CUserSettings.Default with { Width = 1920, Height = 1080, RefreshRate = 60 };

	[Fact]
	public void The_autosave_frequency_wraps_both_ways_and_is_read_once()
	{
		var options = new CGameOptions(Modes, CUserSettings.Default with { Autosave = "FIVE_YEAR" });

		options.StepAutosave(1);
		Assert.Equal("NEVER", options.AutosaveKey);
		options.StepAutosave(-1);
		options.StepAutosave(-1);
		Assert.Equal("YEARLY", options.AutosaveKey);
		options.Refresh(Settings, 1920, 1080);                         // the opening leaves it be
		Assert.Equal("YEARLY", options.AutosaveKey);
	}

	[Fact]
	public void The_rate_is_looked_for_among_the_first_modes_rates_as_the_original_does()
	{
		var options = new CGameOptions(Modes, Settings);

		options.Refresh(Settings, 1920, 1080);

		Assert.Equal(1, options.Mode);
		// 60 is the first mode's first rate, so index 0 - which in the second mode's list is 144.
		Assert.Equal("1920x1080", options.ModeText());
		Assert.Equal("144 Hz", options.RateText());
	}

	[Fact]
	public void A_changed_resolution_asks_a_restart_and_brackets_it_and_the_rate_starts_again()
	{
		var options = new CGameOptions(Modes, Settings);
		options.Refresh(Settings, 1920, 1080);
		options.StepMode(1);                                           // wraps to the first

		(CUserSettings stored, bool restart) = options.Apply(Settings, Sliders, 1920, 1080, 60);

		Assert.True(restart);
		Assert.Equal((1024, 768, 60), (stored.Width, stored.Height, stored.RefreshRate));
		Assert.Equal("1024x768 (1024x768)", options.ModeText());
	}

	[Fact]
	public void The_window_mode_goes_round_its_three_in_our_words_or_a_mods_and_asks_no_restart()
	{
		var options = new CGameOptions(Modes, Settings);
		options.Refresh(Settings, 1920, 1080);
		string Missing(string key) => key;                             // the original's tables have none of the keys
		options.WindowMode = EWindowMode.Windowed;

		Assert.Equal("Window Mode", CGameOptions.WindowModeLabel(Missing));
		Assert.Equal("Windowed", options.WindowModeText(Missing));
		options.StepWindowMode(1);
		Assert.Equal("Borderless Window", options.WindowModeText(Missing));
		options.StepWindowMode(1);                                     // round to the first
		Assert.Equal("Fullscreen", options.WindowModeText(Missing));
		options.StepWindowMode(-1);
		Assert.Equal(EWindowMode.Borderless, options.WindowMode);
		Assert.Equal("Randlos", options.WindowModeText(key => key == "OPENHOI_WINDOW_MODE_BORDERLESS" ? "Randlos" : key));

		// The samples are no row's any more: Apply leaves them as the settings have them, and asks no restart for a mode.
		(CUserSettings stored, bool restart) = options.Apply(Settings with { MultiSampling = 4 }, Sliders, 1920, 1080, 144);
		Assert.False(restart);
		Assert.Equal(4, stored.MultiSampling);
	}

	[Fact]
	public void Apply_stores_the_choices_the_distance_five_times_its_slider_and_the_least_speeds()
	{
		var options = new CGameOptions(Modes, Settings);
		options.Refresh(Settings, 1920, 1080);
		options.CounterDistanceMoved(CGameOptions.CounterDistanceSlider(500f));
		options.Trees = false;
		options.AdvancedWater = false;

		(CUserSettings stored, bool restart) = options.Apply(Settings,
			Sliders with { ScrollSpeed = 3f, ZoomSpeed = 0f, LegacyCameraTicked = true, Gamma = 120f }, 1920, 1080, 144);

		Assert.False(restart);                                         // the rate shown, 144, is the running one
		Assert.Equal(500f, stored.CounterDistance);
		Assert.False(stored.RenderTrees);
		Assert.True(stored.SimpleWater);
		Assert.Equal((5f, 1f), (stored.ScrollSpeed, stored.ZoomSpeed));
		Assert.True(stored.UseLegacyCamera);
		Assert.Equal(144, stored.RefreshRate);
		Assert.Equal(1.9f, CGameOptions.Brightness(stored.Gamma));
		Assert.Equal(0.1f, CGameOptions.Brightness(4f));
	}

	[Fact]
	public void The_interface_scale_is_held_to_its_range_and_steps_and_written_in_hundredths()
	{
		var options = new CGameOptions(Modes, Settings);
		options.Refresh(Settings, 1920, 1080);

		Assert.Equal(1f, options.UiScale);                            // with nothing chosen: the canvas as it is
		options.UiScaleMoved(0.83f);
		Assert.Equal(0.85f, options.UiScale, 4);                       // to the nearest twentieth
		Assert.Equal("85%", CUiScale.Value(options.UiScale));
		Assert.Equal(850L, CUiScale.Fixed(options.UiScale).Raw);       // a slider's thousandths
		options.UiScaleMoved(0.1f);
		Assert.Equal(0.5f, options.UiScale);
		options.UiScaleMoved(7f);
		Assert.Equal(1.5f, options.UiScale);
		Assert.Equal("150%", CUiScale.Value(options.UiScale));
		Assert.Equal(1f, CUiScale.Held(float.NaN));

		// It is not the settings' to store, and the counters' setting, whose box is greyed or put away, is left as the file has it.
		(CUserSettings stored, bool restart) = options.Apply(Settings with { AlwaysCounters = false }, Sliders, 1920, 1080, 144);
		Assert.False(restart);
		Assert.False(stored.AlwaysCounters);
	}
}
