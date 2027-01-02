using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Settings;

/// <summary>
/// The player's settings an enhanced game adds to the original's (<c>docs/mechanics/gameoptions.md</c>, section 5): kept
/// in a file of their own beside <c>settings.txt</c>, which the original reads too and has to find as it wrote it.
/// </summary>
/// <param name="PreMonthDays">
/// The autosave before the month ends: how many days before the 1st of the next month, 1 to 27, or nought for none.
/// </param>
/// <param name="TimedMinutes">The autosave on a timer: every so many minutes of real time, 1 to 240, or nought for none.</param>
/// <param name="EdgeScrolling">Whether the map moves with the pointer at the screen's edge, as the original's always does.</param>
/// <param name="EventWindow">Where a country event's window comes up.</param>
/// <param name="MessagePopup">Where a message's popup comes up, before the cascade moves each further right and down.</param>
/// <param name="WindowMode">
/// How the game's window stands on the screen, in any game, a faithful one too; null until the player has chosen,
/// and the window is then left as the system opened it.
/// </param>
/// <param name="UiScale">
/// How large the interface is drawn, in any game, a faithful one too: 1 is an interface file's pixel as one unit of
/// the canvas 1080 high, as with no setting; <see cref="LeastUiScale"/> to <see cref="MostUiScale"/>. Null until the
/// player has chosen (gameoptions.md, section 3).
/// </param>
/// <param name="GameCursors">
/// Whether the original's own cursors are shown, in any game, a faithful one too - as the original does - or the
/// system's arrow (cursors.md). Set by the game options' Video tab where a mod declares its box (gameoptions.md, section 3).
/// </param>
/// <param name="WikiTheme">
/// The look of the Wiki window and its pages, one of <see cref="WikiThemes"/> (wiki.md, section 5, Themes). Set by the
/// menu in its window, and written as it is chosen.
/// </param>
/// <param name="WikiFontSize">
/// The size of the Wiki's text, one of <see cref="WikiFontSizes"/> (wiki.md, section 5): set by its menu's "Font size",
/// and written as it is chosen.
/// </param>
/// <param name="WikiExplanations">
/// Whether the Wiki prints every explanation under what it explains, rather than on hover: its menu's "Show
/// explanations", written as it is switched.
/// </param>
/// <param name="WikiWindow">
/// Where the Wiki's window stood and how large it was, as the player last left it; null until the player has moved or
/// sized it, and the window then opens at its own size, centred (wiki.md, section 5).
/// </param>
/// <param name="CompressSaves">
/// Whether a save, an autosave or a quick save is written as a zip archive of one entry, the save's text: about half
/// the file, which the original cannot open. Null until the player has chosen, and then by the game
/// (<see cref="Compresses"/>): an enhanced game's saves are compressed, a faithful game's are the text the original
/// opens (so decided). The player's choice holds in any game; set by the game options' Game tab where a mod
/// declares its box (gameoptions.md, section 3; savegame.md, section 30; <c>docs/compatibility.md</c>, entry 49).
/// </param>
/// <param name="LegacyMap">
/// Whether the map keeps the colours its effect files give without the engine's <c>OPENHOI3_MAP_COLOURS</c>: on, the
/// original's colours, for a player who tells colours apart badly; off, an enhanced game's effect files may draw the
/// map in colours of their own (shaders.md, section 2; gameoptions.md, section 5).
/// </param>
/// <param name="InterfaceSway">
/// How much a mod's interface sways and leans with the map's camera, 0 to 1: its own motion multiplied by it, nought
/// holding it still; a tenth where the player has set none (gameoptions.md, section 3).
/// </param>
/// <param name="CameraSway">
/// How much the map's camera sways as it moves, 0 to 1: at 1 it turns east and west as far as a mod's map look has it, at nought it
/// does not sway at all; a tenth where the player has set none (gameoptions.md, section 3; mapdraw.md, section 9).
/// </param>
/// <param name="UnitMotion">
/// Whether the unit counters travel, turn and fade on the map, where a mod's map look asks (mapunits.md, section 13): off,
/// each is where its unit is at once.
/// </param>
/// <param name="BattleEffects">
/// Whether the battles show on the map as fire, smoke and aircraft, where a mod's map look asks (mapbattles.md): off, a battle
/// has its marker alone.
/// </param>
/// <param name="AlliedBattles">
/// Whether the battles of the player's allies show on the map too, where a mod asks: their markers (combatview.md, section 8)
/// and their effects (mapbattles.md).
/// </param>
/// <param name="InterfaceSpeed">
/// How fast a mod's interface moves by itself (uilanguage.md, section 14.2): 1 as the mod has it, up to
/// <see cref="MostInterfaceSpeed"/> times as fast and down to <see cref="LeastInterfaceSpeed"/>. Nought switches it off: a
/// window, a page, a figure and a picture are where they go at once, and nothing drifts, flickers or swells.
/// </param>
/// <param name="RightDrag">
/// Whether the right button, held and moved, drags the map, where a mod declares the box for it (map.md, section 8): off, it only gives orders.
/// </param>
/// <param name="SoundVolumes">
/// How loud the player has set single sound effects, 0 to 99 by the sound's name in <c>interface/sound.sfx</c>, without
/// case; one at its full volume is not among them, and null where none is set. Set from a page of a mod's windows and
/// heard in an enhanced game alone (sound.md, section 9).
/// </param>
/// <param name="ObserverChoices">
/// What the player last chose in an observer game's set-up window otherwise than the mod does, by event id: an option's
/// name, or its place from 1 (observer.md, section 2). Null where every choice was the mod's.
/// </param>
/// <param name="AutoRenewResearch">
/// Whether the next level of a technology stays on the player's research queue as a level is finished; false has the client
/// take it off, where a mod declares the tick for it (technologyscreen.md, section 6.1).
/// </param>
public sealed record CEnhancedSettings(int PreMonthDays = 0, int TimedMinutes = 0, bool EdgeScrolling = true,
	EEventWindowPlace EventWindow = EEventWindowPlace.AsFiled, string WindowKey = CEnhancedSettings.DefaultWindowKey,
	string WindowTheme = CEnhancedSettings.DefaultWindowTheme, string MapPalette = CEnhancedSettings.DefaultMapPalette,
	EWindowMode? WindowMode = null, float? UiScale = null, bool GameCursors = true,
	string WikiTheme = CEnhancedSettings.DefaultWikiTheme, string WikiFontSize = CEnhancedSettings.DefaultWikiFontSize,
	bool WikiExplanations = false, CWindowPlace? WikiWindow = null, bool? CompressSaves = null,
	string WeatherDisplay = CEnhancedSettings.DefaultWeatherDisplay, EEventWindowPlace MessagePopup = EEventWindowPlace.AsFiled, bool LegacyMap = false, float InterfaceSway = CEnhancedSettings.DefaultInterfaceSway, float CameraSway = CEnhancedSettings.DefaultCameraSway,
	string UiTheme = "", string UiDensity = "", bool UnitMotion = true,
	bool BattleEffects = true, bool AlliedBattles = true, float InterfaceSpeed = CEnhancedSettings.UsualInterfaceSpeed, bool RightDrag = true,
	IReadOnlyDictionary<string, int>? SoundVolumes = null, IReadOnlyDictionary<int, string>? ObserverChoices = null,
	bool AutoRenewResearch = true)
{
	/// <summary>A sound effect's volume where the player has set none: as loud as the game plays it.</summary>
	public const int FullSoundVolume = 100;

	/// <summary>
	/// Whether a save of a game is written compressed: as the player chose, and where nothing is chosen an enhanced
	/// game's is and a faithful game's is not - that one is written into the original's own folder of saves, where a
	/// file has to be one the original opens (savegame.md, section 30).
	/// </summary>
	public bool Compresses(bool enhanced)
	{
		return CompressSaves ?? enhanced;
	}

	/// <summary>The smallest the interface is drawn: half its size.</summary>
	public const float LeastUiScale = 0.5f;

	/// <summary>The largest: half as large again, which leaves a 16:9 screen a canvas of 1280 by 720.</summary>
	public const float MostUiScale = 1.5f;

	/// <summary>The most days before the month's end: the 27 that keep the day inside February.</summary>
	public const int MostDays = 27;

	/// <summary>The longest the timer goes, in minutes.</summary>
	public const int MostMinutes = 240;

	/// <summary>What a game has with no file: nothing the original does not do.</summary>
	/// <summary>The key that shows and hides a mod's windows, by the name the engine gives it.</summary>
	public const string DefaultWindowKey = "Insert";

	/// <summary>The palette of a custom map mode: one of <see cref="MapPalettes"/> (custommapmodes.md, section 5).</summary>
	public const string DefaultMapPalette = "green";

	public static readonly string[] MapPalettes = { "green", "heat" };

	/// <summary>
	/// How the weather's custom map modes are drawn: one of <see cref="WeatherDisplays"/>, shaded over the terrain or in full
	/// colours as every other custom map mode (custommapmodes.md, section 9).
	/// </summary>
	public const string DefaultWeatherDisplay = "shaded";

	/// <summary>How much of its motion a mod's interface has where the player has set none: a tenth.</summary>
	public const float DefaultInterfaceSway = 0.1f;

	/// <summary>How much the map's camera sways where the player has set none: a tenth.</summary>
	public const float DefaultCameraSway = 0.1f;

	/// <summary>How fast a mod's interface moves where the player has set nothing: as the mod has it.</summary>
	public const float UsualInterfaceSpeed = 1f;

	/// <summary>The slowest it moves without standing still, and the fastest; below the slowest it is switched off.</summary>
	public const float LeastInterfaceSpeed = 0.25f, MostInterfaceSpeed = 2f;

	/// <summary>A speed held to what it may be: nought or less is off, and what lies between that and the slowest is the slowest.</summary>
	public static float HeldInterfaceSpeed(float speed) => !float.IsFinite(speed) ? UsualInterfaceSpeed
		: speed <= 0f ? 0f : Math.Clamp(speed, LeastInterfaceSpeed, MostInterfaceSpeed);

	public static readonly string[] WeatherDisplays = { "shaded", "full" };

	/// <summary>The look of a mod's windows: one of <see cref="WindowThemes"/>.</summary>
	public const string DefaultWindowTheme = "dark";

	/// <summary>
	/// The looks offered: the three the drawing library has of its own, and <c>army_green</c> - olive panels and
	/// amber headings, asked for by the user after the look of that name BlackICE's overlay has on the
	/// original. Its colours are this engine's own, made from that description.
	/// </summary>
	public static readonly string[] WindowThemes = { "dark", "light", "classic", "army_green" };

	/// <summary>The look of the Wiki window and its pages: one of <see cref="WikiThemes"/>.</summary>
	public const string DefaultWikiTheme = "dark";

	/// <summary>
	/// The Wiki's looks: <c>classic</c>, the window and its pages in the mod windows' look, as they were first drawn;
	/// <c>light</c>, a light browser's window round an encyclopedia's light pages; <c>dark</c>, the same in their dark
	/// colours, the default; and <c>army</c>, the same in the mod windows' <c>army_green</c> olives, khaki and amber.
	/// </summary>
	public static readonly string[] WikiThemes = { "classic", "light", "dark", "army" };

	/// <summary>
	/// The name the dark look was first written under, until it had a light one beside it: read as
	/// <c>dark</c>, unreported.
	/// </summary>
	public const string FormerDarkWikiTheme = "material";

	/// <summary>The Wiki's text sizes, smallest first: its menu's Small, Normal and Large.</summary>
	public static readonly string[] WikiFontSizes = { "small", "normal", "large" };

	public const string DefaultWikiFontSize = "normal";

	/// <summary>The smallest the Wiki's window is kept at: a place smaller than this is no place the player left it.</summary>
	public const int LeastWikiWidth = 200, LeastWikiHeight = 120;

	public static readonly CEnhancedSettings Default = new();

	/// <summary>These settings with each figure held to what it may be.</summary>
	public CEnhancedSettings Held()
	{
		return this with
		{
			PreMonthDays = Math.Clamp(PreMonthDays, 0, MostDays),
			TimedMinutes = Math.Clamp(TimedMinutes, 0, MostMinutes),
			WindowKey = string.IsNullOrWhiteSpace(WindowKey) ? DefaultWindowKey : WindowKey.Trim(),
			WindowTheme = Array.IndexOf(WindowThemes, WindowTheme) >= 0 ? WindowTheme : DefaultWindowTheme,
			UiScale = UiScale is { } scale ? Math.Clamp(scale, LeastUiScale, MostUiScale) : null,
			InterfaceSway = float.IsFinite(InterfaceSway) ? Math.Clamp(InterfaceSway, 0f, 1f) : DefaultInterfaceSway,
			InterfaceSpeed = HeldInterfaceSpeed(InterfaceSpeed),
			CameraSway = float.IsFinite(CameraSway) ? Math.Clamp(CameraSway, 0f, 1f) : DefaultCameraSway,
			WeatherDisplay = Array.IndexOf(WeatherDisplays, WeatherDisplay) >= 0 ? WeatherDisplay : DefaultWeatherDisplay,
			WikiTheme = Array.IndexOf(WikiThemes, WikiTheme) >= 0 ? WikiTheme : DefaultWikiTheme,
			WikiFontSize = Array.IndexOf(WikiFontSizes, WikiFontSize) >= 0 ? WikiFontSize : DefaultWikiFontSize,
			WikiWindow = WikiWindow is { Width: >= LeastWikiWidth, Height: >= LeastWikiHeight } ? WikiWindow : null,
		};
	}
}
