using System;
using System.IO;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Headless;

/// <summary>
/// Reads <c>common/openhoi_headless.txt</c>, the file of ours by which a mod names the country a headless game - nobody
/// at the keyboard - is played as: the country the AI plays in a person's place, so that what the mod sets up by a
/// person's decision is set up (<c>docs/mechanics/headless.md</c>, section 6). A file of its own and not a key of
/// <c>common/openhoi_enhanced.txt</c>, whose being there makes every game an enhanced one: a mod played faithfully names
/// its stand-in too. The original never parses a file under <c>common/</c> it does not ask for by name. What it may say:
/// <code>
/// player = OMG
/// </code>
/// Anything else is reported. Only the savegame tool's headless games read it; the client never does.
/// </summary>
public static class CHeadlessFile
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "common/openhoi_headless.txt";

	/// <summary>The key naming the country.</summary>
	public const string PlayerKey = "player";

	/// <summary>The country the folders' file names, or null where no layer has the file or it names none.</summary>
	public static CCountryTag? Player(CDirectorySettings directories, Action<string>? warn = null)
	{
		string path = directories.Resolve(FileName);
		return File.Exists(path) ? Parse(ClausewitzParser.ParseFile(path), path, warn ?? CDiagnostics.Warn) : null;
	}

	/// <summary>The country a file's text names.</summary>
	public static CCountryTag? Parse(string text, string source, Action<string> warn)
	{
		return Parse(ClausewitzParser.Parse(text, source), source, warn);
	}

	private static CCountryTag? Parse(ClausewitzNode root, string source, Action<string> warn)
	{
		CCountryTag? player = null;
		foreach (ClausewitzNode entry in root.Children)
		{
			if (entry.Key != PlayerKey || entry.IsBlock)
			{
				warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Key ?? entry.Value}' is not a key of {FileName}; ignored"));
				continue;
			}
			if (CCountryTag.TryParse(entry.Value, out CCountryTag tag))
			{
				player = tag;
			}
			else
			{
				warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Value}' is not a country's tag; ignored"));
			}
		}
		return player;
	}
}
