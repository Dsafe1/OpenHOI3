using OpenHOI3.Content.Settings;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Tests.Interface;

/// <summary>What the settings' size and fullScreen make of the window, against <c>docs/mechanics/gameoptions.md</c>, section 3.</summary>
public class ScreenResolutionTests
{
	[Theory]
	[InlineData(true, EWindowMode.Fullscreen)]
	[InlineData(false, EWindowMode.Windowed)]
	public void With_no_mode_chosen_the_settings_fullScreen_says_as_the_original_starts(bool fullScreen, EWindowMode expected)
	{
		Assert.Equal(expected, CScreenResolution.StartMode(null, fullScreen));
	}

	[Theory]
	[InlineData(EWindowMode.Borderless, false)]
	[InlineData(EWindowMode.Windowed, true)]
	[InlineData(EWindowMode.Fullscreen, false)]
	public void A_mode_chosen_on_the_Video_tab_comes_before_fullScreen(EWindowMode chosen, bool fullScreen)
	{
		Assert.Equal(chosen, CScreenResolution.StartMode(chosen, fullScreen));
	}

	[Fact]
	public void In_a_window_the_map_is_drawn_at_the_windows_own_size()
	{
		Assert.Equal(1f, CScreenResolution.MapScale(EWindowMode.Windowed, 900, 1440));
	}

	[Theory]
	[InlineData(EWindowMode.Fullscreen, 900, 1440, 0.625f)]
	[InlineData(EWindowMode.Borderless, 1080, 1080, 1f)]
	[InlineData(EWindowMode.Borderless, 2160, 1080, 2f)]
	public void In_a_full_screen_the_map_is_drawn_at_the_settings_height_over_the_screens(EWindowMode mode, int height,
		int screen, float expected)
	{
		Assert.Equal(expected, CScreenResolution.MapScale(mode, height, screen), 4);
	}

	[Theory]
	[InlineData(768, 4320, 0.25f)]                 // a small size on a large screen, held to the engine's least
	[InlineData(4320, 1080, 2f)]                   // a size four times the screen's, held to twice
	[InlineData(1080, 0, 1f)]                      // no window yet
	public void The_map_scale_is_held_to_the_engines_bounds(int height, int screen, float expected)
	{
		Assert.Equal(expected, CScreenResolution.MapScale(EWindowMode.Fullscreen, height, screen), 4);
	}
}
