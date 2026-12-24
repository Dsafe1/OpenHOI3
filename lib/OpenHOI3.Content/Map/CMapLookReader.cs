using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Content.Map;

/// <summary>
/// Reads a mod's <c>interface/openhoi/maplook.txt</c> (<c>docs/mechanics/mapdraw.md</c>, section 9): in an enhanced
/// game alone, its <c>map_look</c> from the frontmost layer whose file has one. A key the engine does not know is
/// reported and passed over.
/// </summary>
public static class CMapLookReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/maplook.txt";

	public const string LookKey = "map_look";

	/// <summary>The block of the look that says how the unit counters move (<see cref="CCounterMotionLook"/>).</summary>
	public const string CounterMotionKey = "openhoi_counter_motion";

	public static CMapLook Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CMapLook.None;
		}
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				if (Read(ClausewitzParser.ParseFile(path), path, warn) is { } look)
				{
					return look;
				}
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return CMapLook.None;
	}

	/// <summary>One file's text. For tests, which have no folder.</summary>
	public static CMapLook Parse(string text, Action<string> warn)
	{
		return Read(ClausewitzParser.Parse(text), "text", warn) ?? CMapLook.None;
	}

	/// <summary><c>country_colours = { GER = { 86 109 95 } ... }</c>: a tag and its red, green and blue, 0 to 255.</summary>
	private static IReadOnlyDictionary<string, Sim.CColor>? CountryColours(CFrontEndLookReader.CBlock block)
	{
		IReadOnlyList<ClausewitzNode> entries = block.Entries("country_colours");
		if (entries.Count == 0)
		{
			return null;
		}
		var colours = new Dictionary<string, Sim.CColor>(StringComparer.Ordinal);
		foreach (ClausewitzNode entry in entries)
		{
			List<string> figures = entry.IsBlock ? entry.Children.Where(c => c.Key is null && c.Value is not null).Select(c => c.Value!).ToList() : new();
			if (entry.Key is not { Length: 3 } tag || figures.Count != 3
				|| !figures.All(f => int.TryParse(f, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) && v is >= 0 and <= 255))
			{
				block.ReportAt(entry, $"country_colours' '{entry.Key ?? entry.Value}' is not a tag and three figures from 0 to 255");
				continue;
			}
			if (!colours.TryAdd(tag, new Sim.CColor(int.Parse(figures[0], CultureInfo.InvariantCulture) / 255f,
				int.Parse(figures[1], CultureInfo.InvariantCulture) / 255f, int.Parse(figures[2], CultureInfo.InvariantCulture) / 255f)))
			{
				block.ReportAt(entry, $"country_colours gives {tag} twice; the first is kept");
			}
		}
		return colours;
	}

	/// <summary><c>openhoi_counter_motion = { move = 0.28 turn = 0.22 fade = 0.18 touch = 0.2 way = 160 }</c>; null where it is not written.</summary>
	private static CCounterMotionLook? CounterMotion(CFrontEndLookReader.CBlock? block)
	{
		if (block is null)
		{
			return null;
		}
		var motion = new CCounterMotionLook(block.Float("move", 0f, 0f, 2f), block.Float("turn", 0f, 0f, 2f),
			block.Float("fade", 0f, 0f, 2f), block.Float("touch", 0f, 0f, 2f), block.Float("way", 160f, 0f, 5000f));
		block.Done();
		return motion;
	}

	private static CMapLook? Read(ClausewitzNode root, string file, Action<string> warn)
	{
		CMapLook? look = null;
		foreach (ClausewitzNode node in root.Children)
		{
			if (node.Key?.Equals(LookKey, StringComparison.OrdinalIgnoreCase) == true && node.IsBlock && look is null)
			{
				var block = new CFrontEndLookReader.CBlock(node, file, warn);
				look = new CMapLook(block.Bool("near_at_every_height", false),
					block.Has("border_cutoff") ? block.Float("border_cutoff", 500f, 0f, 100000f) : null,
					CountryColours(block),
					block.Float("tilt_close", 0f, 0f, 1.1f),
					block.Float("tilt_from", 300f, 0f, 100000f),
					block.Float("tilt_to", 60f, 0f, 100000f),
					block.Bool("day_night", false),
					(block.Float("globe_greenwich", 0f, -100000f, 100000f), block.Float("globe_equator", 0f, -100000f, 100000f),
						block.Float("globe_degree_x", 1f, 0.01f, 10000f), block.Float("globe_degree_y", 1f, 0.01f, 10000f)),
					block.Float("tilt_shift", 0f, 0f, 8f),
					block.Float("vignette", 0f, 0f, 1f),
					block.Float("grain", 0f, 0f, 0.5f),
					block.Float("grade", 0f, 0f, 1f),
					block.Float("layer_fade", 0f, 0f, 5f),
					block.Float("tilt_sway", 0f, 0f, 0.5f),
					block.Float("screens_blur", 0f, 0f, 8f),
					block.Float("screens_dark", 0f, 0f, 1f),
					block.Float("turn_sway", 0f, 0f, 0.6f),
					CounterMotion(block.Block(CounterMotionKey)));
				block.Done();
				continue;
			}
			warn(CDiagnostics.Located(file, node.Line, $"'{node.Key ?? node.Value}' is not read in {FileName}: it holds one {LookKey}"));
		}
		return look;
	}
}
