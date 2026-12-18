namespace OpenHOI3.Loading;

/// <summary>
/// The lines the loading screen shows, by their localisation keys - the original's own, from its <c>frontend.csv</c>, but
/// for <see cref="MapModes"/>, which is ours (<c>docs/mechanics/loadingscreen.md</c>).
/// </summary>
public static class CLoadingSteps
{
	public const string Databases = "LOADING_DATABASES";
	public const string SecondDatabases = "LOADING_DATABASES2";
	public const string MapLogic = "INIT_MAP_LOGIC";
	public const string History = "LOADING_HISTORY";
	public const string Checksum = "CREATING_CHKSUM";
	public const string GuiDefinitions = "LOADING_GUI_DEF";
	public const string Graphics = "LOAD_GFX";
	public const string World = "CREATING_THE_WORLD";
	public const string Sounds = "LOADING_SOUNDS";
	public const string MapSprites = "LOADING_MAP_SPRITES";
	public const string AdaptingHistory = "ADAPTING_HISTORY";

	/// <summary>
	/// Ours: each map mode's surface made and drawn once before the game is shown, so that the first choice of a mode does
	/// not stop the map. The original has no such step and no line for it, so the line is ours too, in English
	/// (<see cref="MapModesText"/>) where no table has the key.
	/// </summary>
	public const string MapModes = "OPENHOI3_PREPARING_MAP_MODES";

	/// <summary>The line for <see cref="MapModes"/> where no localisation table has it.</summary>
	public const string MapModesText = "Preparing the Map Modes...";

	/// <summary>
	/// Ours: the lines each kind of load shows, in order, as they were measured on 2026-12-18 - the program's start, and a
	/// game made or loaded. A mod's progress bar is filled by the share of its load's lines passed
	/// (<c>docs/mechanics/frontendlook.md</c>, section 2); a load whose lines are none of these lights a segment a line.
	/// </summary>
	public static readonly string[][] Orders =
	{
		new[] { MapSprites, Databases, MapLogic, SecondDatabases, History, Checksum, Graphics, World },
		new[] { AdaptingHistory, Sounds, Graphics, MapModes },
	};
}
