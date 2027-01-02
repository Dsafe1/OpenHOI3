using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Docs;

/// <summary>
/// <c>docs/enhanced-features.md</c>, the catalogue of what an enhanced game has, set beside the sources: a fix, a
/// choice, a name of this engine's own or a text of the mode's that the page does not have fails here, and so does a
/// row for something that is no longer there. The page is where a player and a modder find out what the mode gives, and
/// nothing but this keeps it from falling behind what is built.
/// </summary>
public class EnhancedFeaturesTests
{
	private const string Page = "docs/enhanced-features.md";

	/// <summary>The words a row says of a fix a running game cannot switch (<see cref="CFixes.IsReadWithTheFiles"/>).</summary>
	private const string ReadWithTheFiles = "set as the files are read";

	/// <summary>
	/// Names in the sources that begin as this engine's names do and are nothing a player or a mod meets: a window's
	/// handle for Dear ImGui, the mark of a sprite the engine paints, the ending of a file being written. A name that
	/// is anything else belongs on the page and not here.
	/// </summary>
	private static readonly string[] NotMet =
	{
		"openhoi_aidebug",      // the AI debugger's window, to Dear ImGui
		"openhoi_mapinspector", // the map inspector's window, to Dear ImGui
		"openhoi_windows",      // the mod window, to Dear ImGui
		"openhoi_groups",       // its row of tabs, to Dear ImGui
		"openhoi_builtin",      // how a painted sprite is told from a loaded one, inside the engine
		"openhoi_new",          // the ending of a map file while the editor writes it
		"openhoi_ok",           // the sentinel uniform of a shader written from a .shade file, inside the engine
		"openhoi_battle_plans_part", // the folder an earlier version's plans are copied into until they are all there
	};

	private static readonly Regex Row = new(@"^\|\s*`([a-z0-9_]+)`\s*\|(.*)$");
	private static readonly Regex Literal = new("\"((?:[^\"\\\\]|\\\\.)*)\"");
	private static readonly Regex LowerName = new(@"openhoi_[a-z0-9_]+");
	private static readonly Regex UpperName = new(@"^OPENHOI_[A-Z0-9_]+$");
	private static readonly Regex Family = new(@"(OPENHOI_[A-Z0-9_]*_)(?:\.\.\.|<)");
	private static readonly Regex Link = new(@"\]\(([^)\s]+)\)");

	[Fact]
	public void EveryFixHasARowAndEveryRowIsAFix()
	{
		Dictionary<string, string> rows = Rows("Fixes");
		string[] names = CFixes.All.Select(CFixes.Name).ToArray();
		Assert.True(names.All(rows.ContainsKey), "fixes with no row under Fixes in " + Page + ": " + string.Join(", ", names.Where(name => !rows.ContainsKey(name))));
		Assert.True(rows.Keys.All(names.Contains), "rows under Fixes in " + Page + " that name no fix: " + string.Join(", ", rows.Keys.Where(name => !names.Contains(name))));
	}

	[Fact]
	public void EveryChoiceHasARowAndEveryRowIsAChoice()
	{
		Dictionary<string, string> rows = Rows("Choices");
		string[] names = CChoices.All.Select(CChoices.Name).ToArray();
		Assert.True(names.All(rows.ContainsKey), "choices with no row under Choices in " + Page + ": " + string.Join(", ", names.Where(name => !rows.ContainsKey(name))));
		Assert.True(rows.Keys.All(names.Contains), "rows under Choices in " + Page + " that name no choice: " + string.Join(", ", rows.Keys.Where(name => !names.Contains(name))));
	}

	[Fact]
	public void AFixARunningGameCannotSwitchSaysSoAndNoOtherDoes()
	{
		Dictionary<string, string> rows = Rows("Fixes");
		foreach (EFix fix in CFixes.All)
		{
			string name = CFixes.Name(fix);
			Assert.True(rows.TryGetValue(name, out string? row), name + " has no row");
			Assert.True(row!.Contains(ReadWithTheFiles, StringComparison.Ordinal) == CFixes.IsReadWithTheFiles(fix),
				name + ": its row says \"" + ReadWithTheFiles + "\" exactly where CFixes.IsReadWithTheFiles holds");
		}
	}

	[Fact]
	public void EveryNameOfTheEnginesOwnInTheSourcesIsOnThePage()
	{
		string page = CRepositoryFiles.Read(Page);
		SortedDictionary<string, string> missing = new(StringComparer.Ordinal);
		foreach ((string name, string where) in Names(LowerName))
		{
			if (name == "openhoi_" || NotMet.Contains(name))
			{
				continue;
			}
			// A name the sources end at its underscore is the head of several: the page has it with anything after.
			bool there = name.EndsWith('_')
				? page.Contains(name, StringComparison.Ordinal)
				: Regex.IsMatch(page, Regex.Escape(name) + "(?![a-z0-9_])");
			if (!there)
			{
				missing.TryAdd(name, where);
			}
		}
		Assert.True(missing.Count == 0, Told(missing, "names of the engine's own that " + Page + " does not have - a window, a key or a file a mod or a player meets goes on the page, anything else in this test's NotMet"));
	}

