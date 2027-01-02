using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Content.Map;

/// <summary>
/// Reads a mod's <c>interface/openhoi/maplook.txt</c> (<c>docs/mechanics/mapdraw.md</c>, section 9): in an enhanced
/// game alone, its <c>map_look</c> from the frontmost layer whose file has one, and those of the themes of its declared
/// interface, each laid over it (<see cref="CMapLooks"/>). A key the engine does not know is reported and passed over.
/// </summary>
public static class CMapLookReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/maplook.txt";

	public const string LookKey = "map_look";

	/// <summary>The block of the look that says how the unit counters move (<see cref="CCounterMotionLook"/>).</summary>
	public const string CounterMotionKey = "openhoi_counter_motion";

	/// <summary>The block of the look that says how the battles show on the map (<see cref="CBattleEffectsLook"/>).</summary>
	public const string BattleEffectsKey = "openhoi_battle_effects";

	/// <summary>The key of a further <c>map_look</c> that says which theme of the declared interface it is for.</summary>
	public const string ThemeKey = "theme";

	/// <summary>What an effect's parameter given a figure by the look is named with, as every name of this engine's in an effect file.</summary>
	public const string FigurePrefix = "Openhoi";

	/// <summary>The parameters so named that the engine itself sets.</summary>
	private static readonly HashSet<string> EnginesOwn = new(StringComparer.Ordinal)
	{
		"OpenhoiTime", "OpenhoiSun", "OpenhoiGlobe", "OpenhoiPolitical", "OpenhoiFieldsFresh", "OpenhoiLightShare", "OpenhoiFill",
	};

	/// <summary>
	/// The looks of the mod's file: the plain one from the frontmost layer whose file has one, and each theme's from the
	/// frontmost whose file has one for it, so that a mod laid over another may bring a theme's map alone.
	/// </summary>
	public static CMapLooks Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CMapLooks.None;
		}
		var files = new List<CBlocks>();
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				files.Add(Blocks(ClausewitzParser.ParseFile(path), path, warn));
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return Looks(files, warn);
	}

	/// <summary>One file's text. For tests, which have no folder.</summary>
	public static CMapLooks ParseAll(string text, Action<string> warn)
	{
		return Looks(new[] { Blocks(ClausewitzParser.Parse(text), "text", warn) }, warn);
	}

	/// <summary>The look of one file's text under no theme. For tests.</summary>
	public static CMapLook Parse(string text, Action<string> warn) => ParseAll(text, warn).Plain;

	/// <summary>A file's blocks: the plain one, and each theme's by its name.</summary>
	private sealed record CBlocks(string File, ClausewitzNode? Plain, Dictionary<string, ClausewitzNode> Themes);

	private static CBlocks Blocks(ClausewitzNode root, string file, Action<string> warn)
	{
		ClausewitzNode? plain = null;
		var themes = new Dictionary<string, ClausewitzNode>(StringComparer.OrdinalIgnoreCase);
		foreach (ClausewitzNode node in root.Children)
		{
			if (node.Key?.Equals(LookKey, StringComparison.OrdinalIgnoreCase) != true || !node.IsBlock)
			{
				warn(CDiagnostics.Located(file, node.Line, $"'{node.Key ?? node.Value}' is not read in {FileName}: it holds {LookKey} alone"));
			}
			else if (node.Get(ThemeKey)?.Value is { Length: > 0 } theme)
			{
				if (!themes.TryAdd(theme, node))
				{
					warn(CDiagnostics.Located(file, node.Line, $"a second {LookKey} for the theme '{theme}' is not read"));
				}
			}
			else if (plain is null)
			{
				plain = node;
			}
			else
			{
				warn(CDiagnostics.Located(file, node.Line, $"a second {LookKey} is not read: a further one names the {ThemeKey} it is for"));
			}
		}
		return new CBlocks(file, plain, themes);
	}

	/// <summary>The blocks of every layer's file, the frontmost first, as looks: each read once now, its faults told once.</summary>
	private static CMapLooks Looks(IReadOnlyList<CBlocks> files, Action<string> warn)
	{
		CMapLook plain = files.FirstOrDefault(f => f.Plain is not null) is { } file ? Look(file.Plain!, file.File, CMapLook.None, warn) : CMapLook.None;
		var themes = new Dictionary<string, Func<CMapLook, CMapLook>>(StringComparer.OrdinalIgnoreCase);
		foreach (CBlocks layer in files)
		{
			foreach ((string theme, ClausewitzNode node) in layer.Themes)
			{
				if (themes.TryAdd(theme, over => Look(node, layer.File, over, _ => { })))
				{
					Look(node, layer.File, plain, warn);
				}
			}
		}
		return new CMapLooks(plain, themes);
	}

	/// <summary><c>country_colours = { GER = { 86 109 95 } ... }</c>: a tag and its red, green and blue, 0 to 255.</summary>
	private static IReadOnlyDictionary<string, Sim.CColor>? CountryColours(CFrontEndLookReader.CBlock block, IReadOnlyDictionary<string, Sim.CColor>? over)
	{
		IReadOnlyList<ClausewitzNode> entries = block.Entries("country_colours");
		if (entries.Count == 0)
		{
			return over;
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
		// Laid over another look's, country by country.
		foreach ((string tag, Sim.CColor colour) in over ?? new Dictionary<string, Sim.CColor>())
		{
			colours.TryAdd(tag, colour);
		}
		return colours;
	}

	/// <summary>
	/// <c>effect_figures = { OpenhoiSeaDeep = { 0.05 0.07 0.07 } OpenhoiInner = 0.5 }</c>: a parameter of the map's effect files and
	/// its one to four figures, laid over another look's.
	/// </summary>
	private static IReadOnlyDictionary<string, IReadOnlyList<float>> EffectFigures(CFrontEndLookReader.CBlock block,
		IReadOnlyDictionary<string, IReadOnlyList<float>> over)
	{
		IReadOnlyList<ClausewitzNode> entries = block.Entries("effect_figures");
		if (entries.Count == 0)
		{
			return over;
		}
		var figures = new Dictionary<string, IReadOnlyList<float>>(StringComparer.Ordinal);
		foreach (ClausewitzNode entry in entries)
		{
			if (entry.Key is not { } name || !name.StartsWith(FigurePrefix, StringComparison.Ordinal) || EnginesOwn.Contains(name))
			{
				block.ReportAt(entry, $"effect_figures' '{entry.Key ?? entry.Value}' is not a parameter a mod may set: its name begins with "
					+ $"{FigurePrefix} and is none of {string.Join(", ", EnginesOwn)}");
				continue;
			}
			List<string?> written = entry.IsBlock ? entry.Children.Select(c => c.Key is null ? c.Value : null).ToList() : new() { entry.Value };
			var values = new List<float>();
			foreach (string? text in written)
			{
				if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) && float.IsFinite(value))
				{
					values.Add(value);
				}
			}
			if (values.Count != written.Count || values.Count is < 1 or > 4)
			{
				block.ReportAt(entry, $"effect_figures' {name} is one figure, or two to four in braces");
			}
			else if (!figures.TryAdd(name, values))
			{
				block.ReportAt(entry, $"effect_figures gives {name} twice; the first is kept");
			}
		}
		foreach ((string name, IReadOnlyList<float> values) in over)
		{
			figures.TryAdd(name, values);
		}
		return figures;
	}

	/// <summary><c>lamp = { allies = 0.7 seen = 0.35 spread = 16 time = 0.6 nobody = 1 }</c>; the look's it is laid over where it is not written.</summary>
	private static CMapLampLook? Lamp(CFrontEndLookReader.CBlock? block, CMapLampLook? over)
	{
		if (block is null)
		{
			return over;
		}
		over ??= new CMapLampLook();
		var lamp = new CMapLampLook(block.Float("allies", over.Allies, 0f, 1f), block.Float("seen", over.Seen, 0f, 1f),
			block.Float("spread", over.Spread, 0f, 200f), block.Float("time", over.Time, 0f, 10f), block.Float("nobody", over.Nobody, 0f, 1f));
		block.Done();
		return lamp;
	}

	/// <summary><c>minimap = { dark = { 0.1 0.09 0.06 } light = { 0.8 0.75 0.6 } }</c>.</summary>
	private static (Vector3 Dark, Vector3 Light)? Minimap(CFrontEndLookReader.CBlock? block, (Vector3 Dark, Vector3 Light)? over)
	{
		if (block is null)
		{
			return over;
		}
		(Vector3 dark, Vector3 light) = over ?? (Vector3.Zero, Vector3.One);
		var minimap = (block.Triple("dark", dark, 0f, 1f), block.Triple("light", light, 0f, 1f));
		block.Done();
		return minimap;
	}

	/// <summary><c>openhoi_counter_motion = { move = 0.28 turn = 0.22 fade = 0.18 appear = 0.3 touch = 0.2 way = 160 }</c>; null where it is not written.</summary>
	private static CCounterMotionLook? CounterMotion(CFrontEndLookReader.CBlock? block, CCounterMotionLook? over)
	{
		if (block is null)
		{
			return over;
		}
		over ??= CCounterMotionLook.None;
		var motion = new CCounterMotionLook(block.Float("move", over.Move, 0f, 2f), block.Float("turn", over.Turn, 0f, 2f),
			block.Float("fade", over.Fade, 0f, 2f), block.Float("touch", over.Touch, 0f, 2f), block.Float("way", over.Way, 0f, 5000f),
			block.Float("appear", over.Appear, 0f, 2f));
		block.Done();
		return motion;
	}

	/// <summary>
	/// <c>openhoi_battle_effects = { most = 24 light_day = 0.5 light_night = 1 smoke = 1 paused = 0.5 fire = { 1 0.56 0.2 } ... }</c>;
	/// null where it is not written.
	/// </summary>
	private static CBattleEffectsLook? BattleEffects(CFrontEndLookReader.CBlock? block, CBattleEffectsLook? over)
	{
		if (block is null)
		{
			return over;
		}
		over ??= new CBattleEffectsLook();
		var look = new CBattleEffectsLook((int)block.Float("most", over.Most, 0f, CBattleEffectsLook.Greatest),
			block.Float("light_day", over.LightDay, 0f, 3f), block.Float("light_night", over.LightNight, 0f, 3f),
			block.Float("smoke", over.Smoke, 0f, 3f), block.Float("paused", over.Paused, 0f, 1f))
		{
			Fire = block.Triple("fire", over.Fire, 0f, 2f),
			Glow = block.Triple("glow", over.Glow, 0f, 2f),
			OwnTracer = block.Triple("own_tracer", over.OwnTracer, 0f, 2f),
			EnemyTracer = block.Triple("enemy_tracer", over.EnemyTracer, 0f, 2f),
			SmokeColour = block.Triple("smoke_colour", over.SmokeColour, 0f, 2f),
			Dust = block.Triple("dust", over.Dust, 0f, 2f),
			Water = block.Triple("water", over.Water, 0f, 2f),
		};
		block.Done();
		return look;
	}

	/// <summary>A block as a look: what it does not write is that of the look it is laid over.</summary>
	private static CMapLook Look(ClausewitzNode node, string file, CMapLook over, Action<string> warn)
	{
		var block = new CFrontEndLookReader.CBlock(node, file, warn);
		block.Text(ThemeKey, "");
		var look = new CMapLook(block.Bool("near_at_every_height", over.NearAtEveryHeight),
			block.Has("border_cutoff") ? block.Float("border_cutoff", 500f, 0f, 100000f) : over.BorderCutoff,
			CountryColours(block, over.CountryColours),
			block.Float("tilt_close", over.TiltClose, 0f, 1.1f),
			block.Float("tilt_from", over.TiltFrom, 0f, 100000f),
			block.Float("tilt_to", over.TiltTo, 0f, 100000f),
			block.Bool("day_night", over.DayNight),
			(block.Float("globe_greenwich", over.Globe.Greenwich, -100000f, 100000f), block.Float("globe_equator", over.Globe.Equator, -100000f, 100000f),
				block.Float("globe_degree_x", Degree(over.Globe.DegreeX), 0.01f, 10000f), block.Float("globe_degree_y", Degree(over.Globe.DegreeY), 0.01f, 10000f)),
			block.Float("tilt_shift", over.TiltShift, 0f, 8f),
			block.Float("vignette", over.Vignette, 0f, 1f),
			block.Float("grain", over.Grain, 0f, 0.5f),
			block.Float("grade", over.Grade, 0f, 1f),
			block.Float("layer_fade", over.LayerFade, 0f, 5f),
			block.Float("tilt_sway", over.TiltSway, 0f, 0.5f),
			block.Float("screens_blur", over.ScreensBlur, 0f, 8f),
			block.Float("screens_dark", over.ScreensDark, 0f, 1f),
			block.Float("turn_sway", over.TurnSway, 0f, 0.6f),
			CounterMotion(block.Block(CounterMotionKey), over.CounterMotion))
		{
			GradeShadows = block.Triple("grade_shadows", over.GradeShadows, 0f, 3f),
			GradeLights = block.Triple("grade_lights", over.GradeLights, 0f, 3f),
			VignetteFrom = block.Float("vignette_from", over.VignetteFrom, 0f, 0.95f),
			EffectFigures = EffectFigures(block, over.EffectFigures),
			PoliticalBorders = block.Bool("political_borders", over.PoliticalBorders),
			Lamp = Lamp(block.Block("lamp"), over.Lamp),
			NameColour = block.Has("name_colour") ? block.Triple("name_colour", Vector3.One, 0f, 1f) : over.NameColour,
			NameColourLit = block.Has("name_colour_lit") ? block.Triple("name_colour_lit", Vector3.One, 0f, 1f) : over.NameColourLit,
			ProvinceNameColour = block.Has("province_name_colour") ? block.Triple("province_name_colour", Vector3.One, 0f, 1f) : over.ProvinceNameColour,
			ProvinceNameColourLit = block.Has("province_name_colour_lit") ? block.Triple("province_name_colour_lit", Vector3.One, 0f, 1f) : over.ProvinceNameColourLit,
			ProvinceNameColourSea = block.Has("province_name_colour_sea") ? block.Triple("province_name_colour_sea", Vector3.One, 0f, 1f) : over.ProvinceNameColourSea,
			ProvinceNameEdgeSea = block.Has("province_name_edge_sea") ? block.Triple("province_name_edge_sea", Vector3.Zero, 0f, 1f) : over.ProvinceNameEdgeSea,
			Minimap = Minimap(block.Block("minimap"), over.Minimap),
			Battles = BattleEffects(block.Block(BattleEffectsKey), over.Battles),
		};
		block.Done();
		return look;

		// No look's degree is nought, and a map with none written has one a pixel wide.
		static float Degree(float given) => given > 0f ? given : 1f;
	}
}
