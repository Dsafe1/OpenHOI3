using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Whether the options find the rows of what moves on a mod's Accessibility tab (<c>docs/mechanics/gameoptions.md</c>, section 3): found
/// wrongly, every one of them stands there and neither shows nor keeps what the player has set.
/// </summary>
public class MotionRowTests
{
	private static CGuiWindowType Tab(string child) => CGuiTypes.Parse($$"""
		guiTypes = {
			windowType = {
				name = "{{CAccessibilityTab.WindowName}}"
				position = { x=0 y=0 }
				size = { x=100 y=100 }
				{{child}}
			}
		}
		""", _ => { }).FindWindow(CAccessibilityTab.WindowName)!;

	private static string Slider(string name) => $$"""scrollbarType = { name = "{{name}}" size = { x=240 y=16 } position = { x=0 y=0 } maxValue = 1 minValue = 0 stepSize = 0.05 startValue = 1 horizontal = 1 }""";

	private static string Box(string name) => $$"""checkboxType = { name = "{{name}}" position = { x=0 y=0 } quadTextureSprite = "GFX_box" }""";

	[Theory]
	[InlineData(CMotionRow.SwaySlider)]
	[InlineData(CMotionRow.CameraSwaySlider)]
	public void A_tab_with_a_slider_of_them_alone_has_the_rows(string slider) => Assert.True(CMotionRow.StandsIn(Tab(Slider(slider))));

	[Theory]
	[InlineData(CMotionRow.UnitsBox)]
	[InlineData(CMotionRow.BattlesBox)]
	[InlineData(CMotionRow.AlliesBox)]
	public void And_so_has_one_with_a_box_of_them_alone(string box) => Assert.True(CMotionRow.StandsIn(Tab(Box(box))));

	[Fact]
	public void A_tab_with_none_of_them_leaves_them_where_they_were() =>
		Assert.False(CMotionRow.StandsIn(Tab(Box("openhoi_cursors_checkbox") + Slider("openhoi_ui_scale_slider"))));
}
