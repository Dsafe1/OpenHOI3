using System.Collections.Generic;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// An engagement being fought, as a page reads it (<see cref="CPlaythrough.OpenBattles"/>): its number, its war, each
/// side's countries - 1 the attacker's, 2 the defender's - and each side's highest-ranked leader, read from the game now.
/// The record writes these as the engagement ends; until then they are the game's.
/// </summary>
public sealed record CPlaythroughOpenBattle(int Battle, int War, IReadOnlyList<(string Country, int Side)> Countries, int AttackerLeader, int DefenderLeader);
