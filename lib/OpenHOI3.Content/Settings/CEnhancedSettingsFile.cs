using System;
using System.Globalization;
using System.IO;
using System.Text;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Settings;

/// <summary>
/// <c>openhoi_settings.txt</c> in the player's folder, beside the original's <c>settings.txt</c>: the settings an
/// enhanced game adds (<see cref="CEnhancedSettings"/>). Ours - the original never opens it - so UTF-8, and named with
/// the prefix everything of this engine's carries where it lies among the original's files. Read where a game is an
/// enhanced one, written by the game options' Apply. <c>docs/mechanics/gameoptions.md</c>, section 5. <b>One key is
/// every game's</b>, a faithful one's too: <c>window_mode</c>, the window as the player chose it - <c>fullscreen</c>,
/// <c>windowed</c> or <c>borderless</c> - read as the program starts and written only once chosen (section 3). And
/// a second: <c>ui_scale</c>, how large the interface is drawn, on the same terms. And
/// a third: <c>game_cursors</c>, the original's own cursors or the system's arrow, read as the program starts
/// and written always, and set by the game options' Video tab where a mod declares its box (cursors.md). And
/// the Wiki's: <c>wiki_theme</c>, its window and pages as <c>classic</c>, <c>light</c>, <c>dark</c> or
/// <c>army</c> - the first name of the dark, <c>material</c>, read as it - written always and set by the menu in the
/// Wiki's window (wiki.md, section 5, Themes). And the rest of the Wiki window's own: <c>wiki_font_size</c>,
/// <c>small</c>, <c>normal</c> or <c>large</c>, and <c>wiki_explanations</c>, both written always and set by its menu; and
/// <c>wiki_window</c>, where it stood and how large it was - left, top, width and height in the screen's pixels -
/// written once the player has moved or sized it (wiki.md, section 5). And <c>compress_saves</c>, a
/// save written as a zip archive of its text or as the text, in any game - where the key is missing, compressed in an
/// enhanced game and the text in any other (so decided) - written only once chosen, and set by the game
/// options' Game tab where a mod declares its box (savegame.md, section 30). And a declared interface's look,
/// <c>ui_theme</c> and <c>ui_density</c>, names the mod gives them, written only once chosen (uilanguage.md, section 18).
/// <code>
/// premonth_autosave_days = 2
/// timed_autosave_minutes = 15
/// edge_scrolling = yes
/// event_window = centre
/// popup_window = left
/// window_mode = borderless
/// ui_scale = 0.75
/// game_cursors = yes
/// wiki_theme = dark
/// wiki_font_size = normal
/// wiki_explanations = no
/// wiki_window = { 320 180 1280 720 }
/// compress_saves = yes
/// </code>
/// </summary>
public static class CEnhancedSettingsFile
{
	public const string FileName = "openhoi_settings.txt";

	private const string PreMonthKey = "premonth_autosave_days";
	private const string TimedKey = "timed_autosave_minutes";
	private const string EdgeKey = "edge_scrolling";
	private const string EventKey = "event_window";
	private const string PopupKey = "popup_window";
	private const string LegacyMapKey = "legacy_map";
	private const string WindowKeyKey = "window_key";
	private const string WindowThemeKey = "window_theme";
	private const string MapPaletteKey = "mapmode_palette";
	private const string WeatherDisplayKey = "mapmode_weather";
	private const string WindowModeKey = "window_mode";
	private const string UiScaleKey = "ui_scale";
	private const string GameCursorsKey = "game_cursors";
	private const string UiThemeKey = "ui_theme";
	private const string UiDensityKey = "ui_density";
	private const string InterfaceSwayKey = "interface_sway";
	private const string CameraLeanKey = "camera_lean";
	private const string UnitMotionKey = "unit_motion";
	private const string BattleEffectsKey = "battle_effects";
	private const string AlliedBattlesKey = "allied_battles";
	private const string WikiThemeKey = "wiki_theme";
	private const string FormerWikiGalleriesKey = "wiki_galleries";
	private const string WikiFontSizeKey = "wiki_font_size";
	private const string WikiExplanationsKey = "wiki_explanations";
	private const string WikiWindowKey = "wiki_window";
	private const string CompressSavesKey = "compress_saves";

