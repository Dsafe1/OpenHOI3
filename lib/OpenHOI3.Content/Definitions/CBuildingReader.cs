using System;
using System.Collections.Generic;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Definitions;

/// <summary>
/// Reads <c>common/buildings.txt</c>, and in an enhanced game <c>common/openhoi_buildings.txt</c> after it, by which a
/// small mod adds buildings to a large one's without a copy of its file. A building's own keys are a fixed list, and any
/// other key in its block is its modifier - what one level is worth. See
/// <c>docs/mechanics/ic.md</c>, section 1.
/// </summary>
public static class CBuildingReader
{
	private const string BuildingsFile = "common/buildings.txt";

	/// <summary>An enhanced game's further buildings, which go after the others.</summary>
	public const string AddedFile = "common/openhoi_buildings.txt";

	/// <summary>The service whose units a building stores, an enhanced game's: land, air or naval.</summary>
	public const string StoresKey = "openhoi_stores";

	/// <summary>Where it stands from the first hour, for a building that stores: a block of provinces for each country.</summary>
	public const string StandsKey = "openhoi_stands";

	/// <summary>The unit types a building that stores refuses, by their keys; a * stands for anything at a key's start or end.</summary>
	public const string RefusesKey = "openhoi_refuses";

	/// <summary>The number of the event that tells of a port strike on ships stored in it, for a building that stores ships.</summary>
	public const string RaidEventKey = "openhoi_raid_event";

	/// <summary>Every key the original reads as a field of the building itself.</summary>
	private static readonly HashSet<string> OwnKeys = new(StringComparer.OrdinalIgnoreCase)
	{
		"cost", "time", "capital", "port", "max_level", "on_completion", "completion_size",
		"damage_factor", "onmap", "visibility", "show_for_province", "prerequisites",
		"not_if_x_exists", "confirm", "orientation", "repair",
	};

