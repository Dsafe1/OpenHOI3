using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Definitions;

/// <summary>
/// Reads the kinds of brigade, ship and wing: every block of every file directly under
/// <c>units/</c>. The folder below it, <c>units/models</c>, is the historical models and
/// has a reader of its own. See <c>docs/mechanics/units.md</c>, section 1.
/// </summary>
public static class CSubUnitTypeReader
{
	private const string TypeDirectory = "units";

	/// <summary>The keys whose value is a number, as the original's own loader lists them.</summary>
	public static readonly HashSet<string> Statistics = new(StringComparer.OrdinalIgnoreCase)
	{
		"air_attack", "air_defence", "air_detection", "amphibious_invasion_defence", "amphibious_invasion_speed",
		"ap_attack", "armor_value", "build_cost_ic", "build_cost_manpower", "build_time", "carrier_size",
		"combat_width", "completion_size", "convoy_attack", "default_morale", "default_organisation",
		"defensiveness", "distance", "fuel_consumption", "hard_attack", "hull", "max_percentage_of_type",
		"max_strength", "maximum_speed", "minimum_of_type", "officers", "positioning", "priority",
		"radio_strength", "range", "repair_cost_multiplier", "sea_attack", "sea_defence", "shore_bombardment",
		"soft_attack", "softness", "strategic_attack", "sub_attack", "sub_detection", "supply_consumption",
		"suppression", "surface_defence", "surface_detection", "toughness", "transport_capability",
		"transport_weight", "visibility",
	};

	/// <summary>The keys answered with yes or no.</summary>
	private static readonly HashSet<string> Flags = new(StringComparer.OrdinalIgnoreCase)
	{
		"active", "can_be_pride", "can_paradrop", "capital", "is_armor", "is_bomber", "is_buildable", "is_cag",
		"is_mobile", "is_rocket", "is_sub", "transport",
	};

	/// <summary>The circumstances a type may have figures for besides the terrains.</summary>
	public static readonly HashSet<string> Circumstances = new(StringComparer.OrdinalIgnoreCase)
	{
		"amphibious", "fort", "night", "river",
	};

	/// <summary>
	/// Blocks this passes over: script, which <c>CUnitAvailableTriggerReader</c> reads onto the type with the rest of
	/// script.
	/// </summary>
	private static readonly HashSet<string> BlocksNotKept = new(StringComparer.OrdinalIgnoreCase)
	{
		"available_trigger",
	};

	/// <summary>A table of kinds of brigade, each with a number: <see cref="CSubUnitType.ExtraAmphibiousDefence"/>.</summary>
	public const string ExtraAmphibiousDefence = "extra_amphibious_defence";

	/// <param name="terrains">The names of the terrains, each of which a type may have a block for.</param>
	public static List<CSubUnitType> Read(CDirectorySettings directories, IEnumerable<string> terrains,
		Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		bool cutToThree = Rules.CRulesReader.Has(directories, Sim.Rules.EFix.UnitFigureDecimals);
		// What a unit's file says the unit is to the AI is read for an enhanced game alone (units.md, section 10.1).
		bool enhanced = Rules.CRulesReader.IsEnhanced(directories);
		var adjusters = new HashSet<string>(Circumstances, StringComparer.OrdinalIgnoreCase);
		adjusters.UnionWith(terrains);

		var types = new List<CSubUnitType>();
		var fileOf = new Dictionary<CSubUnitType, string>();
		var firstAt = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		// Each kind of brigade an extra_amphibious_defence names, where it is named, checked once every type is read.
		var amphibious = new List<(CSubUnitType Type, string File, ClausewitzNode Brigade)>();

		// Each fault said once at its file and line, in the files' order (logs.md, section 4).
		var reported = new HashSet<string>(StringComparer.Ordinal);
		void Report(string file, int line, string message)
		{
			string located = CDiagnostics.Located(file, line, message);
			if (reported.Add(located))
			{
				warn(located);
			}
		}

		foreach (string file in directories.ListFiles(TypeDirectory, "*.txt"))
		{
			ClausewitzNode root;
			try
			{
				root = ClausewitzParser.ParseFile(file);
			}
			catch (IOException e)
			{
				warn(CDiagnostics.Located(file, 0, $"could not be read: {e.Message}"));
				continue;
			}

			foreach (ClausewitzNode block in root.Children)
			{
				if (block.Key is null || !block.IsBlock)
				{
					continue;
				}
				if (firstAt.TryGetValue(block.Key, out string? first))
				{
					Report(file, block.Line, $"unit type '{block.Key}' is declared again; the first declaration, at {first}, stands");
					continue;
				}
				firstAt[block.Key] = $"{file}:{block.Line}";
				if (!TryParseBranch(block.GetString("type"), out EUnitBranch branch))
				{
					Report(file, block.Get("type")?.Line ?? block.Line,
						$"unit type '{block.Key}' has no type of land, naval or air and was left out");
					continue;
				}

				var type = new CSubUnitType(block.Key, branch)
				{
					Sprite = block.GetString("sprite"),
					UnitGroup = block.GetString("unit_group"),
					OnCompletion = block.GetString("on_completion"),
				};
				void NotNumber(ClausewitzNode figure, string text) =>
					Report(file, figure.Line, $"{text} is a figure of a unit type that is no number and was ignored");
				CSubUnitStatsReader.Read(block, type.Stats, Statistics.Contains, adjusters.Contains,
					entry => ReadOther(type, entry, file, amphibious,
						other => Report(file, other.Line, $"{type.Key}: '{(other.IsBlock ? other.Key + " { }" : other.Key)}' is a key of a unit type that is not understood"),
						NotNumber, enhanced, (at, message) => Report(file, at.Line, $"{type.Key}: {message}")),
					NotNumber, cutToThree);
				types.Add(type);
				fileOf[type] = file;
			}
		}
		NumberInDatabaseOrder(types, fileOf);
		ReportUnknownBrigades(types, amphibious, Report);

		if (types.Count == 0)
		{
			warn($"no unit types were found under '{TypeDirectory}'");
		}
		return types;
	}

