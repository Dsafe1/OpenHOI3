namespace OpenHOI3.Sim.Settings;

/// <summary>
/// The game's difficulty and game mode, the lobby's first two options, saved as <c>gameplaysettings</c>. See
/// <c>docs/mechanics/frontend.md</c>, section 4; <c>reversing/findings/FINDINGS-frontend.md</c>, C and D.
/// </summary>
public sealed class CGamePlaySettings
{
	/// <summary>Normal, the game state's own start.</summary>
	public const int NormalDifficulty = 2;

	/// <summary>The levels, very easy to very hard.</summary>
	public const int DifficultyCount = 5;

	/// <summary>0 very easy, 1 easy, 2 normal, 3 hard, 4 very hard.</summary>
	public int Difficulty { get; set; } = NormalDifficulty;

	/// <summary>The game mode that is Arcade, as the lobby's row and a save give it.</summary>
	public const int ArcadeMode = 1;

	/// <summary>The game modes, Normal and Arcade.</summary>
	public const int GameModeCount = 2;

	/// <summary>0 Normal, 1 Arcade - supply alone reads it (<c>docs/mechanics/supply.md</c>, section 19).</summary>
	public int GameMode { get; set; }

	/// <summary>
	/// Whether the game is in Arcade: every unit draws on its country's stockpile and no supply network carries anything.
	/// Asked as the original asks it, the mode above nought.
	/// </summary>
	public bool IsArcade => GameMode > 0;

	/// <summary>
	/// An enhanced game's rule, the lobby's choice: whether every country's figures are kept each day
	/// (<c>docs/mechanics/statisticsrecord.md</c>). On unless it is turned off; a faithful game keeps none either way.
	/// </summary>
	public bool CollectStatistics { get; set; } = true;

	/// <summary>
	/// An enhanced game's host's rule, the lobby's choice: whether a machine whose play checksum is not the host's is let in
	/// all the same, where its engine, its rules and the original's file checksum are the host's
	/// (<c>docs/multiplayer.md</c>, section 15). Off unless it is turned on, and in no save: it is the session's. A
	/// faithful game's host lets nobody in by it, which is the host's to see to and not this figure's.
	/// </summary>
	public bool AllowOtherFiles { get; set; }

	/// <summary>
	/// An enhanced game's rule, the lobby's choice: whether the game is recorded beside its saves, to be played back
	/// (<c>docs/replay.md</c>, section 10). Off unless it is turned on, and in no save: a save of a recorded game names
	/// its place in the recording, which is what the lobby shows the rule by once it is loaded.
	/// </summary>
	public bool RecordReplay { get; set; }

	/// <summary>
	/// An enhanced game's rule, the lobby's choice: the Wiki's fog of war, on or off (<see cref="EWikiIntelRule"/>).
	/// On (<see cref="EWikiIntelRule.FogOfWar"/>) in a new game unless changed - the lobby's Wiki behaviour Normal
	/// (<see cref="CWikiBehavior"/>). A save says it both ways, and one without the key, made before the rule, is read
	/// with it off (<c>CSaveLoader</c>), so an old game is not suddenly hidden. A faithful game keeps no record and has
	/// no Wiki, so the figure says nothing there.
	/// </summary>
	public EWikiIntelRule WikiIntel { get; set; } = EWikiIntelRule.FogOfWar;

	/// <summary>Both set to another's.</summary>
	public void CopyFrom(CGamePlaySettings other)
	{
		Difficulty = other.Difficulty;
		GameMode = other.GameMode;
		CollectStatistics = other.CollectStatistics;
		AllowOtherFiles = other.AllowOtherFiles;
		RecordReplay = other.RecordReplay;
		WikiIntel = other.WikiIntel;
	}
}
