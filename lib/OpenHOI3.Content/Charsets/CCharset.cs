using System;
using System.Collections.Generic;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Charsets;

/// <summary>
/// Which character set a game's text is in. **A mod says so in its own interface files, in the original's own key**: a
/// <c>font = { }</c> entry of a <c>.gfx</c> file with <c>charset = "GB2312"</c>, where the base game's say
/// <c>"ANSI"</c> - what a Chinese translation writes for the original's Direct3D text. Any such entry in the files as
/// they are layered makes the game Chinese; with none it is Western, as every game was
/// (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of another character set</i>). The player sets nothing.
/// It is asked by the drawing alone: the game holds its texts as their bytes whichever the set.
/// </summary>
public static class CCharset
{
	/// <summary>The key of a <c>font = { }</c> entry that names its character set.</summary>
	public const string Key = "charset";

	/// <summary>The install and mods, as their layers, already asked: the files are read once for each.</summary>
	private static readonly Dictionary<string, ECharset> Known = new(StringComparer.Ordinal);

	/// <summary>The character set a word of the files names: <c>GB2312</c>, and Windows' own number for it, 134.</summary>
	public static ECharset Named(string word)
	{
		return word.Equals("GB2312", StringComparison.OrdinalIgnoreCase) || word == "134"
			? ECharset.ChineseSimplified : ECharset.Western;
	}

	/// <summary>The character set of an install with its mods, by its <c>interface/*.gfx</c> files' font entries.</summary>
	public static ECharset Of(CDirectorySettings directories)
	{
		string layers = string.Join("|", directories.Layers);
		lock (Known)
		{
			if (Known.TryGetValue(layers, out ECharset known))
			{
				return known;
			}
		}
		ECharset charset = ECharset.Western;
		foreach (string file in directories.ListFiles("interface", "*.gfx"))
		{
			ClausewitzNode root;
			try
			{
				root = ClausewitzParser.ParseFile(file);
			}
			catch (Exception)
			{
				continue;                             // reported where the file's sprites are read
			}
			charset = Of(root);
			if (charset != ECharset.Western)
			{
				break;
			}
		}
		lock (Known)
		{
			Known[layers] = charset;
		}
		return charset;
	}

	/// <summary>The character set one <c>.gfx</c> file's font entries name, Western where none names another.</summary>
	public static ECharset Of(ClausewitzNode root)
	{
		foreach (ClausewitzNode container in root.All("fonts"))
		{
			foreach (ClausewitzNode entry in container.All("font"))
			{
				ECharset named = Named(entry.GetString(Key));
				if (named != ECharset.Western)
				{
					return named;
				}
			}
		}
		return ECharset.Western;
	}
}
