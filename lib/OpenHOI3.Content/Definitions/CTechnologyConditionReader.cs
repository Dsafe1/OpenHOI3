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
/// technology; and <c>text</c>, a localisation key the tooltip says above them. Or a block of the mod's own name that
/// several technologies share, its <c>technologies</c> a list of them. The <c>trigger</c> is script, read later by
/// <see cref="Script.CTechnologyConditionTriggerReader"/>. See <c>docs/mechanics/research.md</c>, section 12.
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
		var reading = new CReading(unitTypes, adjusters, warn, file, addsRepairCost, cutToThree);
		foreach (ClausewitzNode block in root.Children)
		{
			if (block.Key is null || !block.IsBlock)
			{
				continue;
			}
			if (Child(block, "technologies") is { IsBlock: true } list)
			{
				ReadShared(block, list, byName, reading);
				continue;
			}
			if (!byName.TryGetValue(block.Key, out CTechnology? technology))
			{
				warn(CDiagnostics.Located(file, block.Line, $"'{block.Key}' is no technology"));
				continue;
			}
			if (!reading.Claim(technology, block))
			{
				continue;
			}
			foreach (ClausewitzNode entry in block.Children)
			{
				if (entry.Key is null || IsHeader(entry))
				{
					continue;
				}
				if (!entry.IsBlock || !unitTypes.TryGetValue(entry.Key, out CSubUnitType? type))
				{
					warn(CDiagnostics.Located(file, entry.Line, $"{block.Key}: '{entry.Key}' is a key that is not understood"));
					continue;
				}
				if (reading.Figures(technology, type, block, entry) is { } stats)
				{
					reading.ReadFigures(block, entry, stats);
				}
			}
		}
	}

	/// <summary>
	/// A block several technologies share, under a name of the mod's: <c>technologies</c> lists them; each unit type of
	/// <c>types</c> is given what each technology gives the type <c>like</c> names, and a type's own block its figures for
	/// every one of them.
	/// </summary>
	private static void ReadShared(ClausewitzNode block, ClausewitzNode list, Dictionary<string, CTechnology> byName,
		CReading reading)
	{
		string file = reading.FileName;
		var members = new List<CTechnology>();
		foreach (string name in Words(list))
		{
			if (!byName.TryGetValue(name, out CTechnology? technology))
			{
				reading.Warn(CDiagnostics.Located(file, list.Line, $"{block.Key}: '{name}' is no technology"));
			}
			else if (reading.Claim(technology, block))
			{
				members.Add(technology);
			}
		}
		string? like = Child(block, "like") is { IsBlock: false } likeNode ? likeNode.Value : null;
		var copied = new List<CSubUnitType>();
		foreach (string name in Child(block, "types") is { IsBlock: true } types ? Words(types) : Array.Empty<string>())
		{
			if (reading.UnitTypes.TryGetValue(name, out CSubUnitType? type))
			{
				copied.Add(type);
			}
			else
			{
				reading.Warn(CDiagnostics.Located(file, block.Line, $"{block.Key}: '{name}' is no unit type"));
			}
		}
		if (copied.Count > 0 && like is null)
		{
			reading.Warn(CDiagnostics.Located(file, block.Line, $"{block.Key}: 'types' with no 'like' gives nothing"));
		}
		foreach (CTechnology technology in members)
		{
			if (like is not null && copied.Count > 0)
			{
				if (!technology.UnitEffects.TryGetValue(like, out CSubUnitStats? source) || technology.ConditionalTypes.Contains(like))
				{
					reading.Warn(CDiagnostics.Located(file, block.Line,
						$"{block.Key}: {technology.Name} gives '{like}' nothing in its own file, so nothing is copied"));
				}
				else
				{
					foreach (CSubUnitType type in copied)
					{
						reading.Figures(technology, type, block, block)?.CopyFrom(source);
					}
				}
			}
			foreach (ClausewitzNode entry in block.Children)
			{
				if (entry.Key is null || IsHeader(entry) || IsShared(entry))
				{
					continue;
				}
				if (!entry.IsBlock || !reading.UnitTypes.TryGetValue(entry.Key, out CSubUnitType? type))
				{
					if (technology == members[0])
					{
						reading.Warn(CDiagnostics.Located(file, entry.Line, $"{block.Key}: '{entry.Key}' is a key that is not understood"));
					}
					continue;
				}
				if (reading.Figures(technology, type, block, entry) is { } stats)
				{
					reading.ReadFigures(block, entry, stats);
				}
			}
		}
	}

	private static bool IsHeader(ClausewitzNode entry) =>
		(entry.Key!.Equals("trigger", StringComparison.OrdinalIgnoreCase) && entry.IsBlock)
		|| (entry.Key.Equals("text", StringComparison.OrdinalIgnoreCase) && !entry.IsBlock);

	private static bool IsShared(ClausewitzNode entry) =>
		entry.Key!.Equals("technologies", StringComparison.OrdinalIgnoreCase)
		|| entry.Key.Equals("types", StringComparison.OrdinalIgnoreCase)
		|| entry.Key.Equals("like", StringComparison.OrdinalIgnoreCase);

	private static ClausewitzNode? Child(ClausewitzNode block, string key)
	{
		foreach (ClausewitzNode child in block.Children)
		{
			if (child.Key is not null && child.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
			{
				return child;
			}
		}
		return null;
	}

	/// <summary>What the reading of one file carries from block to block.</summary>
	private sealed class CReading
	{
		private readonly HashSet<string> _adjusters;
		private readonly bool _addsRepairCost;
		private readonly bool _cutToThree;
		private readonly Dictionary<CTechnology, string> _claimed = new();

		public CReading(IReadOnlyDictionary<string, CSubUnitType> unitTypes, HashSet<string> adjusters, Action<string> warn,
			string file, bool addsRepairCost, bool cutToThree)
		{
			UnitTypes = unitTypes;
			_adjusters = adjusters;
			Warn = warn;
			FileName = file;
			_addsRepairCost = addsRepairCost;
			_cutToThree = cutToThree;
		}

		public IReadOnlyDictionary<string, CSubUnitType> UnitTypes { get; }
		public Action<string> Warn { get; }
		public string FileName { get; }

		/// <summary>
		/// The technology's condition taken from this block - its <c>text</c> and, for the trigger's reader, the block's
		/// name; false, said, for a technology another block has already taken, one condition being all it may have.
		/// </summary>
		public bool Claim(CTechnology technology, ClausewitzNode block)
		{
			if (_claimed.TryGetValue(technology, out string? other))
			{
				Warn(CDiagnostics.Located(FileName, block.Line,
					$"{block.Key}: {technology.Name} already has its condition from '{other}', and was passed over"));
				return false;
			}
			_claimed[technology] = block.Key!;
			technology.UnitConditionBlock = block.Key!;
			if (Child(block, "text") is { IsBlock: false } text)
			{
				technology.UnitConditionText = text.Value ?? "";
			}
			return true;
		}

		/// <summary>
		/// The figures the technology gives a type under its condition, made and the type given the technology the first
		/// time; null, said, for a type the technology's own file already changes.
		/// </summary>
		public CSubUnitStats? Figures(CTechnology technology, CSubUnitType type, ClausewitzNode block, ClausewitzNode entry)
		{
			if (technology.UnitEffects.ContainsKey(type.Key) && !technology.ConditionalTypes.Contains(type.Key))
			{
				Warn(CDiagnostics.Located(FileName, entry.Line,
					$"{block.Key}: '{type.Key}' is a type {technology.Name}'s own file already changes, and was passed over"));
				return null;
			}
			if (!technology.UnitEffects.TryGetValue(type.Key, out CSubUnitStats? stats))
			{
				technology.UnitEffects[type.Key] = stats = new CSubUnitStats { AddsRepairCost = _addsRepairCost };
				type.Technologies.Add(technology);
				technology.ConditionalTypes.Add(type.Key);
			}
			return stats;
		}

		/// <summary>A type's block of figures, read as a technology file's is.</summary>
		public void ReadFigures(ClausewitzNode block, ClausewitzNode entry, CSubUnitStats stats)
		{
			CSubUnitStatsReader.Read(entry, stats, CSubUnitTypeReader.IsStatistic, _adjusters.Contains,
				other => Warn(CDiagnostics.Located(FileName, other.Line, $"{block.Key}: {entry.Key}: " +
					$"'{(other.IsBlock ? other.Key + " { }" : other.Key)}' is a key a technology gives a unit type that is not understood")),
				(figure, text) => Warn(CDiagnostics.Located(FileName, figure.Line, $"{block.Key}: {text} is no number and was ignored")),
				_cutToThree);
		}
	}

	/// <summary>The bare words of a list such as <c>{ a b c }</c>.</summary>
	private static IEnumerable<string> Words(ClausewitzNode list)
	{
		foreach (ClausewitzNode child in list.Children)
		{
			if (child.Key is null && child.Value is { Length: > 0 } word)
			{
				yield return word;
			}
		}
	}
}
