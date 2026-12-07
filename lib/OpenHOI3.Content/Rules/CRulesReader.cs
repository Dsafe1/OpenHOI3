using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Content.Rules;

/// <summary>
/// Reads <c>common/openhoi_enhanced.txt</c>, the file of ours by which a mod's data turns the enhanced mode on
/// (<c>docs/enhanced.md</c>, <i>The shape</i>). The file being there, in any layer, makes a game an enhanced one; with
/// none a game is the faithful one. The original never parses a file under <c>common/</c> it does not ask for by name,
/// so a mod made for both engines may hold it. What it may say:
/// <code>
/// without = { minister_tech_decay }
/// lua_encoding = "game"
/// </code>
/// <c>without</c>, the fixes the game does not want, by their names (<see cref="CFixes"/>) - **from the frontmost file
/// that says it**, so that a submod's file saying only its encoding leaves its parent's fixes as they were, and one that
/// says <c>without</c> sets them for both. <c>lua_encoding</c>, what the mod's own Lua is written in
/// (<see cref="LuaIsUtf8"/>): UTF-8 where it says nothing, each mod's for its own files alone. Anything else is reported.
/// </summary>
public static class CRulesReader
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "common/openhoi_enhanced.txt";

	/// <summary>The key of the fixes a mod does not want.</summary>
	public const string WithoutKey = "without";

	/// <summary>The key of what a mod's own Lua is written in (<see cref="LuaIsUtf8"/>).</summary>
	public const string LuaEncodingKey = "lua_encoding";

	/// <summary><see cref="LuaEncodingKey"/>'s value for UTF-8: what a mod's own Lua is where it says nothing.</summary>
	public const string Utf8 = "utf-8";

	/// <summary><see cref="LuaEncodingKey"/>'s value for the game's character set: the mod's Lua is run as its bytes.</summary>
	public const string GameCharset = "game";

	/// <summary>Whether a layer has the file: whether games made from these folders are enhanced ones.</summary>
	public static bool IsEnhanced(CDirectorySettings directories)
	{
		return File.Exists(directories.Resolve(FileName));
	}

	/// <summary>
	/// Whether the folders' rules have a fix: for a reader of files, which works before there is a game to ask. Nothing
	/// is reported here - the game's own reading of the file reports what is wrong with it.
	/// </summary>
	public static bool Has(CDirectorySettings directories, EFix fix)
	{
		return Read(directories, _ => { }).Has(fix);
	}

	/// <summary>
	/// The rules the folders give a game: the faithful ones where no layer has the file. Each layer's file is read from the
	/// front until one says <c>without</c>, whose fixes the game goes without; where none says it, the game has every fix.
	/// Each file read reports what is wrong with it.
	/// </summary>
	public static CRules Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Warn;
		bool any = false;
		foreach (string path in Files(directories))
		{
			any = true;
			(List<EFix>? without, _) = ParseFile(ClausewitzParser.ParseFile(path), path, warn);
			if (without is not null)
			{
				return new CRules(without);
			}
		}
		return any ? new CRules(Array.Empty<EFix>()) : new CRules();
	}

	/// <summary>Each layer's own file, the frontmost first. A file is opened by its name, which no <c>replace_path</c> keeps from a layer.</summary>
	private static IEnumerable<string> Files(CDirectorySettings directories)
	{
		foreach (string folder in directories.LayerFolders("common"))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is { } found)
			{
				yield return found;
			}
		}
	}

	/// <summary>
	/// Whether what the mod whose folder a layer is writes in <c>script/openhoi/</c> is UTF-8, to be made the game's
	/// character set as it is read (<c>Charsets.CModLuaSource</c>; <c>docs/mechanics/interface.md</c>, section 6): yes
	/// unless the layer's own file says <c>lua_encoding = "game"</c> (decided 2026-12-07 by the user - every editor saves
	/// Lua as UTF-8, and the folder is this engine's alone, with no files of the original's in another set). Asked of the
	/// layer's file alone, whatever the layers in front say.
	/// </summary>
	/// <param name="layer">The layer's folder, absolute: a mod's, the expansion's or the install's.</param>
	public static bool LuaIsUtf8(string layer, Action<string>? warn = null)
	{
		if (CPathCase.Find(Path.Combine(layer, FileName.Replace('/', Path.DirectorySeparatorChar))) is not { } path)
		{
			return true;
		}
		// What else is wrong with the file is reported where the rules are read.
		(_, bool utf8) = ParseFile(ClausewitzParser.ParseFile(path), path, warn ?? CDiagnostics.Warn, encodingOnly: true);
		return utf8;
	}

	/// <summary>An enhanced game's rules by one file's text.</summary>
	public static CRules Parse(string text, string source, Action<string> warn)
	{
		(List<EFix>? without, _) = ParseFile(ClausewitzParser.Parse(text, source), source, warn);
		return new CRules(without ?? new List<EFix>());
	}

	/// <summary>One file: the fixes its <c>without</c> names, or null where it has none; and whether it says its Lua is UTF-8.</summary>
	private static (List<EFix>? Without, bool Utf8) ParseFile(ClausewitzNode root, string source, Action<string> warn, bool encodingOnly = false)
	{
		List<EFix>? without = null;
		bool utf8 = true;
		foreach (ClausewitzNode entry in root.Children)
		{
			if (entry.Key == LuaEncodingKey && !entry.IsBlock)
			{
				if (string.Equals(entry.Value, GameCharset, StringComparison.OrdinalIgnoreCase))
				{
					utf8 = false;
				}
				else if (!string.Equals(entry.Value, Utf8, StringComparison.OrdinalIgnoreCase) && encodingOnly)
				{
					warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Value}' is no {LuaEncodingKey} of {FileName}: "
						+ $"\"{Utf8}\" and \"{GameCharset}\" are the two there are; the mod's Lua is read as UTF-8"));
				}
				continue;
			}
			if (encodingOnly)
			{
				continue;
			}
			if (entry.Key != WithoutKey || !entry.IsBlock)
			{
				warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Key ?? entry.Value}' is not a key of {FileName}; ignored"));
				continue;
			}
			without ??= new List<EFix>();
			foreach (ClausewitzNode name in entry.Children)
			{
				if (name.Key is null && name.Value is { } value && CFixes.Named(value) is { } fix)
				{
					without.Add(fix);
				}
				else
				{
					warn(CDiagnostics.Located(source, name.Line, $"'{name.Key ?? name.Value}' is not a fix of the enhanced mode; ignored"));
				}
			}
		}
		return (without, utf8);
	}
}
