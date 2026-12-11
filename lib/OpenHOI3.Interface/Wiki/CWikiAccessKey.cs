using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What a reader's view of the Wiki under the game's intelligence rule hangs on, for a cache keyed by what is visible:
/// the rule, the country played, whether the game has ended, the console's fog-of-war and spy flags, the calendar day,
/// and a hash of the player's espionage presences, modifiers, allies and active unit intelligence grants.
/// </summary>
public readonly record struct CWikiAccessKey(
	EWikiIntelRule Rule,
	string Player,
	bool EndGame,
	bool FogOfWar,
	bool SpyCheat,
	int DayNumber,
	long IntelHash);
