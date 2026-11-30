using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Tests.Interface;

/// <summary>The settings' <c>adapter</c> as a screen, as <c>docs/mechanics/settings.md</c>, section 1, has it.</summary>
public class AdapterScreenTests
{
	[Fact]
	public void The_first_adapter_is_the_primary_screen_and_the_others_follow_in_order()
	{
		// Three screens, the primary the engine's second.
		Assert.Equal(1, CAdapterScreen.Screen(0, screens: 3, primary: 1, out bool invalid));
		Assert.False(invalid);
		Assert.Equal(0, CAdapterScreen.Screen(1, screens: 3, primary: 1, out _));
		Assert.Equal(2, CAdapterScreen.Screen(2, screens: 3, primary: 1, out _));
	}

	[Fact]
	public void An_adapter_the_screens_do_not_reach_is_the_first_and_said_so()
	{
		Assert.Equal(0, CAdapterScreen.Screen(2, screens: 2, primary: 0, out bool invalid));
		Assert.True(invalid);
		Assert.Equal(0, CAdapterScreen.Screen(-1, screens: 2, primary: 0, out invalid));
		Assert.True(invalid);
		Assert.Equal("Error in settings.txt. \"adapter\" has an invalid value. Setting it to 0.", CAdapterScreen.Invalid);
	}
}