	[Fact]
	public void EveryTextOfTheModesInTheSourcesIsOnThePageOrInAFamilyItNames()
	{
		string page = CRepositoryFiles.Read(Page);
		string[] families = Family.Matches(page).Select(match => match.Groups[1].Value).Distinct().ToArray();
		SortedDictionary<string, string> missing = new(StringComparer.Ordinal);
		foreach ((string name, string where) in Names(null))
		{
			bool there = Regex.IsMatch(page, Regex.Escape(name) + "(?![A-Z0-9_])") || families.Any(family => name.StartsWith(family, StringComparison.Ordinal));
			if (!there)
			{
				missing.TryAdd(name, where);
			}
		}
		Assert.True(missing.Count == 0, Told(missing, "keys of the mode's that " + Page + " does not have, by themselves or in a family written OPENHOI_..._..."));
	}

	[Fact]
	public void AFamilyThePageNamesIsOneTheSourcesHave()
	{
		string page = CRepositoryFiles.Read(Page);
		string[] names = Names(null).Select(found => found.Name).Distinct().ToArray();
		string[] stale = Family.Matches(page).Select(match => match.Groups[1].Value).Distinct()
			.Where(family => !names.Any(name => name.StartsWith(family, StringComparison.Ordinal))).ToArray();
		Assert.True(stale.Length == 0, "families of keys in " + Page + " that no source has a key of: " + string.Join(", ", stale));
	}

	[Fact]
	public void EveryLinkOfThePageLeadsToAFile()
	{
		string page = CRepositoryFiles.Read(Page);
		string folder = Path.GetDirectoryName(CRepositoryFiles.PathOf(Page))!;
		List<string> broken = new();
		foreach (Match match in Link.Matches(page))
		{
			string target = match.Groups[1].Value;
			if (target.StartsWith("http", StringComparison.Ordinal) || target.StartsWith('#'))
			{
				continue;
			}
			string file = target.Split('#')[0];
			string full = Path.GetFullPath(Path.Combine(folder, file.Replace('/', Path.DirectorySeparatorChar)));
			if (!File.Exists(full) && !Directory.Exists(full))
			{
				broken.Add(target);
			}
		}
		Assert.True(broken.Count == 0, "links of " + Page + " that lead nowhere: " + string.Join(", ", broken.Distinct()));
	}

	/// <summary>
	/// The rows of the tables under a heading of the page's second level, down to the next one: the name in a row's first
	/// cell, between backticks, and the rest of the row.
	/// </summary>
	private static Dictionary<string, string> Rows(string heading)
	{
		Dictionary<string, string> rows = new(StringComparer.Ordinal);
		bool inside = false;
		foreach (string line in CRepositoryFiles.Read(Page).Split('\n'))
		{
			string text = line.TrimEnd('\r');
			if (text.StartsWith("## ", StringComparison.Ordinal))
			{
				inside = text.Substring(3).Trim() == heading;
				continue;
			}
			if (!inside)
			{
				continue;
			}
			Match match = Row.Match(text);
			if (match.Success)
			{
				Assert.True(rows.TryAdd(match.Groups[1].Value, match.Groups[2].Value), match.Groups[1].Value + " has two rows under " + heading);
			}
		}
		Assert.True(rows.Count > 0, "no table under the heading \"" + heading + "\" in " + Page);
		return rows;
	}

	/// <summary>
	/// The names the libraries, the client and the launcher spell out in their strings, each with the first file that has
	/// it: by a pattern found anywhere in a string, or with none the strings that are a key in capitals whole. Comment
	/// lines are passed over.
	/// </summary>
	private static IEnumerable<(string Name, string Where)> Names(Regex? inside)
	{
		foreach ((string path, string text) in CRepositoryFiles.Sources("lib", "src", "launcher"))
		{
			foreach (string line in text.Split('\n'))
			{
				string code = line.TrimStart();
				if (code.StartsWith("//", StringComparison.Ordinal) || code.StartsWith('*'))
				{
					continue;
				}
				foreach (Match literal in Literal.Matches(code))
				{
					string value = literal.Groups[1].Value;
					if (inside is null)
					{
						if (UpperName.IsMatch(value))
						{
							yield return (value, path);
						}
						continue;
					}
					foreach (Match name in inside.Matches(value))
					{
						yield return (name.Value, path);
					}
				}
			}
		}
	}

	private static string Told(SortedDictionary<string, string> missing, string what)
	{
		return missing.Count + " " + what + ":\n" + string.Join("\n", missing.Select(entry => "  " + entry.Key + "   (" + entry.Value + ")"));
	}
}