	/// <summary>The file for what is played: in the player's folder, a mod's own where it has one.</summary>
	public static string DefaultPath(CDirectorySettings directories)
	{
		return Path.Combine(directories.UserFolder, FileName);
	}

	/// <summary>The settings in a file, or the defaults where there is none; what is not understood is reported and left at its default.</summary>
	public static CEnhancedSettings Read(string path, Action<string>? warn = null)
	{
		return File.Exists(path) ? Parse(File.ReadAllText(path, Encoding.UTF8), path, warn ?? CDiagnostics.Warn) : CEnhancedSettings.Default;
	}

	/// <summary>
	/// Whether a save is to be written compressed, read from the file as each save is written, so that a choice the game
	/// options apply counts from the next save on. Read quietly: what the file holds amiss was told as the program
	/// started. With no key, and with a file that cannot be read, by the game made from these folders: an enhanced
	/// one's saves are compressed, and any other's are the text the original opens (savegame.md, section 30).
	/// </summary>
	public static bool CompressSaves(CDirectorySettings directories)
	{
		bool enhanced = Rules.CRulesReader.IsEnhanced(directories);
		try
		{
			return Read(DefaultPath(directories), _ => { }).Compresses(enhanced);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			return enhanced;
		}
	}

	public static CEnhancedSettings Parse(string text, string source, Action<string> warn)
	{
		CEnhancedSettings settings = CEnhancedSettings.Default;
		foreach (ClausewitzNode entry in ClausewitzParser.Parse(text, source).Children)
		{
			string value = entry.Value ?? "";
			switch (entry.Key)
			{
				case PreMonthKey when Whole(value) is { } days:
					settings = settings with { PreMonthDays = days };
					break;
				case TimedKey when Whole(value) is { } minutes:
					settings = settings with { TimedMinutes = minutes };
					break;
				case EdgeKey when value is "yes" or "no":
					settings = settings with { EdgeScrolling = value == "yes" };
					break;
				case LegacyMapKey when value is "yes" or "no":
					settings = settings with { LegacyMap = value == "yes" };
					break;
				case EventKey when Place(value) is { } place:
					settings = settings with { EventWindow = place };
					break;
				case PopupKey when Place(value) is { } popupPlace:
					settings = settings with { MessagePopup = popupPlace };
					break;
				case WindowKeyKey when value.Length > 0:
					settings = settings with { WindowKey = value };
					break;
				case WindowThemeKey when Array.IndexOf(CEnhancedSettings.WindowThemes, value) >= 0:
					settings = settings with { WindowTheme = value };
					break;
				case MapPaletteKey when Array.IndexOf(CEnhancedSettings.MapPalettes, value) >= 0:
					settings = settings with { MapPalette = value };
					break;
				case WeatherDisplayKey when Array.IndexOf(CEnhancedSettings.WeatherDisplays, value) >= 0:
					settings = settings with { WeatherDisplay = value };
					break;
				case WindowModeKey when Mode(value) is { } mode:
					settings = settings with { WindowMode = mode };
					break;
				case UiScaleKey when Figure(value) is { } scale:
					settings = settings with { UiScale = scale };
					break;
				case UiThemeKey when value.Length > 0:
					settings = settings with { UiTheme = value };
					break;
				case UiDensityKey when value.Length > 0:
					settings = settings with { UiDensity = value };
					break;
				case InterfaceSwayKey when Figure(value) is { } sway:
					settings = settings with { InterfaceSway = sway };
					break;
				case CameraLeanKey when value is "yes" or "no":
					settings = settings with { CameraLean = value == "yes" };
					break;
				case UnitMotionKey when value is "yes" or "no":
					settings = settings with { UnitMotion = value == "yes" };
					break;
				case AlliedBattlesKey when value is "yes" or "no":
					settings = settings with { AlliedBattles = value == "yes" };
					break;
				case BattleEffectsKey when value is "yes" or "no":
					settings = settings with { BattleEffects = value == "yes" };
					break;
				case GameCursorsKey when value is "yes" or "no":
					settings = settings with { GameCursors = value == "yes" };
					break;
				case WikiThemeKey when Array.IndexOf(CEnhancedSettings.WikiThemes, value) >= 0:
					settings = settings with { WikiTheme = value };
					break;
				case WikiThemeKey when value == CEnhancedSettings.FormerDarkWikiTheme:
					settings = settings with { WikiTheme = "dark" };
					break;
				case WikiFontSizeKey when Array.IndexOf(CEnhancedSettings.WikiFontSizes, value) >= 0:
					settings = settings with { WikiFontSize = value };
					break;
				case WikiExplanationsKey when value is "yes" or "no":
					settings = settings with { WikiExplanations = value == "yes" };
					break;
				case WikiWindowKey when Place(entry) is { } place:
					settings = settings with { WikiWindow = place };
					break;
				case CompressSavesKey when value is "yes" or "no":
					settings = settings with { CompressSaves = value == "yes" };
					break;
				// The Wiki's switch between galleries and tables, a setting for a day: read quietly and
				// dropped, not written back - the file is read each time a Wiki window is made, and a key the game itself
				// once wrote is no fault of the player's to be told of each time.
				case FormerWikiGalleriesKey:
					break;
				default:
					warn(CDiagnostics.Located(source, entry.Line, $"'{entry.Key ?? entry.Value}' is not a setting of {FileName}, or its value is not one it takes; ignored"));
					break;
			}
		}
		return settings.Held();
	}