	/// <summary>
	/// Numbers the types as the original's database holds them: the files of each folder searched together, the lower
	/// layer's first as the files are listed, but in the byte order of their names - upper case before lower, where
	/// the listing ignores case - and a file's types in its order. See <c>docs/mechanics/savegame.md</c>, section 7.
	/// </summary>
	private static void NumberInDatabaseOrder(List<CSubUnitType> types, Dictionary<CSubUnitType, string> fileOf)
	{
		var files = new List<string>();
		foreach (CSubUnitType type in types)
		{
			if (files.Count == 0 || files[^1] != fileOf[type])
			{
				files.Add(fileOf[type]);
			}
		}
		// The listing keeps each folder's files together; within a folder the names are put in byte order.
		var ordered = new List<string>();
		int start = 0;
		while (start < files.Count)
		{
			string folder = Path.GetDirectoryName(files[start]) ?? "";
			int end = start;
			while (end < files.Count && (Path.GetDirectoryName(files[end]) ?? "") == folder)
			{
				end++;
			}
			List<string> run = files.GetRange(start, end - start);
			run.Sort((a, b) => string.CompareOrdinal(Path.GetFileName(a), Path.GetFileName(b)));
			ordered.AddRange(run);
			start = end;
		}
		int index = 0;
		foreach (string file in ordered)
		{
			foreach (CSubUnitType type in types)
			{
				if (fileOf[type] == file)
				{
					type.DatabaseIndex = ++index;
				}
			}
		}
	}

