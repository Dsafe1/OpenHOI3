using OpenHOI3.Content.Ui;
using OpenHOI3.Interface.Ui.Layout;

namespace OpenHOI3.Tests.Interface.Ui;

/// <summary>How small the canvas may be drawn (<c>docs/mechanics/uilanguage.md</c>, section 18).</summary>
public class UiCanvasTests
{
	[Theory]
	[InlineData(1920, 1080, 0.75, 1920, 1080)]
	[InlineData(2560, 1080, 0.75, 1920, 1080)]
	[InlineData(1440, 900, 0.75, 1920, 1080)]
	[InlineData(1024, 768, 0.75, 1365, 768)]
	[InlineData(1280, 540, 0.75, 1280, 720)]
	[InlineData(1024, 768, 0, 1920, 1080)]
	public void A_window_too_small_for_the_least_scale_has_a_smaller_base(int width, int height, double least, int baseWidth, int baseHeight)
	{
		Assert.Equal((baseWidth, baseHeight), CUiCanvasSize.Base(width, height, least));
		double stretch = System.Math.Min((double)width / baseWidth, (double)height / baseHeight);
		Assert.Equal(CUiCanvasSize.Stretch(width, height, least), stretch, 3);
	}

	[Fact]
	public void The_canvas_is_the_mods_to_say_and_nothing_where_it_does_not()
	{
		var files = new UiFiles("canvas = { least_scale = 0.75 }");
		Assert.Equal(0.75, files.Set.Canvas!.LeastScale);
		files.NoProblems();
		Assert.Null(CUiSet.None.Canvas);
	}
}