	/// <param name="directories">Where the files are.</param>
	/// <param name="warn">What is told of a fault.</param>
	/// <param name="unitTypes">The keys of every unit type, which <see cref="RefusesKey"/> names some of.</param>
	public static CBuilding[] Read(CDirectorySettings directories, Action<string>? warn = null, IReadOnlyCollection<string>? unitTypes = null)
	{
		warn ??= CDiagnostics.Problem;
		string path = directories.Resolve(BuildingsFile);
		if (!System.IO.File.Exists(path))
		{
			warn(CDiagnostics.Located(path, 0, "no buildings: the file is missing"));
			return Array.Empty<CBuilding>();
		}
		bool enhanced = Rules.CRulesReader.IsEnhanced(directories);
		var blocks = new List<(string Path, ClausewitzNode Block)>();
		foreach (ClausewitzNode block in ClausewitzParser.ParseFile(path).Children)
		{
			blocks.Add((path, block));
		}
		string added = directories.Resolve(AddedFile);
		if (enhanced && System.IO.File.Exists(added))
		{
			foreach (ClausewitzNode block in ClausewitzParser.ParseFile(added).Children)
			{
				blocks.Add((added, block));
			}
		}

		var buildings = new List<CBuilding>();
		var lists = new List<(string Path, List<(string, int)> Required, List<(string, int)> Excluded)>();
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Sim.Modifiers.CModifierKeys kinds = CModifierReader.Kinds(directories);
		foreach ((string file, ClausewitzNode block) in blocks)
		{
			path = file;
			if (block.Key is null || !block.IsBlock)
			{
				continue;
			}
			if (!seen.Add(block.Key))
			{
				warn(CDiagnostics.Located(path, block.Line, $"the building '{block.Key}' is declared twice; the first stands"));
				continue;
			}

			string modifierKey = "";
			CFixedPoint modifierValue = CFixedPoint.Zero;
			foreach (ClausewitzNode entry in block.Children)
			{
				if (entry.Key is null || OwnKeys.Contains(entry.Key) || enhanced && (entry.Key.Equals(StoresKey, StringComparison.OrdinalIgnoreCase)
					|| entry.Key.Equals(StandsKey, StringComparison.OrdinalIgnoreCase) || entry.Key.Equals(RefusesKey, StringComparison.OrdinalIgnoreCase)
					|| entry.Key.Equals(RaidEventKey, StringComparison.OrdinalIgnoreCase)))
				{
					continue;
				}
				if (!kinds.Contains(entry.Key))
				{
					// The original passes over a key that is no kind of modifier in silence (modifiers.md, section 2).
					warn(CModifierReader.Unknown(path, "buildings", block, entry));
					continue;
				}
				if (entry.Value is null || !CFixedPoint.TryParse(entry.Value, out CFixedPoint value))
				{
					warn(CDiagnostics.Located(path, entry.Line, $"'{entry.Key}' on the building '{block.Key}' is not a number"));
					continue;
				}
				if (modifierKey.Length != 0)
				{
					// A building holds one modifier, so a second one replaces the first.
					warn(CDiagnostics.Located(path, entry.Line,
						$"the building '{block.Key}' has two modifiers, '{modifierKey}' and '{entry.Key}'; only the last counts"));
				}
				modifierKey = entry.Key;
				modifierValue = value;
			}

			buildings.Add(new CBuilding(buildings.Count, block.Key, block.GetInt("max_level"),
				modifierKey, modifierValue)
			{
				IsOnMap = block.GetBool("onmap"),
				IsAlwaysVisible = block.GetBool("visibility"),
				DamageFactor = block.Get("damage_factor") is { Value: { } factor }
					&& CFixedPoint.TryParse(factor, out CFixedPoint parsed) ? parsed : CFixedPoint.One,
				IsRepaired = block.GetBool("repair", fallback: true),
				IsCapital = block.GetBool("capital"),
				Cost = Number(block, "cost"),
				Time = Number(block, "time"),
				OnCompletion = block.Get("on_completion")?.Value ?? "",
				CompletionSize = Number(block, "completion_size"),
				IsPort = block.GetBool("port"),
				ShowForProvince = block.GetBool("show_for_province", fallback: true),
				Stores = enhanced ? Service(path, block, warn) : null,
			});
			if (enhanced)
			{
				ReadStands(path, block, buildings[^1], warn);
				ReadRefuses(path, block, buildings[^1], unitTypes ?? Array.Empty<string>(), warn);
				ReadRaidEvent(path, block, buildings[^1], warn);
			}
			lists.Add((path, Names(block, "prerequisites"), Names(block, "not_if_x_exists")));
			// A figure that is no number is read as nought - one as its damage factor - and said (clausewitz.md, section 3).
			foreach (string key in NumberKeys)
			{
				if (block.Get(key) is { Value: { } text } figure && !CFixedPoint.TryParse(text, out _))
				{
					warn(CDiagnostics.Located(path, figure.Line,
						$"{block.Key}: {key} = {text} is no number; read as {(key == "damage_factor" ? "one" : "nought")}"));
				}
			}
		}
		// The two lists of buildings are resolved once every building is read, as the original does at load
		// (docs/mechanics/buildinglines.md, section 1).
		for (int index = 0; index < buildings.Count; index++)
		{
			CBuilding building = buildings[index];
			Resolve(buildings, building, lists[index].Required, building.Prerequisites, lists[index].Path, warn);
			Resolve(buildings, building, lists[index].Excluded, building.Excluding, lists[index].Path, warn);
		}
		return buildings.ToArray();
	}

	/// <summary>A building's own figures.</summary>
	private static readonly string[] NumberKeys = { "max_level", "damage_factor", "cost", "time", "completion_size" };

	private static CFixedPoint Number(ClausewitzNode block, string key)
	{
		return block.Get(key) is { Value: { } text } && CFixedPoint.TryParse(text, out CFixedPoint value) ? value : CFixedPoint.Zero;
	}

	/// <summary>The service a depot of the stockpile of units is for; none, and said, for a word that is no service.</summary>
	private static EUnitBranch? Service(string path, ClausewitzNode block, Action<string> warn)
	{
		if (block.Get(StoresKey) is not { } entry)
		{
			return null;
		}
		switch (entry.Value?.ToLowerInvariant())
		{
			case "land":
				return EUnitBranch.Land;
			case "air":
				return EUnitBranch.Air;
			case "naval":
				return EUnitBranch.Naval;
			default:
				warn(CDiagnostics.Located(path, entry.Line, $"{block.Key}: {StoresKey} = {entry.Value} is none of land, air and naval and was ignored"));
				return null;
		}
	}

