using System.Collections.Generic;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>Where a declared window stands, from its place's anchors and expressions, or its host (sections 11.2 and 11.3).</summary>
public class UiWindowPlaceTests
{
	private sealed class Anchors : Dictionary<string, CUiRect>, IUiAnchors
	{
		public bool TryGet(string rectangle, out CUiRect rect) => TryGetValue(rectangle, out rect);
	}

	private static readonly Anchors Engine = new()
	{
		["screen"] = new CUiRect(0, 0, 1920, 1080),
		["minimap"] = new CUiRect(1600, 800, 320, 280),
		["host"] = new CUiRect(100, 60, 500, 500),
	};

	[Fact]
	public void A_place_between_anchors_stretches_the_window_and_an_axis_it_does_not_say_is_its_hosts_place_and_its_own_size()
	{
		var files = new UiFiles("""
			theme = { name = "t" tokens = { size = { edge = 16 } } }
			window = { name = "w" place = { left = "screen.left - @size.edge" right = "minimap.left" top = host.top bottom = "screen.bottom + @size.edge" }
				label = { text = "x" } }
			window = { name = "card" place = { centre = yes width = 400 } label = { text = "x" } }
			window = { name = "plain" label = { text = "x" } }
			""");
		files.NoProblems();
		CUiLook look = files.Look();
		var host = new CUiRect(100, 60, 500, 500);
		Assert.Equal(new CUiRect(-16, 60, 1616, 1036),
			CUiWindowPlace.Rect(files.Set.Windows["w"].Props.Get("place")!.Block, look, Engine, host, (10, 10)));
		Assert.Equal(new CUiRect(760, 390, 400, 300),
			CUiWindowPlace.Rect(files.Set.Windows["card"].Props.Get("place")!.Block, look, Engine, host, (10, 300)));
		Assert.Equal(new CUiRect(100, 60, 240, 120), CUiWindowPlace.Rect(null, look, Engine, host, (240, 120)));
	}
}
