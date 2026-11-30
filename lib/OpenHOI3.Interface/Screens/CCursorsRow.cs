namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The Video tab's row for the mouse cursors - the original's own or the system's arrow, <c>game_cursors</c> in
/// <c>openhoi_settings.txt</c> (<c>docs/mechanics/cursors.md</c>, section 4). A mod's interface files declare it in the
/// window <see cref="CUiScaleRow.WindowName"/>, beside the interface's scale, and it is shown in any game, a faithful
/// one too. Ticked is the original's cursors; Apply puts the choice in force at once. Element names are the contract
/// here as everywhere. <c>docs/mechanics/gameoptions.md</c>, section 3.
/// </summary>
public static class CCursorsRow
{
	/// <summary>The checkbox.</summary>
	public const string BoxName = "openhoi_cursors_checkbox";

	/// <summary>Its label, whose text is the file's own.</summary>
	public const string LabelName = "openhoi_cursors_label";
}