	/// <summary>The file's text for the settings: every key, whatever it holds.</summary>
	public static string Write(CEnhancedSettings settings)
	{
		CEnhancedSettings held = settings.Held();
		var text = new StringBuilder();
		text.Append("# OpenHOI3's own settings; the original's are in settings.txt beside this file.\n");
		text.Append(CultureInfo.InvariantCulture, $"{PreMonthKey} = {held.PreMonthDays}\n");
		text.Append(CultureInfo.InvariantCulture, $"{TimedKey} = {held.TimedMinutes}\n");
		text.Append(CultureInfo.InvariantCulture, $"{EdgeKey} = {(held.EdgeScrolling ? "yes" : "no")}\n");
		text.Append(CultureInfo.InvariantCulture, $"{EventKey} = {PlaceName(held.EventWindow)}\n");
		text.Append(CultureInfo.InvariantCulture, $"{PopupKey} = {PlaceName(held.MessagePopup)}\n");
		text.Append(CultureInfo.InvariantCulture, $"{LegacyMapKey} = {(held.LegacyMap ? "yes" : "no")}\n");
		// A key's name may hold a space - "Page Up" - so it is written in quotes.
		text.Append(CultureInfo.InvariantCulture, $"{WindowKeyKey} = \"{held.WindowKey}\"\n");
		text.Append(CultureInfo.InvariantCulture, $"{WindowThemeKey} = {held.WindowTheme}\n");
		text.Append(CultureInfo.InvariantCulture, $"{MapPaletteKey} = {held.MapPalette}\n");
		text.Append(CultureInfo.InvariantCulture, $"{WeatherDisplayKey} = {held.WeatherDisplay}\n");
		// The window's mode only once the player has chosen one.
		if (held.WindowMode is { } mode)
		{
			text.Append(CultureInfo.InvariantCulture, $"{WindowModeKey} = {ModeName(mode)}\n");
		}
		// And the interface's scale, on the same terms.
		if (held.UiScale is { } scale)
		{
			text.Append(CultureInfo.InvariantCulture, $"{UiScaleKey} = {scale:0.###}\n");
		}
		// A declared interface's theme and density, by the names the mod gives them, once chosen (uilanguage.md, section 18).
		if (held.UiTheme.Length > 0)
		{
			text.Append(CultureInfo.InvariantCulture, $"{UiThemeKey} = \"{held.UiTheme}\"\n");
		}
		if (held.UiDensity.Length > 0)
		{
			text.Append(CultureInfo.InvariantCulture, $"{UiDensityKey} = \"{held.UiDensity}\"\n");
		}
		// The original's cursors or the system's arrow, in every game.
		text.Append(CultureInfo.InvariantCulture, $"{GameCursorsKey} = {(held.GameCursors ? "yes" : "no")}\n");
		// How a mod's interface sways with the camera, and whether the camera leans where its map look asks.
		text.Append(CultureInfo.InvariantCulture, $"{InterfaceSwayKey} = {held.InterfaceSway:0.###}\n");
		text.Append(CultureInfo.InvariantCulture, $"{CameraLeanKey} = {(held.CameraLean ? "yes" : "no")}\n");
		text.Append(CultureInfo.InvariantCulture, $"{UnitMotionKey} = {(held.UnitMotion ? "yes" : "no")}\n");
		text.Append(CultureInfo.InvariantCulture, $"{BattleEffectsKey} = {(held.BattleEffects ? "yes" : "no")}\n");
		text.Append(CultureInfo.InvariantCulture, $"{AlliedBattlesKey} = {(held.AlliedBattles ? "yes" : "no")}\n");
		// The look of the Wiki window's own controls.
		text.Append(CultureInfo.InvariantCulture, $"{WikiThemeKey} = {held.WikiTheme}\n");
		// And the rest of its window's own: the text's size, the explanations, and where the window was left once it was.
		text.Append(CultureInfo.InvariantCulture, $"{WikiFontSizeKey} = {held.WikiFontSize}\n");
		text.Append(CultureInfo.InvariantCulture, $"{WikiExplanationsKey} = {(held.WikiExplanations ? "yes" : "no")}\n");
		if (held.WikiWindow is { } window)
		{
			text.Append(CultureInfo.InvariantCulture, $"{WikiWindowKey} = {{ {window.X} {window.Y} {window.Width} {window.Height} }}\n");
		}
		// Whether saves are written compressed, in every game, only once the player has chosen: with no key the game says.
		if (held.CompressSaves is { } compress)
		{
			text.Append(CultureInfo.InvariantCulture, $"{CompressSavesKey} = {(compress ? "yes" : "no")}\n");
		}
		return text.ToString();
	}

