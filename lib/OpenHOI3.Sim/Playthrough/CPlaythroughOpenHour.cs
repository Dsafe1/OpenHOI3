using System.Collections.Generic;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// What the hour's look will set beside the game at the next hour, where it is other than the game now
/// (<see cref="CPlaythrough.OpenHour"/>): what commands run between two hours changed - a war declared, a unit renamed,
/// made, moved, attached or given a leader, a brigade moved, a fleet disbanded - which the next hour tells. A save keeps
/// it, so that a game saved and loaded between hours tells at the next one what the game would have told unsaved
/// (<c>docs/mechanics/playthrough.md</c>, section 5). Empty, as it is in a save made on the hour, the loaded game is the
/// baseline.
/// </summary>
public sealed class CPlaythroughOpenHour
{
	/// <summary>The units in the game the last look did not see: told as made at the next hour.</summary>
	public List<int> NewUnits { get; } = new();

	/// <summary>
	/// Each unit as the last look saw it where it is other now, or gone from the game since - its owner's tag, place,
	/// higher unit, leader and name - in the order the look keeps them.
	/// </summary>
	public List<(int Unit, string Owner, int Location, int Parent, int Leader, string Name)> Units { get; } = new();

	/// <summary>The units whose leaving the game was told as it left since the last look, so not told again at the next.</summary>
	public List<int> RemovedTold { get; } = new();

	/// <summary>The brigades in the game the last look did not see.</summary>
	public List<int> NewBrigades { get; } = new();

	/// <summary>Each brigade's unit at the last look, where it is in another now or gone from the game.</summary>
	public List<(int Brigade, int Unit)> Brigades { get; } = new();

	/// <summary>How many of the game's wars the last look knew, the rest begun since; -1 for every one.</summary>
	public int Wars { get; set; } = -1;

	/// <summary>Each known war's sides as the last look saw them, where they are other now, and whether it was over.</summary>
	public List<(int War, bool Ended, List<string> Attackers, List<string> Defenders)> WarSides { get; } = new();

	/// <summary>The ships sunk since the last look, the last of the game's list: told at the next hour.</summary>
	public int UnseenSunk { get; set; }

	/// <summary>Nothing to keep: the game now is the next hour's baseline.</summary>
	public bool IsEmpty => NewUnits.Count == 0 && Units.Count == 0 && RemovedTold.Count == 0 && NewBrigades.Count == 0
		&& Brigades.Count == 0 && Wars < 0 && WarSides.Count == 0 && UnseenSunk == 0 && Missions.Count == 0
		&& RemovedBrigadesTold.Count == 0 && Pacts.Count == 0 && Headings.Count == 0;

	/// <summary>
	/// The brigades whose leaving was told as they left since the last look (<c>brigade_removed</c>), so not told again
	/// at the next as gone unexplained (2026-12-04).
	/// </summary>
	public List<int> RemovedBrigadesTold { get; } = new();

	/// <summary>
	/// Each pact the last look saw that is gone now (seen), and each standing now it did not see - its kind, its two
	/// countries and its own start (<see cref="CPlaythroughPacts"/>): told at the next hour (<c>pact</c>).
	/// </summary>
	public List<(EPact Kind, string Country, string Other, bool Seen, int Since)> Pacts { get; } = new();

	/// <summary>
	/// Each air unit's and fleet's order as the last look saw it - its kind (<c>EUnitOrder</c>) and province - where it
	/// is other now: told at the next hour (<c>unit_mission</c>).
	/// </summary>
	public List<(int Unit, int Order, int Province)> Missions { get; } = new();

	/// <summary>
	/// Each land unit's heading - the first province of its path, 0 for none - as the last look saw it, where it is other
	/// now: set beside the game at the next hour (<c>unit_set_out</c>; 2026-12-08). A save without the list - every one
	/// from before - takes the loaded game's own headings.
	/// </summary>
	public List<(int Unit, int Province)> Headings { get; } = new();
}