	/// <summary>The provinces a depot stands in from the start, <c>ENG = { 1964 1128 }</c>; what is no country or no province is said and left out.</summary>
	private static void ReadStands(string path, ClausewitzNode block, CBuilding building, Action<string> warn)
	{
		if (block.Get(StandsKey) is not { } stands)
		{
			return;
		}
		if (building.Stores is null)
		{
			warn(CDiagnostics.Located(path, stands.Line, $"{block.Key}: {StandsKey} is only for a building with {StoresKey} and was ignored"));
			return;
		}
		foreach (ClausewitzNode country in stands.Children)
		{
			if (!country.IsBlock || !Sim.Countries.CCountryTag.TryParse(country.Key ?? "", out Sim.Countries.CCountryTag tag))
			{
				warn(CDiagnostics.Located(path, country.Line, $"{block.Key}: '{country.Key ?? country.Value}' in {StandsKey} is no country with its provinces and was ignored"));
				continue;
			}
			foreach ((string name, int line) in Names(stands, country.Key!))
			{
				if (int.TryParse(name, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int province) && province > 0)
				{
					building.Stands.Add((tag, province));
				}
				else
				{
					warn(CDiagnostics.Located(path, line, $"{block.Key}: '{name}' in {StandsKey} is no province's number and was ignored"));
				}
			}
		}
	}

	/// <summary>The unit types a depot refuses, <c>{ leader_brigade *_player_leader_* }</c>; a name that is no type's is said.</summary>
	private static void ReadRefuses(string path, ClausewitzNode block, CBuilding building, IReadOnlyCollection<string> unitTypes, Action<string> warn)
	{
		if (block.Get(RefusesKey) is { } refuses && building.Stores is null)
		{
			warn(CDiagnostics.Located(path, refuses.Line, $"{block.Key}: {RefusesKey} is only for a building with {StoresKey} and was ignored"));
			return;
		}
		foreach ((string name, int line) in Names(block, RefusesKey))
		{
			bool found = false;
			foreach (string type in unitTypes)
			{
				if (IsNamed(type, name))
				{
					building.Refuses.Add(type);
					found = true;
				}
			}
			if (!found)
			{
				warn(CDiagnostics.Located(path, line, $"{block.Key}: '{name}' in {RefusesKey} is no unit type and was ignored"));
			}
		}
	}

	/// <summary>The event of a naval depot's raids; one of another building, or no number, is said and left out.</summary>
	private static void ReadRaidEvent(string path, ClausewitzNode block, CBuilding building, Action<string> warn)
	{
		if (block.Get(RaidEventKey) is not { } entry)
		{
			return;
		}
		if (building.Stores != EUnitBranch.Naval)
		{
			warn(CDiagnostics.Located(path, entry.Line, $"{block.Key}: {RaidEventKey} is only for a building with {StoresKey} = naval and was ignored"));
		}
		else if (int.TryParse(entry.Value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int id) && id > 0)
		{
			building.RaidEvent = id;
		}
		else
		{
			warn(CDiagnostics.Located(path, entry.Line, $"{block.Key}: {RaidEventKey} = {entry.Value} is no event's number and was ignored"));
		}
	}

	/// <summary>Whether a key is the one a name means, a * at the name's start or end standing for anything there.</summary>
	private static bool IsNamed(string key, string name)
	{
		string word = name.Trim('*');
		return (name.StartsWith('*'), name.EndsWith('*')) switch
		{
			(true, true) => key.Contains(word, StringComparison.OrdinalIgnoreCase),
			(true, false) => key.EndsWith(word, StringComparison.OrdinalIgnoreCase),
			(false, true) => key.StartsWith(word, StringComparison.OrdinalIgnoreCase),
			_ => key.Equals(word, StringComparison.OrdinalIgnoreCase),
		};
	}

	/// <summary>The names a list key gives, written as a block of words or as one word, each with its line for a report.</summary>
	private static List<(string Name, int Line)> Names(ClausewitzNode block, string key)
	{
		var names = new List<(string, int)>();
		if (block.Get(key) is not { } list)
		{
			return names;
		}
		if (!list.IsBlock)
		{
			if (list.Value is { Length: > 0 } single)
			{
				names.Add((single, list.Line));
			}
			return names;
		}
		foreach (ClausewitzNode child in list.Children)
		{
			if ((child.Value ?? child.Key) is { Length: > 0 } name)
			{
				names.Add((name, child.Line));
			}
		}
		return names;
	}

	private static void Resolve(List<CBuilding> buildings, CBuilding building, List<(string Name, int Line)> names,
		List<CBuilding> into, string path, Action<string> warn)
	{
		foreach ((string name, int line) in names)
		{
			CBuilding? found = buildings.Find(each => each.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
			if (found is null)
			{
				warn(CDiagnostics.Located(path, line, $"unknown building '{name}' referred to in the list of '{building.Key}'"));
			}
			else if (found == building)
			{
				warn(CDiagnostics.Located(path, line, $"the building '{building.Key}' names itself in its own list"));
			}
			else
			{
				into.Add(found);
			}
		}
	}
}