	/// <summary>
	/// Ours: a kind of brigade named in a type's <c>extra_amphibious_defence</c> that no type is, reported. What the
	/// original does with one was not read; it keeps the names as written and looks them up after the files are read.
	/// </summary>
	private static void ReportUnknownBrigades(List<CSubUnitType> types,
		List<(CSubUnitType Type, string File, ClausewitzNode Brigade)> amphibious, Action<string, int, string> report)
	{
		var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CSubUnitType type in types)
		{
			names.Add(type.Key);
		}
		foreach ((CSubUnitType type, string file, ClausewitzNode brigade) in amphibious)
		{
			if (!names.Contains(brigade.Key!))
			{
				report(file, brigade.Line, $"{type.Key}: {brigade.Key} in {ExtraAmphibiousDefence} is no unit type");
			}
		}
	}

	private static void ReadOther(CSubUnitType type, ClausewitzNode entry, string file,
		List<(CSubUnitType Type, string File, ClausewitzNode Brigade)> amphibious, Action<ClausewitzNode> unknownKey,
		Action<ClausewitzNode, string> notNumber, bool enhanced, Action<ClausewitzNode, string> fault)
	{
		string key = entry.Key!;
		if (key.StartsWith(DeclarationPrefix, StringComparison.OrdinalIgnoreCase))
		{
			ReadDeclaration(type, entry, enhanced, unknownKey, fault);
		}
		else if (entry.IsBlock && key.Equals(ExtraAmphibiousDefence, StringComparison.OrdinalIgnoreCase))
		{
			// Every key a kind of brigade and its number, a name written twice keeping the last.
			foreach (ClausewitzNode brigade in entry.Children)
			{
				if (brigade.Key is null)
				{
					continue;
				}
				if (!brigade.IsBlock && CFixedPoint.TryParse(brigade.Value, out CFixedPoint value))
				{
					type.ExtraAmphibiousDefence[brigade.Key] = value;
					amphibious.Add((type, file, brigade));
				}
				else
				{
					notNumber(brigade, $"{type.Key}.{ExtraAmphibiousDefence}.{brigade.Key}");
				}
			}
		}
		else if (!entry.IsBlock && Flags.Contains(key))
		{
			type.Flags[key] = entry.Value!.Equals("yes", StringComparison.OrdinalIgnoreCase);
		}
		else if (entry.IsBlock && key.Equals("usable_by", StringComparison.OrdinalIgnoreCase))
		{
			foreach (ClausewitzNode tag in entry.Children)
			{
				if (tag.Value is { Length: > 0 } value)
				{
					type.UsableBy.Add(value);
				}
			}
		}
		else if (key.Equals("type", StringComparison.OrdinalIgnoreCase)
			|| key.Equals("sprite", StringComparison.OrdinalIgnoreCase)
			|| key.Equals("unit_group", StringComparison.OrdinalIgnoreCase)
			|| key.Equals("on_completion", StringComparison.OrdinalIgnoreCase)
			|| (entry.IsBlock && BlocksNotKept.Contains(key)))
		{
			// Taken where the type was made, or read and not kept.
		}
		else
		{
			unknownKey(entry);
		}
	}

	/// <summary>What every key of this engine's own in a unit's file begins with.</summary>
	public const string DeclarationPrefix = "openhoi_";

	/// <summary>
	/// One key of this engine's own in a unit's file - what the unit is to the AI (<c>docs/mechanics/units.md</c>,
	/// section 10.1). Each is a single value, a block being what the original cannot step over in a unit's file; in a
	/// game that is not an enhanced one every such key is reported and does nothing.
	/// </summary>
	private static void ReadDeclaration(CSubUnitType type, ClausewitzNode entry, bool enhanced, Action<ClausewitzNode> unknownKey,
		Action<ClausewitzNode, string> fault)
	{
		string key = entry.Key!;
		bool countsAs = key.Equals(CNamedTypes.CountsAsKey, StringComparison.OrdinalIgnoreCase);
		bool standard = key.Equals(CNamedTypes.StandardKey, StringComparison.OrdinalIgnoreCase);
		bool garrison = key.Equals(Sim.Agents.CUnitRatings.GarrisonRatingKey, StringComparison.OrdinalIgnoreCase);
		bool invasion = key.Equals(Sim.Agents.CUnitRatings.InvasionRatingKey, StringComparison.OrdinalIgnoreCase);
		bool attachment = key.Equals(CAttachments.Key, StringComparison.OrdinalIgnoreCase);
		EAiWant? want = CAiWants.OfKey(key);
		if (!countsAs && !standard && !garrison && !invasion && !attachment && want is null)
		{
			unknownKey(entry);
			return;
		}
		if (!enhanced)
		{
			fault(entry, $"'{key}' is read in an enhanced game alone, and no layer has {Rules.CRulesReader.FileName}: it was ignored");
			return;
		}
		if (entry.IsBlock || entry.Value is not { Length: > 0 } value)
		{
			fault(entry, $"'{key}' takes one value and was ignored");
			return;
		}
		if (want is { } wanted)
		{
			if (!int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int preference))
			{
				fault(entry, $"'{key} = {value}' is no whole number and was ignored");
			}
			else if (CAiWants.Branch(wanted) != type.Branch)
			{
				fault(entry, $"'{key}' is a want of another of land, sea and air than the unit's own and was ignored");
			}
			else
			{
				(type.AiPreferences ??= new Dictionary<EAiWant, int>())[wanted] = preference;
			}
		}
		else if (countsAs)
		{
			if (CNamedTypes.Of(value) is not { } named)
			{
				fault(entry, $"'{key} = {value}' names none of the original's named unit types and was ignored");
			}
			else if (CNamedTypes.Branch(named) != type.Branch)
			{
				fault(entry, $"'{key} = {value}' names a type of another of land, sea and air than the unit's own and was ignored");
			}
			else
			{
				type.Named = named;
			}
		}
		else if (standard || attachment)
		{
			if (value.Equals("yes", StringComparison.OrdinalIgnoreCase))
			{
				if (standard)
				{
					type.IsStandard = true;
				}
				else
				{
					type.IsAttachment = true;
				}
			}
			else if (!value.Equals("no", StringComparison.OrdinalIgnoreCase))
			{
				fault(entry, $"'{key} = {value}' is neither yes nor no and was ignored");
			}
		}
		else if (garrison)
		{
			if (int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int rating))
			{
				type.GarrisonRating = rating;
			}
			else
			{
				fault(entry, $"'{key} = {value}' is no whole number and was ignored");
			}
		}
		else if (CFixedPoint.TryParse(value, out CFixedPoint rating))
		{
			type.InvasionRating = rating;
		}
		else
		{
			fault(entry, $"'{key} = {value}' is no number and was ignored");
		}
	}

	private static bool TryParseBranch(string text, out EUnitBranch branch)
	{
		if (text.Equals("land", StringComparison.OrdinalIgnoreCase))
		{
			branch = EUnitBranch.Land;
			return true;
		}
		if (text.Equals("naval", StringComparison.OrdinalIgnoreCase))
		{
			branch = EUnitBranch.Naval;
			return true;
		}
		branch = EUnitBranch.Air;
		return text.Equals("air", StringComparison.OrdinalIgnoreCase);
	}
}
