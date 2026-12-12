using System;
using OpenHOI3.Sim.Settings;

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

	/// <summary>The three-way button's title, its tooltip and its three values (<c>docs/mechanics/wiki.md</c>, section 10).</summary>
	public const string WikiBehaviorKey = "OPENHOI_RULE_WIKI_BEHAVIOR";
	public const string WikiBehaviorTipKey = "OPENHOI_RULE_WIKI_BEHAVIOR_TIP";
	public const string WikiBehaviorNormalKey = "OPENHOI_RULE_WIKI_BEHAVIOR_NORMAL";
	public const string WikiBehaviorNoFogKey = "OPENHOI_RULE_WIKI_BEHAVIOR_NO_FOG";
	public const string WikiBehaviorDisabledKey = "OPENHOI_RULE_WIKI_BEHAVIOR_DISABLED";

	public const string Title = "Game rules";
	public const string Replay = "Record a replay";
	public const string WikiIntel = "Wiki fog of war";

	public const string WikiBehavior = "Wiki behavior";
	public const string WikiBehaviorNormal = "Normal";
	public const string WikiBehaviorNoFog = "No fog of war";
	public const string WikiBehaviorDisabled = "Disabled";

	public const string WikiBehaviorTip = "Normal: the game keeps its record and the Wiki is written from it; a foreign "
		+ "country's pages are as of the day your spies know it to. No fog of war: every page is live. Disabled: no record "
		+ "is kept, and the game has no Wiki.";

	/// <summary>A behaviour's word: its key's text, or the engine's where the mod's tables lack it.</summary>
	public static string WikiBehaviorValue(Func<string, string> localise, EWikiBehavior behaviour) => behaviour switch
	{
		EWikiBehavior.Normal => Text(localise, WikiBehaviorNormalKey, WikiBehaviorNormal),
		EWikiBehavior.NoFogOfWar => Text(localise, WikiBehaviorNoFogKey, WikiBehaviorNoFog),
		_ => Text(localise, WikiBehaviorDisabledKey, WikiBehaviorDisabled),
	};

	public const string WikiIntelTip = "Off, the Wiki shows the whole record. On, a foreign country's pages are as of the day "
		+ "your spies know it to - a year late with none, sooner the more they learn; your own side's are live.";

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
