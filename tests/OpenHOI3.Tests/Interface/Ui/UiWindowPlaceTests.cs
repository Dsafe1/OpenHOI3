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
		// an odd height: not halfway between two pixels, where the end of its motion would say which
		Assert.Equal(new CUiRect(760, 305, 400, 471),
			CUiWindowPlace.Rect(files.Set.Windows["card"].Props.Get("place")!.Block, look, Engine, host, (10, 471)));
	}

	[Fact]
	public void A_window_brought_up_beside_a_row_stands_by_it_as_high_as_it_is_and_is_kept_on_the_screen()
	{
		var files = new UiFiles("""
			theme = { name = "t" }
			window = { name = "panel" known_as = "unit_panel" move = { time = 0.2 ease = out_cubic } place = { left = host.left top = 104 width = 494 }
				list = { name = "list" scroll = glide pin = "sup_subunits" rail = { thumb = t width = 5 } } }
			window = { name = "choices" place = { left = "window:unit_panel.right + 10" top = "beside.top - 2" width = 256 keep = { 104 8 8 0 } } label = { text = "x" } }
			style = { name = "t" }
			""");
		files.NoProblems();
		var anchors = new Anchors
		{
			["screen"] = new CUiRect(0, 0, 1920, 1080), ["window:unit_panel"] = new CUiRect(0, 104, 494, 800), ["beside"] = new CUiRect(34, 700, 460, 60),
		};
		Assert.Equal(new CUiRect(504, 698, 256, 300),
			CUiWindowPlace.Rect(files.Set.Windows["choices"].Props.Get("place")!.Block, files.Look(), anchors, default, (10, 300)));
		Assert.Equal(1072, CUiWindowPlace.Rect(files.Set.Windows["choices"].Props.Get("place")!.Block, files.Look(), anchors, default, (10, 500)).Bottom);
	}
}
