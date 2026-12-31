using OpenHOI3.Content.Gui;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The names of the Controls tab's rows for how the interface and the camera move (<c>docs/mechanics/gameoptions.md</c>,
/// section 3): one window, <see cref="WindowName"/>, which a mod's interface files declare and the engine makes as a part
/// of <c>menu_settings_CONTROLS</c>, its positions measured from that tab's corner. A slider for how much a mod's interface
/// sways and leans with the map's camera, one for how much the camera itself sways, a box for whether the
/// unit counters travel, one for whether the right button drags the map, one for whether the battles show on the map and one for whether the allies' do. With no window declared none is shown and all stay as the settings file has them. Element names are the contract.
/// </summary>
public static class CMotionRow
{
	/// <summary>The window that holds the rows, placed in the Controls tab by its own position.</summary>
	public const string WindowName = "openhoi_controls_options";

	/// <summary>The sway's slider, a <c>scrollbarType</c>, from none to the whole of a mod's motion.</summary>
	public const string SwaySlider = "openhoi_interface_sway_slider";

	/// <summary>The sway's heading, whose text is the file's own.</summary>
	public const string SwayLabel = "openhoi_interface_sway_label";

	/// <summary>What the sway's slider stands at, written by the screen: <c>75%</c>. A file may leave it out.</summary>
	public const string SwayValue = "openhoi_interface_sway_value";

	/// <summary>The camera's sway: a <c>scrollbarType</c>, from none to the whole of what the mod's map look gives (<c>mapdraw.md</c>, section 9).</summary>
	public const string CameraSwaySlider = "openhoi_camera_sway_slider";

	/// <summary>The camera's sway's heading, whose text is the file's own.</summary>
	public const string CameraSwayLabel = "openhoi_camera_sway_label";

	/// <summary>What the camera's sway's slider stands at, written by the screen. A file may leave it out.</summary>
	public const string CameraSwayValue = "openhoi_camera_sway_value";

	/// <summary>The counters' motion: a box, ticked where the unit counters travel on the map (<c>mapunits.md</c>, section 13).</summary>
	public const string UnitsBox = "openhoi_unit_motion_checkbox";

	/// <summary>The battles' effects: a box, ticked where the battles show on the map as fire, smoke and aircraft (<c>mapbattles.md</c>).</summary>
	public const string BattlesBox = "openhoi_battle_effects_checkbox";

	/// <summary>The allies' battles: a box, ticked where they show on the map too, their markers and their effects (<c>combatview.md</c>, section 8).</summary>
	public const string AlliesBox = "openhoi_allied_battles_checkbox";

	/// <summary>The map dragged by the right button: a box, ticked where it is (<c>map.md</c>, section 8). Without it declared the button only gives orders.</summary>
	public const string RightDragBox = "openhoi_right_drag_checkbox";

	/// <summary>Whether a mod declares the box for the right button's drag, on either of the tabs it may stand in.</summary>
	public static bool DeclaresRightDrag(System.Func<string, CGuiWindowType?> window) =>
		window(CAccessibilityTab.WindowName)?.Find<CGuiButtonType>(RightDragBox) is not null || window(WindowName)?.Find<CGuiButtonType>(RightDragBox) is not null;

	/// <summary>
	/// Whether a mod has the rows in this window, the Accessibility tab's: any one of them, each of the kind it is - a slider is
	/// no box, and is not found as one.
	/// </summary>
	public static bool StandsIn(CGuiWindowType window) =>
		window.Find<CGuiScrollbarType>(SwaySlider) is not null || window.Find<CGuiScrollbarType>(CameraSwaySlider) is not null
		|| window.Find<CGuiButtonType>(UnitsBox) is not null || window.Find<CGuiButtonType>(BattlesBox) is not null || window.Find<CGuiButtonType>(AlliesBox) is not null
		|| window.Find<CGuiButtonType>(RightDragBox) is not null;

	/// <summary>A sway's figure as its slider shows it, in whole hundredths: <c>75%</c>.</summary>
	public static string Value(float sway) => $"{(int)System.MathF.Round(System.Math.Clamp(sway, 0f, 1f) * 100f)}%";
}
