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
/// with = { sub_surprise_per_ship }
/// lua_encoding = "game"
/// </code>
/// <c>without</c>, the fixes the game does not want, by their names (<see cref="CFixes"/>) - **from the frontmost file
/// that says it**, so that a submod's file saying only its encoding leaves its parent's fixes as they were, and one that
/// says <c>without</c> sets them for both. <c>with</c>, the mod's choices the game is played with, by their names
/// (<see cref="CChoices"/>) - off unless named, where a fix is on unless named - and from the frontmost file that says
/// <c>with</c>, each of the two keys for itself. <c>lua_encoding</c>, what the mod's own Lua is written in
/// (<see cref="LuaIsUtf8"/>): UTF-8 where it says nothing, each mod's for its own files alone. Anything else is reported.
/// </summary>
public static class CRulesReader
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "common/openhoi_enhanced.txt";

	/// <summary>The key of the fixes a mod does not want.</summary>
	public const string WithoutKey = "without";

	/// <summary>The key of the mod's choices a mod wants.</summary>
	public const string WithKey = "with";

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
	/// The same for <c>with</c> and the mod's choices, by itself: the frontmost file that says it gives them, and where
	/// none says it the game has none. Each file read reports what is wrong with it.
	/// </summary>
	public static CRules Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Warn;
		bool any = false;
		List<EFix>? without = null;
		List<EChoice>? with = null;
		foreach (string path in Files(directories))
		{
			any = true;
			(List<EFix>? itsWithout, List<EChoice>? itsWith, _) = ParseFile(ClausewitzParser.ParseFile(path), path, warn);
			without ??= itsWithout;
			with ??= itsWith;
			if (without is not null && with is not null)
			{
				break;
			}
		}
		return any ? new CRules(without ?? new List<EFix>(), with) : new CRules();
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
		(_, _, bool utf8) = ParseFile(ClausewitzParser.ParseFile(path), path, warn ?? CDiagnostics.Warn, encodingOnly: true);
		return utf8;
	}

	/// <summary>An enhanced game's rules by one file's text.</summary>
	public static CRules Parse(string text, string source, Action<string> warn)
	{
		(List<EFix>? without, List<EChoice>? with, _) = ParseFile(ClausewitzParser.Parse(text, source), source, warn);
		return new CRules(without ?? new List<EFix>(), with);
	}

	/// <summary>
	/// One file: the fixes its <c>without</c> names, or null where it has none; the choices its <c>with</c> names, or null
	/// where it has none; and whether it says its Lua is UTF-8.
	/// </summary>
	private static (List<EFix>? Without, List<EChoice>? With, bool Utf8) ParseFile(ClausewitzNode root, string source,
		Action<string> warn, bool encodingOnly = false)
	{
		List<EFix>? without = null;
		List<EChoice>? with = null;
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
			if (entry.Key == WithKey && entry.IsBlock)
			{
				with ??= new List<EChoice>();
				foreach (ClausewitzNode name in entry.Children)
				{
					if (name.Key is null && name.Value is { } value && CChoices.Named(value) is { } choice)
					{
						with.Add(choice);
					}
					else
					{
						// A fix is on already: named here it is a mistake worth its own words.
						string what = name.Key is null && name.Value is { } fixName && CFixes.Named(fixName) is not null
							? $"is a fix, on unless '{WithoutKey}' names it, and not a choice to name under '{WithKey}'"
							: "is not a choice of the enhanced mode";
						warn(CDiagnostics.Located(source, name.Line, $"'{name.Key ?? name.Value}' {what}; ignored"));
					}
				}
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
					// A choice is off already: named here it is a mistake worth its own words.
					string what = name.Key is null && name.Value is { } choiceName && CChoices.Named(choiceName) is not null
						? $"is a choice, off unless '{WithKey}' names it, and not a fix to name under '{WithoutKey}'"
						: "is not a fix of the enhanced mode";
					warn(CDiagnostics.Located(source, name.Line, $"'{name.Key ?? name.Value}' {what}; ignored"));
				}
			}
		}
		return (without, with, utf8);
	}
}
