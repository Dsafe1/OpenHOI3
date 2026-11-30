using System;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Replays;
using OpenHOI3.Interface.Screens;

/// <summary>
/// The recordings beside a folder of saves that no save leads to, which the client clears at its main menu
/// (docs/replay.md, section 10.1): listed with what they hold and what stays, and deleted only where <c>delete</c> is
/// given - so a player's folder can be looked at before a run of the client clears it.
/// </summary>
internal static class CReplayClearCheck
{
	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck replayclear <save folder> [delete]");
			return 2;
		}
		string saveFolder = Path.GetFullPath(args[1]);
		DateTime now = DateTime.UtcNow;
		var unused = CReplayClearing.Unused(saveFolder, now);
		long held = CReplayClearing.Held(saveFolder);
		long going = unused.Sum(recording => recording.Bytes);
		Console.WriteLine($"{saveFolder}: the recordings hold {CLobbyRulesText.Size(held)}; {unused.Count} no save leads to, "
			+ $"{CLobbyRulesText.Size(going)}; {CLobbyRulesText.Size(held - going)} stays");
		foreach ((string name, string[] files, long bytes) in unused)
		{
			Console.WriteLine($"  no save leads to {name}: {string.Join(", ", files.Select(Path.GetFileName))}, {CLobbyRulesText.Size(bytes)}");
		}
		if (args.Contains("delete"))
		{
			CReplayCleared cleared = CReplayClearing.Clear(saveFolder, now, Console.WriteLine);
			Console.WriteLine($"deleted {cleared.Recordings}, {CLobbyRulesText.Size(cleared.Bytes)}");
		}
		return 0;
	}
}
