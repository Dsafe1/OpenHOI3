using System;
using System.Collections.Generic;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Content.Ui;

namespace OpenHOI3.Tests.Content.Ui;

/// <summary>A declared window that also has a <c>window_motion</c> (<c>docs/mechanics/uilanguage.md</c>, sections 6, 14 and 20.1).</summary>
public class UiOlderMeansTests
{
	[Fact]
	public void A_declared_window_with_a_window_motion_is_reported()
	{
		var fixture = new UiFixture();
		CUiSet set = fixture.Load("window = { name = a column = { } }\nwindow = { name = c column = { } }");
		var motions = new CWindowMotions(new Dictionary<string, CWindowMotionLook>(StringComparer.OrdinalIgnoreCase)
		{
			["c"] = new CWindowMotionLook { Window = "c" },
		});
		CUiOlderMeans.Check(set, motions, fixture.Problems.Add);
		fixture.Single("layer0.ui:2: window c has a window_motion too, which is not applied to a declared window");
	}
}
