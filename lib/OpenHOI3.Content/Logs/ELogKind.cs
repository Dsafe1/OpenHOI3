namespace OpenHOI3.Content.Logs;

/// <summary>What a line of the log is (<c>docs/mechanics/logs.md</c>, section 5), by how it was logged.</summary>
public enum ELogKind
{
	/// <summary>A plain line: a print of ours, of the engine's or of a script's.</summary>
	Info,

	/// <summary>About this program or this run - what is not built, a Lua error - or one the engine raised as a warning.</summary>
	Warning,

	/// <summary>An error, ours or the engine's.</summary>
	Error,

	/// <summary>A fault in the install's or the mods' own files, as the validation log lists it.</summary>
	Problem,

	/// <summary>
	/// A line a script sent of its own accord, through <c>OpenHOI3.Log</c>: a mod's debug output. Kept in memory only -
	/// neither log file is given it.
	/// </summary>
	Script,
}
