using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a reader's view of the Wiki under the game's intelligence rule hangs on, for the window's pages kept by it
/// (<see cref="CWikiAccess.KeyOf"/>): the rule, the country played, whether the game has ended, the console's fog-of-war
/// and spy flags, and the calendar day. One key for every reader where nothing is hidden.
/// </summary>
public readonly record struct CWikiAccessKey(
	EWikiIntelRule Rule,
	string Player,
	bool EndGame,
	bool FogOfWar,
	bool SpyCheat,
	int DayNumber);
