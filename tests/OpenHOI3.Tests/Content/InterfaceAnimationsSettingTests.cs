using System.Collections.Generic;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Tests.Content;

/// <summary>Whether a mod's interface moves, <c>interface_animations</c> in <c>openhoi_settings.txt</c> (<c>docs/mechanics/uilanguage.md</c>, section 14.2).</summary>
public class InterfaceAnimationsSettingTests
{
	[Fact]
	public void It_moves_until_the_player_says_otherwise_and_the_file_keeps_that()
	{
		var problems = new List<string>();
		Assert.True(CEnhancedSettings.Default.InterfaceAnimations);
		Assert.True(CEnhancedSettingsFile.Parse("interface_sway = 0", "test", problems.Add).InterfaceAnimations);
		string text = CEnhancedSettingsFile.Write(CEnhancedSettings.Default with { InterfaceAnimations = false });
		Assert.Contains("interface_animations = no\n", text);
		Assert.False(CEnhancedSettingsFile.Parse(text, "test", problems.Add).InterfaceAnimations);
		Assert.Empty(problems);
	}

	/// <summary>The camera's sway likewise, a key of its own; an older file's lean says nothing of it.</summary>
	[Theory]
	[InlineData("", 0.1f, true)]
	[InlineData("camera_lean = no\n", 0.1f, false)]
	[InlineData("camera_lean = yes\ncamera_sway = 0\n", 0f, true)]
	[InlineData("camera_sway = 1\ncamera_lean = no\n", 1f, false)]
	[InlineData("camera_sway = 7\n", 1f, true)]
	public void The_cameras_sway_is_a_tenth_until_the_player_sets_it_and_the_lean_is_kept_beside_it(string file, float sway, bool lean)
	{
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(file, "test", _ => { });
		CEnhancedSettings again = CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(read), "test", _ => { });
		Assert.Equal((sway, lean), (read.CameraSway, read.CameraLean));
		Assert.Equal((sway, lean), (again.CameraSway, again.CameraLean));
	}

	/// <summary>The sway is a tenth where the player has set none, and what he has set where he has (gameoptions.md, section 3).</summary>
	[Theory]
	[InlineData("", 0.1f)]
	[InlineData("interface_animations = no\n", 0.1f)]
	[InlineData("interface_sway = 1\n", 1f)]
	[InlineData("interface_sway = 0\n", 0f)]
	[InlineData("interface_sway = 0.35\ninterface_animations = no\n", 0.35f)]
	public void The_sway_is_a_tenth_until_the_player_sets_it(string file, float sway)
	{
		CEnhancedSettings read = CEnhancedSettingsFile.Parse(file, "test", _ => { });
		Assert.Equal(sway, read.InterfaceSway);
		// Kept through a write, with the animations off too.
		Assert.Equal(sway, CEnhancedSettingsFile.Parse(CEnhancedSettingsFile.Write(read with { InterfaceAnimations = false }), "test", _ => { }).InterfaceSway);
	}
}
