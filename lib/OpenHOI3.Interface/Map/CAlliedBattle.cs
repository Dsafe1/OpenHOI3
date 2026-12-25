using System.Numerics;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// A land battle of the player's friends as its marker shows it (<see cref="CAlliedBattles"/>; <c>docs/mechanics/combatview.md</c>,
/// section 8): no more than he is shown of the units in it.
/// </summary>
/// <param name="Combat">The battle.</param>
/// <param name="Key">What tells it from every other while it lasts: its province, and the how manieth there.</param>
/// <param name="Place">Half way between the counters of the two sides' first units he is shown, on the middle copy of the map.</param>
/// <param name="Attacker">Whose that unit is, on the attacker's side: the flag at the left.</param>
/// <param name="Defender">And on the defender's.</param>
/// <param name="Share">The attacker's share in whole hundredths, or null where the player cannot tell who is winning.</param>
/// <param name="Size">How many brigades of it he knows of: the larger battle comes before the smaller where there is no room for both.</param>
/// <param name="Defends">Whether his friend is on the defenders' side.</param>
public sealed record CAlliedBattle(CCombat Combat, (int Province, int Nth) Key, Vector2 Place, CCountryTag Attacker, CCountryTag Defender,
	int? Share, int Size, bool Defends)
{
	/// <summary>The files of their flags, read with the battle: a marker may first be made while the hours run beside the frame.</summary>
	public string AttackerFlag { get; init; } = "";
	public string DefenderFlag { get; init; } = "";

	/// <summary>His friend's side's share, or null as <see cref="Share"/> is.</summary>
	public int? Friend => Share is { } share ? Defends ? 100 - share : share : null;
}
