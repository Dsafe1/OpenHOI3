using System;
using System.Collections.Generic;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Ui;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>A declared window that also has a scene or a <c>window_motion</c> (<c>docs/mechanics/uilanguage.md</c>, sections 6, 14 and 20.1).</summary>
public class UiOlderMeansTests
{
	[Fact]
	public void A_declared_window_with_a_scene_or_a_window_motion_is_reported_and_the_declaration_taken()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("window = { name = a column = { } }\nwindow = { name = \"p/b\" column = { } }\nwindow = { name = c column = { } }");
		var scenes = new CWindowScenes(new Dictionary<string, CWindowScene>(StringComparer.OrdinalIgnoreCase)
		{
			["a"] = new CWindowScene("a", "interface/openhoi/scenes/a.tscn", "a.tscn"),
			["p/b"] = new CWindowScene("p/b", "interface/openhoi/scenes/b.tscn", "b.tscn"),
		});
		var motions = new CWindowMotions(new Dictionary<string, CWindowMotionLook>(StringComparer.OrdinalIgnoreCase)
		{
			["c"] = new CWindowMotionLook { Window = "c" },
		});
		CUiOlderMeans.Check(set, scenes, motions, fixture.Problems.Add);
		fixture.Single("layer0.ui:1: window a has a scene in interface/openhoi/scenes.txt too; the declaration is taken");
		fixture.Single("layer0.ui:2: window p/b has a scene");
		fixture.Single("layer0.ui:3: window c has a window_motion too, which is not applied to a declared window");
	}
}
