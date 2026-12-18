using OpenHOI3.Content.Checksum;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The main menu's <c>version_label</c> and the lobby's <c>checksum</c>: the original writes its version name, then the
/// file checksum's four letters in brackets, and on the main menu alone, where a mod is played, four spaces, <c>Mod: </c>
/// and its localised name - the lobby's has no mod name (<c>docs/mechanics/checksum.md</c>, section 5;
/// <c>docs/mechanics/mods.md</c>, section 3). The main menu's has the engine's own version after our name, and our play
/// checksum after the letters.
/// </summary>
public static class CVersionText
{
	/// <summary>Ours in the name's place, the letters the original's for the same files.</summary>
	public const string Name = "OpenHOI3";

	/// <summary>The label for a checksum, or the name alone while there is none yet; and the mod's name where one is played.</summary>
	/// <param name="play">
	/// Our own play checksum as a player is shown it (<see cref="CPlayChecksum.Label"/>), which two machines have to share
	/// to play one game: after the original's letters, once it is worked out. *Ours.*
	/// </param>
	/// <param name="engine">
	/// The engine's version as its <c>engine.txt</c> names it, written after the name without the "openhoi3-" before it;
	/// empty or null for an engine run from its sources, which has none. *Ours.*
	/// </param>
	public static string Label(int? checksum, string? mod = null, string? play = null, string? engine = null)
	{
		string label = Version(engine) is { Length: > 0 } version ? $"{Name} {version}" : Name;
		if (checksum is { } figure)
		{
			label += $" ({CFileChecksum.Letters(figure)})";
		}
		if (play is { Length: > 0 })
		{
			label += " " + play;
		}
		return mod is { Length: > 0 } ? $"{label}    Mod: {mod}" : label;
	}

	/// <summary>An engine's version without the "openhoi3-" its file writes before it, which the name already says.</summary>
	public static string Version(string? engine)
	{
		string text = engine?.Trim() ?? "";
		return text.StartsWith("openhoi3-", System.StringComparison.OrdinalIgnoreCase) ? text["openhoi3-".Length..] : text;
	}
}
