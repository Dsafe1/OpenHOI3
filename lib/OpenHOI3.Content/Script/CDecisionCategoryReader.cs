using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Script;

/// <summary>
/// Reads <c>interface/openhoi/decision_categories.txt</c>, the optional UI metadata file by which an enhanced game's
/// mod declares category display order, default fold state, fallback category and whether quietened decisions sink to
/// the bottom (<see cref="CDecisionCategoryConfig"/>). Category assignment itself lives on each decision via
/// <c>openhoi_category = &lt;id&gt;</c>. Placed under <c>interface/openhoi/</c> so neither the original nor either
/// checksum (<see cref="Checksum.CFileChecksum"/>, <see cref="Checksum.CPlayChecksum"/>) counts it. A faithful game
/// never reads it. What it may say:
/// <code>
/// group_quiet_at_bottom = no
/// fallback_category = misc
/// category = {
///     id = economy
///     collapsed = no
/// }
/// </code>
/// A category declared twice is one category, at the place of the first: a later <c>collapsed</c> overrides an earlier,
/// and the repeat is reported. Anything else is reported and ignored.
/// </summary>
public static class CDecisionCategoryReader
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "interface/openhoi/decision_categories.txt";

	public const string GroupQuietAtBottomKey = "group_quiet_at_bottom";
	public const string FallbackCategoryKey = "fallback_category";
	public const string CategoryKey = "category";
	public const string IdKey = "id";
	public const string CollapsedKey = "collapsed";

	/// <summary>The folders' categories: none in a faithful game, or where no layer has the file.</summary>
	public static CDecisionCategoryConfig Read(CDirectorySettings directories, bool enhanced, Action<string> warn)
	{
		if (!enhanced)
		{
			return CDecisionCategoryConfig.Empty;
		}
		string path = directories.Resolve(FileName);
		return File.Exists(path) ? Parse(ReadText(path), path, warn) : CDecisionCategoryConfig.Empty;
	}

	private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	/// <summary>Reads a category file as UTF-8 when valid, falling back to Latin-1 for legacy-encoded mod files.</summary>
	private static string ReadText(string path)
	{
		byte[] bytes = File.ReadAllBytes(path);
		try
		{
			return StrictUtf8.GetString(bytes);
		}
		catch (DecoderFallbackException)
		{
			return Encoding.Latin1.GetString(bytes);
		}
	}

	/// <summary>The categories a file's text gives.</summary>
	public static CDecisionCategoryConfig Parse(string text, string source, Action<string> warn)
	{
		if (text.Length > 0 && text[0] == '\uFEFF')
		{
			text = text[1..];
		}
		return Parse(ClausewitzParser.Parse(text, source), source, warn);
	}

	/// <summary>The categories a parsed file gives; <paramref name="source"/> is where a report says it is.</summary>
	public static CDecisionCategoryConfig Parse(ClausewitzNode root, string source, Action<string> warn)
	{
		bool quietAtBottom = false;
		string? fallback = null;
		var order = new List<Builder>();
		var byId = new Dictionary<string, Builder>(StringComparer.OrdinalIgnoreCase);
		foreach (ClausewitzNode entry in root.Children)
		{
			string? key = entry.Key?.ToLowerInvariant();
			switch (key)
			{
				case GroupQuietAtBottomKey when !entry.IsBlock:
					if (YesNo(entry, source, warn) is { } yes)
					{
						quietAtBottom = yes;
					}
					break;
				case FallbackCategoryKey when !entry.IsBlock && !string.IsNullOrWhiteSpace(entry.Value):
					fallback = entry.Value.Trim();
					break;
				case CategoryKey when entry.IsBlock:
					ReadCategory(entry, source, warn, order, byId);
					break;
				default:
					warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Key ?? entry.Value}' is not a key of {FileName}; ignored"));
					break;
			}
		}

		var categories = new List<CDecisionCategoryDefinition>(order.Count);
		foreach (Builder builder in order)
		{
			categories.Add(new CDecisionCategoryDefinition(builder.Id, builder.Collapsed));
		}
		return new CDecisionCategoryConfig(categories, quietAtBottom, fallback);
	}

	private static void ReadCategory(ClausewitzNode block, string source, Action<string> warn, List<Builder> order,
		Dictionary<string, Builder> byId)
	{
		string? id = null;
		bool? collapsed = null;
		foreach (ClausewitzNode entry in block.Children)
		{
			switch (entry.Key?.ToLowerInvariant())
			{
				case IdKey when !entry.IsBlock && !string.IsNullOrWhiteSpace(entry.Value):
					id = entry.Value.Trim();
					break;
				case CollapsedKey when !entry.IsBlock:
					collapsed = YesNo(entry, source, warn) ?? collapsed;
					break;
				default:
					warn(CDiagnostics.Located(source, entry.Line,
						$"'{entry.Key ?? entry.Value}' is not a key of a {CategoryKey} in {FileName}; ignored"));
					break;
			}
		}
		if (id is null)
		{
			warn(CDiagnostics.Located(source, block.Line, $"a {CategoryKey} with no {IdKey} is ignored"));
			return;
		}

		if (byId.TryGetValue(id, out Builder? earlier))
		{
			warn(CDiagnostics.Located(source, block.Line,
				$"{CategoryKey} '{id}' is declared again; keeping its first position"));
		}
		else
		{
			earlier = new Builder(id);
			byId[id] = earlier;
			order.Add(earlier);
		}
		earlier.Collapsed = collapsed ?? earlier.Collapsed;
	}

	private static bool? YesNo(ClausewitzNode entry, string source, Action<string> warn)
	{
		if (string.Equals(entry.Value, "yes", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (string.Equals(entry.Value, "no", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Key} = {entry.Value}' takes yes or no; ignored"));
		return null;
	}

	/// <summary>A category as it is read, before a repeat of it may override its fold flag.</summary>
	private sealed class Builder
	{
		public Builder(string id)
		{
			Id = id;
		}

		public string Id { get; }

		public bool Collapsed { get; set; }
	}
}
