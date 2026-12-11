using System;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the lobby's window of rules says of an enhanced game's host's rule on other files (<c>docs/multiplayer.md</c>,
/// section 15): the keys a mod gives texts for, and the words in their place where its tables have none.
/// </summary>
public static class CLobbyRulesText
{
	public const string TitleKey = "OPENHOI_RULES_TITLE";
	public const string OtherFilesKey = "OPENHOI_RULE_OTHER_FILES";
	public const string OtherFilesTipKey = "OPENHOI_RULE_OTHER_FILES_TIP";

	public const string ReplayKey = "OPENHOI_RULE_RECORD_REPLAY";
	public const string ReplayTipKey = "OPENHOI_RULE_RECORD_REPLAY_TIP";

	public const string WikiIntelKey = "OPENHOI_RULE_WIKI_INTEL";
	public const string WikiIntelTipKey = "OPENHOI_RULE_WIKI_INTEL_TIP";
	public const string WikiIntelOpenKey = "OPENHOI_WIKI_INTEL_OPEN";
	public const string WikiIntelFowKey = "OPENHOI_WIKI_INTEL_FOW";
	public const string WikiIntelDiscoveryKey = "OPENHOI_WIKI_INTEL_DISCOVERY";

	public const string Title = "Game rules";
	public const string Replay = "Record a replay";
	public const string WikiIntel = "Wiki intelligence";
	public const string WikiIntelOpen = "Open";
	public const string WikiIntelFow = "Fog of War";
	public const string WikiIntelDiscovery = "Discovery";

	public const string WikiIntelTip = "Controls what the Wiki shows of foreign countries and units: Open shows the whole record, "
		+ "Fog of War shows only your side and what you see now, and Discovery reveals foreign history over time and through espionage.";

	/// <summary>The name of a <see cref="OpenHOI3.Sim.Settings.EWikiIntelRule"/> mode, localised where a table has its key.</summary>
	public static string WikiIntelMode(Func<string, string> localise, OpenHOI3.Sim.Settings.EWikiIntelRule rule) => rule switch
	{
		OpenHOI3.Sim.Settings.EWikiIntelRule.FogOfWar => Text(localise, WikiIntelFowKey, WikiIntelFow),
		OpenHOI3.Sim.Settings.EWikiIntelRule.Discovery => Text(localise, WikiIntelDiscoveryKey, WikiIntelDiscovery),
		_ => Text(localise, WikiIntelOpenKey, WikiIntelOpen),
	};

	public const string ReplayTip = "Records the game beside its saves, so that it can be played back from its start "
		+ "to any of its saves.\nA recorded game is saved and loaded once as it begins, and loaded twice when a save "
		+ "is played on. A recording plays back only on the engine and the files it was made with.\nThe recordings kept "
		+ "hold $SIZE$; one no save leads to any more is deleted at the main menu.";

	/// <summary>What the rule's tooltip has said in place of the bytes the recordings hold (<c>docs/replay.md</c>, section 10.1).</summary>
	public const string SizeToken = "$SIZE$";

	/// <summary>The rule's tooltip with the bytes the recordings hold said in place of <see cref="SizeToken"/>.</summary>
	public static string ReplayTipHolding(string tip, long bytes) => tip.Replace(SizeToken, Size(bytes));

	/// <summary>
	/// A number of bytes as a player reads it: whole kilobytes, rounded up, under a megabyte - <c>560 KB</c> - and
	/// megabytes with one place above it, <c>48.3 MB</c>; a kilobyte being 1024 bytes and a megabyte 1024 of those.
	/// </summary>
	public static string Size(long bytes)
	{
		const long Kilobyte = 1024;
		const long Megabyte = Kilobyte * Kilobyte;
		if (bytes < Megabyte)
		{
			return ((bytes + Kilobyte - 1) / Kilobyte).ToString(System.Globalization.CultureInfo.InvariantCulture) + " KB";
		}
		return (bytes / (double)Megabyte).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB";
	}
	public const string OtherFiles = "Allow other files";

	public const string OtherFilesTip = "Lets a player in whose game files are not the host's, as long as the engine, "
		+ "the rules and the original checksum are the same.\nThe player is shown which files differ. Where they change "
		+ "how the game goes, the machines part and the game is sent again each midnight.";

	/// <summary>A key's text, or the words given where no table has the key.</summary>
	public static string Text(Func<string, string> localise, string key, string words)
	{
		string text = localise(key);
		return text.Length == 0 || text == key ? words : text;
	}
}
