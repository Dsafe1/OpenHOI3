namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The Game tab's box for compressed saves - <c>compress_saves</c> in <c>openhoi_settings.txt</c>, a save written as a
/// zip archive of its text (<c>docs/mechanics/savegame.md</c>, section 30). A mod's interface files declare it in the
/// window <see cref="CEnhancedOptionRows.WindowName"/>, beside the port's row, and it is shown in any game, a faithful
/// one too. Ticked is compressed, the default; Apply stores it and the next save goes by it. Element names are the
/// contract here as everywhere. <c>docs/mechanics/gameoptions.md</c>, section 3.
/// </summary>
public static class CCompressSavesRow
{
	/// <summary>The checkbox.</summary>
	public const string BoxName = "openhoi_compress_saves_checkbox";

	/// <summary>Its label, whose text is the file's own.</summary>
	public const string LabelName = "openhoi_compress_saves_label";

	/// <summary>
	/// The key of the tooltip on the box and its label: what compression gives and what it costs - a save about half
	/// the size, which the original cannot open, so a save meant for the original is written with the box unticked.
	/// The words are the mod's; a table without the key shows it as itself.
	/// </summary>
	public const string TipKey = "OPENHOI_OPT_COMPRESS_SAVES_TIP";
}
