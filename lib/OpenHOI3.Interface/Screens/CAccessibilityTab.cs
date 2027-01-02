namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The names of the options' fifth tab (<c>docs/mechanics/gameoptions.md</c>, section 3, <i>Accessibility</i>), ours: what helps
/// somebody who sees or hears badly or cannot bear motion, in one place. A mod's interface files declare two windows, which the
/// engine makes as parts of the options: the tab's own, and one that holds its key. **Any row of ours may stand in it** - the
/// interface's scale, the density, the cursors, how things move, the original's map colours - and one that does is looked for
/// there first; each is one row wherever it stands. With none declared the options have the original's four tabs.
/// </summary>
public static class CAccessibilityTab
{
	/// <summary>The tab's window, shown in the place of the others'.</summary>
	public const string WindowName = "openhoi_accessibility_options";

	/// <summary>The window beside the original's four keys, and the key in it.</summary>
	public const string TabWindowName = "openhoi_accessibility_tab";

	public const string TabButton = "openhoi_settings_tab_accessibility";

	/// <summary>
	/// How fast the interface moves (<c>uilanguage.md</c>, section 14.2): a <c>scrollbarType</c>, off at its lower end and as the mod
	/// has it in its middle, in force as it is let go.
	/// </summary>
	public const string SpeedSlider = "openhoi_interface_speed_slider";

	/// <summary>Its heading, whose text is the file's own.</summary>
	public const string SpeedLabel = "openhoi_interface_speed_label";

	/// <summary>What the slider stands at, written by the screen: <c>125%</c>, or the word for off. A file may leave it out.</summary>
	public const string SpeedValue = "openhoi_interface_speed_value";

	/// <summary>The word for off, a key of the mod's localisation.</summary>
	public const string OffWord = "OPENHOI_OPT_OFF";

	/// <summary>The tab's fact, <c>yes</c> or <c>no</c>: whether the interface moves, which the sway's row goes by.</summary>
	public const string AnimationsFact = "animations";

	/// <summary>A speed as the slider's figure shows it, in whole hundredths; the word for off where nothing moves.</summary>
	public static string Speed(float speed, string off) => speed <= 0f ? off : $"{(int)System.MathF.Round(speed * 100f)}%";
}