	/// <summary>The file written; a failure is answered, as the settings' own writer answers one, and not thrown.</summary>
	public static bool WriteFile(CEnhancedSettings settings, string path, Action<string>? warn = null)
	{
		try
		{
			if (Path.GetDirectoryName(path) is { Length: > 0 } folder)
			{
				Directory.CreateDirectory(folder);
			}
			File.WriteAllText(path, Write(settings), new UTF8Encoding(false));
			return true;
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			(warn ?? CDiagnostics.Warn)($"Could not write '{path}': {e.Message}");
			return false;
		}
	}

	private static int? Whole(string value)
	{
		return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : null;
	}

	private static float? Figure(string value)
	{
		return float.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float number) ? number : null;
	}

	/// <summary>A window's place: a block of four whole numbers, its left, top, width and height; the size at least the least kept.</summary>
	private static CWindowPlace? Place(ClausewitzNode entry)
	{
		if (!entry.IsBlock || entry.Children.Count != 4)
		{
			return null;
		}
		var n = new int[4];
		for (int i = 0; i < 4; i++)
		{
			if (entry.Children[i].Key is not null
				|| !int.TryParse(entry.Children[i].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n[i]))
			{
				return null;
			}
		}
		return n[2] >= CEnhancedSettings.LeastWikiWidth && n[3] >= CEnhancedSettings.LeastWikiHeight ? new CWindowPlace(n[0], n[1], n[2], n[3]) : null;
	}

	private static EEventWindowPlace? Place(string value) => value switch
	{
		"default" => EEventWindowPlace.AsFiled,
		"left" => EEventWindowPlace.Left,
		"centre" => EEventWindowPlace.Centre,
		_ => null,
	};

	private static EWindowMode? Mode(string value) => value switch
	{
		"fullscreen" => EWindowMode.Fullscreen,
		"windowed" => EWindowMode.Windowed,
		"borderless" => EWindowMode.Borderless,
		_ => null,
	};

	private static string ModeName(EWindowMode mode) => mode switch
	{
		EWindowMode.Fullscreen => "fullscreen",
		EWindowMode.Borderless => "borderless",
		_ => "windowed",
	};

	private static string PlaceName(EEventWindowPlace place) => place switch
	{
		EEventWindowPlace.Left => "left",
		EEventWindowPlace.Centre => "centre",
		_ => "default",
	};
}
