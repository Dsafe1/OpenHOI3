using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Definitions;

/// <summary>
/// An enhanced game's <c>common/openhoi/technology_conditions.txt</c>, a file of ours the original never opens: under a
/// technology's name, unit types it changes only while a condition holds for the country. A block of a technology's
/// own file would not do - the original reads an unknown block in it as the technology's own keys and closes it early.
/// Here the figures: a block named after a unit type, read as the technology file's, its type then holding the
/// technology; and <c>text</c>, a localisation key the tooltip says above them. The <c>trigger</c> is script, read
/// later by <see cref="Script.CTechnologyConditionTriggerReader"/>. See <c>docs/mechanics/research.md</c>, section 12.
/// </summary>
public static class CTechnologyConditionReader
{
	public const string File = "common/openhoi/technology_conditions.txt";

	public static void ReadEffects(CDirectorySettings directories, IEnumerable<CTechnology> technologies,
		IReadOnlyDictionary<string, CSubUnitType> unitTypes, IEnumerable<string>? terrains, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return;
		}
		string path = directories.Resolve(File);
		if (!System.IO.File.Exists(path))
		{
			return;
		}
		ClausewitzNode root;
		try
		{
			root = ClausewitzParser.ParseFile(path);
		}
		catch (Exception e)
		{
			warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			return;
		}
		Read(root, technologies, unitTypes, terrains, warn, path,
			Rules.CRulesReader.Has(directories, Sim.Rules.EFix.TechRepairCost),
			Rules.CRulesReader.Has(directories, Sim.Rules.EFix.UnitFigureDecimals));
	}

	/// <summary>The file already parsed; the two flags as the technology reader takes them from the rules.</summary>
	public static void Read(ClausewitzNode root, IEnumerable<CTechnology> technologies,
		IReadOnlyDictionary<string, CSubUnitType> unitTypes, IEnumerable<string>? terrains, Action<string> warn,
		string file = File, bool addsRepairCost = false, bool cutToThree = false)
	{
		var byName = new Dictionary<string, CTechnology>(StringComparer.OrdinalIgnoreCase);
		foreach (CTechnology technology in technologies)
		{
			byName.TryAdd(technology.Name, technology);
		}
		var adjusters = new HashSet<string>(CSubUnitTypeReader.Circumstances, StringComparer.OrdinalIgnoreCase);
		adjusters.UnionWith(terrains ?? Array.Empty<string>());
		foreach (ClausewitzNode block in root.Children)
		{
			if (block.Key is null || !block.IsBlock)
			{
				continue;
			}
			if (!byName.TryGetValue(block.Key, out CTechnology? technology))
			{
				warn(CDiagnostics.Located(file, block.Line, $"'{block.Key}' is no technology"));
				continue;
			}
			foreach (ClausewitzNode entry in block.Children)
			{
				if (entry.Key is null)
				{
					continue;
				}
				if (entry.Key.Equals("trigger", StringComparison.OrdinalIgnoreCase) && entry.IsBlock)
				{
					continue;
				}
				if (entry.Key.Equals("text", StringComparison.OrdinalIgnoreCase) && !entry.IsBlock)
				{
					technology.UnitConditionText = entry.Value ?? "";
					continue;
				}
				if (!entry.IsBlock || !unitTypes.TryGetValue(entry.Key, out CSubUnitType? type))
				{
					warn(CDiagnostics.Located(file, entry.Line, $"{block.Key}: '{entry.Key}' is a key that is not understood"));
					continue;
				}
				if (technology.UnitEffects.ContainsKey(type.Key) && !technology.ConditionalTypes.Contains(type.Key))
				{
					warn(CDiagnostics.Located(file, entry.Line,
						$"{block.Key}: '{entry.Key}' is a type the technology's own file already changes, and was passed over"));
					continue;
				}
				if (!technology.UnitEffects.TryGetValue(type.Key, out CSubUnitStats? stats))
				{
					technology.UnitEffects[type.Key] = stats = new CSubUnitStats { AddsRepairCost = addsRepairCost };
					type.Technologies.Add(technology);
					technology.ConditionalTypes.Add(type.Key);
				}
				CSubUnitStatsReader.Read(entry, stats, CSubUnitTypeReader.IsStatistic, adjusters.Contains,
					other => warn(CDiagnostics.Located(file, other.Line, $"{block.Key}: {entry.Key}: " +
						$"'{(other.IsBlock ? other.Key + " { }" : other.Key)}' is a key a technology gives a unit type that is not understood")),
					(figure, text) => warn(CDiagnostics.Located(file, figure.Line, $"{block.Key}: {text} is no number and was ignored")),
					cutToThree);
			}
		}
	}
}
