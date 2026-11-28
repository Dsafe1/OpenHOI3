namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The names of the Video tab's row for the interface's scale (<see cref="CUiScale"/>), which a mod's interface files
/// declare as they declare every element - the user's word, 2026-11-28: "please make a mod declare it. If it doesnt
/// get declared simply show the old counter setting": one window, <see cref="WindowName"/>, which the engine makes as
/// a part of <c>menu_settings_VIDEO</c>, so that its positions are measured from that tab's corner. With it the
/// original's counters box and its label are put away and the row stands for them; with no file declaring it the box
/// stays, greyed, saying why (<see cref="CountersNotSupported"/>). Element names are the contract here as everywhere:
/// a mod may lay them out as it likes and may not rename them. <c>docs/mechanics/gameoptions.md</c>, section 3.
/// </summary>
public static class CUiScaleRow
{
	/// <summary>The window that holds the row, placed in the Video tab by its own position.</summary>
	public const string WindowName = "openhoi_video_options";

	/// <summary>The slider, a <c>scrollbarType</c>; its range is the scale's whatever the file gives it.</summary>
	public const string SliderName = "openhoi_ui_scale_slider";

	/// <summary>The row's heading, whose text is the file's own.</summary>
	public const string LabelName = "openhoi_ui_scale_label";

	/// <summary>What the slider stands at, written by the screen: <c>85%</c>. A file may leave it out.</summary>
	public const string ValueName = "openhoi_ui_scale_value";

	/// <summary>The original's box and its label, which the row takes the place of.</summary>
	public const string CountersBox = "counters_checkbox";

	public const string CountersLabel = "counters_label";

	/// <summary>
	/// The tooltip of the counters box where it stays, greyed and ticked - ours, the original having no such text:
	/// the map always shows counters (<c>docs/compatibility.md</c>, entry 12).
	/// </summary>
	public const string CountersNotSupported =
		"Unit sprites are not supported: OpenHOI3 always shows units as counters.";
}
