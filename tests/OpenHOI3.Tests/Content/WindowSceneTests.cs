using System.Collections.Generic;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Tests.Content;

/// <summary>A mod's windows drawn with Godot scenes: <c>docs/mechanics/frontendlook.md</c>, section 10.</summary>
public class WindowSceneTests
{
	[Fact]
	public void A_window_scene_names_its_window_and_scene()
	{
		var problems = new List<string>();
		var scenes = CWindowSceneReader.Parse(
			"window_scene = { window = \"mainmenu_panel\" scene = \"interface/openhoi/scenes/mainmenu.tscn\" }", problems.Add);
		Assert.Empty(problems);
		var (window, scene, _) = Assert.Single(scenes);
		Assert.Equal("mainmenu_panel", window);
		Assert.Equal("interface/openhoi/scenes/mainmenu.tscn", scene);
	}

	[Fact]
	public void A_scene_that_is_not_a_scene_file_or_names_no_window_is_left_out_and_reported()
	{
		var problems = new List<string>();
		var scenes = CWindowSceneReader.Parse(
			"window_scene = { window = \"a\" scene = \"interface/openhoi/a.gui\" }\n"
			+ "window_scene = { scene = \"interface/openhoi/b.tscn\" }\n"
			+ "colour = red", problems.Add);
		Assert.Empty(scenes);
		Assert.Equal(3, problems.Count);
	}

	[Fact]
	public void A_window_given_two_scenes_in_one_file_keeps_the_first()
	{
		var problems = new List<string>();
		var scenes = CWindowSceneReader.Parse(
			"window_scene = { window = \"a\" scene = \"one.tscn\" }\nwindow_scene = { window = \"A\" scene = \"two.tscn\" }", problems.Add);
		var (_, scene, _) = Assert.Single(scenes);
		Assert.Equal("one.tscn", scene);
		Assert.Single(problems);
	}
}
