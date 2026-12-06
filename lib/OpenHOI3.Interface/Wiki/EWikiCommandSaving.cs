namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How a URL command saves what it names (<see cref="CWikiCommands.Saving"/>), by where it came from and what the system
/// can ask: the same answer runs it and words its link's preview.
/// </summary>
public enum EWikiCommandSaving
{
	/// <summary>The system's save dialog asks the player where, then the file is written there.</summary>
	Asks,

	/// <summary>No save dialog here: the player's own command saves at once into the Wiki's folder, <c>openhoi_wiki/</c>.</summary>
	Folder,

	/// <summary>A war's squares, copied to the clipboard with no dialog: the player's own command alone.</summary>
	Clipboard,

	/// <summary>
	/// A mod's command - one its Lua handed over, or a link in its text - that nothing could ask the player about: nothing
	/// is written, nothing copied, no video begun, and the bar says why.
	/// </summary>
	Refused,
}
