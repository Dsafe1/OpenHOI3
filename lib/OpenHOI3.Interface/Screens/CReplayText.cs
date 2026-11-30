using System;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What is said of a game's replay (<c>docs/replay.md</c>, section 11): the lobby's button that plays back the game a
/// loaded save came of, with its tooltips, the line over the loading screen where a playback loads a save as the player
/// did, and the notice at its end. The keys a mod gives texts for, and the words in their place where its tables have
/// none.
/// </summary>
public static class CReplayText
{
	public const string WatchKey = "OPENHOI_WATCH_REPLAY";
	public const string WatchTipKey = "OPENHOI_WATCH_REPLAY_TIP";
	public const string OtherEngineKey = "OPENHOI_WATCH_REPLAY_OTHER_ENGINE";
	public const string OtherFilesKey = "OPENHOI_WATCH_REPLAY_OTHER_FILES";
	public const string DifferingKey = "OPENHOI_WATCH_REPLAY_DIFFERING";
	public const string LoadingKey = "OPENHOI_REPLAY_LOADING";
	public const string EndedKey = "OPENHOI_REPLAY_ENDED";

	public const string Watch = "Watch replay";

	public const string WatchTip = "Plays back the game that led to this save, from its start, through every save and "
		+ "load made on the way. You look on: nothing you press changes the game. Choose a country on the map first to look "
		+ "on through it. It is made of $COUNT$ recordings.";

	public const string OtherEngine = "This save's game was recorded with another engine or other rules ($MADE$) than "
		+ "this one ($NOW$). It may not play back as it was played: where the game goes another way the replay stops.";

	public const string OtherFiles = "This save's game was recorded with other game files ($MADE$) than yours ($NOW$). It "
		+ "may not play back as it was played: where the game goes another way the replay stops.";

	public const string Differing = "Files not as they were recorded ($COUNT$):";

	/// <summary>How many of the files that differ the tooltip names.</summary>
	public const int NamedFiles = 8;

	public const string Loading = "Replay: the game was saved and loaded here...";
	public const string Ended = "The replay has ended";

	public const string ExportKey = "OPENHOI_EXPORT_REPLAY";
	public const string ExportTipKey = "OPENHOI_EXPORT_REPLAY_TIP";
	public const string ExportedKey = "OPENHOI_EXPORT_REPLAY_DONE";
	public const string ImportKey = "OPENHOI_IMPORT_REPLAY";
	public const string ImportTipKey = "OPENHOI_IMPORT_REPLAY_TIP";
	public const string ImportedKey = "OPENHOI_IMPORT_REPLAY_DONE";
	public const string ImportFailedKey = "OPENHOI_IMPORT_REPLAY_FAILED";
	public const string NothingKey = "OPENHOI_REPLAY_NOTHING";

	public const string Export = "Export replay";
	public const string ExportTip = "Writes this save and its replay as one file into $FOLDER$, to give to somebody else.";
	public const string Exported = "Replay exported: $FILE$";
	public const string Import = "Import replay";
	public const string ImportTip = "Takes in the replay files waiting in $FOLDER$ ($COUNT$): each one's save is put among "
		+ "your saved games, where it can be loaded and watched.";
	public const string Imported = "Replay imported: $FILE$ is among the saved games";
	public const string ImportFailed = "$FILE$ is no replay file and was left where it is";
	public const string Nothing = "Load a saved game that was recorded to use this.";

	public const string PartedKey = "OPENHOI_REPLAY_PARTED";
	public const string Parted = "The replay no longer fits this engine and stops here";

	/// <summary>A key's text, or the words given where no table has the key.</summary>
	public static string Text(Func<string, string> localise, string key, string words)
	{
		string text = localise(key);
		return text.Length == 0 || text == key ? words : text;
	}

	/// <summary>
	/// The button's warning where the recordings were made with other game files than this machine's (section 17): the
	/// two play checksums as a player is shown them, and where the replay brought its list, the files that differ - the
	/// first <see cref="NamedFiles"/>, a line each.
	/// </summary>
	public static string OtherFilesTooltip(Func<string, string> localise, string madeLabel, string nowLabel,
		System.Collections.Generic.IReadOnlyList<string>? differing)
	{
		string text = Text(localise, OtherFilesKey, OtherFiles).Replace("$MADE$", madeLabel).Replace("$NOW$", nowLabel);
		if (differing is not { Count: > 0 })
		{
			return text;
		}
		var lines = new System.Text.StringBuilder(text);
		lines.Append('\n').Append(Text(localise, DifferingKey, Differing)
			.Replace("$COUNT$", differing.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
		for (int i = 0; i < Math.Min(NamedFiles, differing.Count); i++)
		{
			lines.Append("\n - ").Append(differing[i]);
		}
		if (differing.Count > NamedFiles)
		{
			lines.Append("\n - ...");
		}
		return lines.ToString();
	}

	/// <summary>The button's tooltip: what it does where the recording fits this engine, and the warning where it was made with another.</summary>
	public static string Tooltip(Func<string, string> localise, int recordings, string? otherMade, string madeNow)
	{
		return otherMade is null
			? Text(localise, WatchTipKey, WatchTip).Replace("$COUNT$", recordings.ToString(System.Globalization.CultureInfo.InvariantCulture))
			: Text(localise, OtherEngineKey, OtherEngine).Replace("$MADE$", otherMade).Replace("$NOW$", madeNow);
	}
}
