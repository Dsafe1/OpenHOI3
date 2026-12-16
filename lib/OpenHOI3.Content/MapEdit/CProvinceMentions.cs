using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using OpenHOI3.Content.MapCheck;

namespace OpenHOI3.Content.MapEdit;

/// <summary>
/// Where the files of a game name a province by its number (<c>docs/mapshapes.md</c>, section 2): what has to be changed before the
/// province may go. Told by the key, since most numbers of a script are something else - a minister, a sum, a day: the keys that take a
/// province in the original's script language, those of the orders of battle and of the countries' files, a block headed by the
/// number, a unit made in it, <c>GetProvince(</c> of the Lua, and the map's own ways and weather.
/// </summary>
public static class CProvinceMentions
{
	private static readonly HashSet<string> Keys = new(StringComparer.OrdinalIgnoreCase)
	{
		"controls", "owns", "capital", "is_core", "add_core", "remove_core", "province_id", "where", "location", "base", "province",
	};

	/// <summary>Files whose blocks are headed by numbers of something else: ministers, leaders.</summary>
	private static readonly string[] OtherNumbers = { "common/countries/", "history/leaders/" };

	private static readonly Regex Assigned = new(@"([A-Za-z_]\w*)\s*=\s*""?(\d{1,5})""?(?![\d.\w])", RegexOptions.Compiled | RegexOptions.CultureInvariant);
	private static readonly Regex Headed = new(@"(?<![\w.=])(\d{1,5})\s*=\s*(\{|$)", RegexOptions.Compiled | RegexOptions.CultureInvariant);
	private static readonly Regex Lua = new(@"GetProvince\s*\(\s*(\d{1,5})\s*\)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	/// <summary>Every place some provinces are named at, by the province.</summary>
	public static Dictionary<int, List<CProvinceMention>> Find(CDirectorySettings directories, IReadOnlySet<int> provinces)
	{
		var files = new List<CDirectorySettings.LayeredFile>();
		foreach (string folder in new[] { "events", "decisions", "common", "history/countries", "history/units", "history/wars", "history/diplomacy", "technologies" })
		{
			files.AddRange(directories.ListFilesRecursive(folder, "*.txt"));
		}
		files.AddRange(directories.ListFilesRecursive("script", "*.lua"));
		HashSet<string> units = directories.ListFilesRecursive("units", "*.txt").Select(file => Path.GetFileNameWithoutExtension(file.RelativePath)).ToHashSet(StringComparer.OrdinalIgnoreCase);
		var found = new List<(int Id, CProvinceMention Mention)>[files.Count];
		System.Threading.Tasks.Parallel.For(0, files.Count, i => found[i] = In(files[i], provinces, units).ToList());
		var all = provinces.ToDictionary(id => id, _ => new List<CProvinceMention>());
		foreach ((int id, CProvinceMention mention) in found.SelectMany(of => of).Concat(OfTheMap(directories, provinces)))
		{
			all[id].Add(mention);
		}
		return all;
	}

	private static IEnumerable<(int, CProvinceMention)> In(CDirectorySettings.LayeredFile file, IReadOnlySet<int> provinces, HashSet<string> units)
	{
		string relative = file.AbsolutePath.Replace('\\', '/');
		bool lua = relative.EndsWith(".lua", StringComparison.OrdinalIgnoreCase), headed = !OtherNumbers.Any(folder => relative.Contains(folder, StringComparison.OrdinalIgnoreCase));
		string[] lines;
		try
		{
			lines = Encoding.Latin1.GetString(File.ReadAllBytes(file.AbsolutePath)).Split('\n');
		}
		catch (IOException)
		{
			yield break;
		}
		for (int line = 0; line < lines.Length; line++)
		{
			string text = lines[line];
			int comment = lua ? text.IndexOf("--", StringComparison.Ordinal) : text.IndexOf('#');
			text = (comment >= 0 ? text[..comment] : text).TrimEnd();
			if (text.Length == 0 || !text.AsSpan().ContainsAnyInRange('0', '9'))
			{
				continue;
			}
			IEnumerable<Match> named = lua ? Lua.Matches(text) : Assigned.Matches(text).Where(match => Keys.Contains(match.Groups[1].Value) || units.Contains(match.Groups[1].Value))
				.Concat(headed ? Headed.Matches(text) : Enumerable.Empty<Match>());
			foreach (Match match in named)
			{
				string number = match.Groups.Count > 2 && char.IsAsciiDigit(match.Groups[2].Value.FirstOrDefault()) ? match.Groups[2].Value : match.Groups[1].Value;
				if (int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int id) && provinces.Contains(id))
				{
					yield return (id, new CProvinceMention(new CFilePlace(file.AbsolutePath, line + 1), match.Value.Trim().TrimEnd('{').TrimEnd()));
				}
			}
		}
	}

	/// <summary>The ways of adjacencies.csv and the lists of default.map and coastlines.txt: files of the map a merge does not change by itself.</summary>
	private static IEnumerable<(int, CProvinceMention)> OfTheMap(CDirectorySettings directories, IReadOnlySet<int> provinces)
	{
		string ways = directories.Resolve("map/adjacencies.csv");
		string[] rows = File.Exists(ways) ? File.ReadAllLines(ways, Encoding.Latin1) : Array.Empty<string>();
		for (int row = 1; row < rows.Length; row++)
		{
			string[] cells = rows[row].Split(';');
			foreach (int at in new[] { 0, 1, 3 })
			{
				if (at < cells.Length && int.TryParse(cells[at], out int id) && provinces.Contains(id))
				{
					yield return (id, new CProvinceMention(new CFilePlace(ways, row + 1), rows[row]));
				}
			}
		}
		string map = directories.Resolve("map/default.map");
		byte[] bytes = File.Exists(map) ? File.ReadAllBytes(map) : Array.Empty<byte>();
		foreach (CScriptSpan list in CScriptSpans.Parse(bytes, 0, bytes.Length).Where(entry => entry.Children is not null && entry.Key is "high_pressure_zones" or "low_pressure_zones"))
		{
			foreach (CScriptSpan entry in Deep(list).Where(entry => entry.Children is null))
			{
				// A fair zone is a number, a foul one a number and its seasons.
				if (int.TryParse(entry.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int id) && provinces.Contains(id))
				{
					yield return (id, new CProvinceMention(new CFilePlace(map, 1 + bytes.AsSpan(0, entry.Start).Count((byte)'\n')), $"{list.Key}: {id}"));
				}
			}
		}
	}

	private static IEnumerable<CScriptSpan> Deep(CScriptSpan entry) => entry.Children is null ? new[] { entry } : entry.Children.SelectMany(Deep);
}
