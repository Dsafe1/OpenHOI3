using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// One fight as it is shown on the map, read from the game (<see cref="CBattleScenes"/>): on land one for each province a battle
/// is attacked from. Places are the map's pixels, rows counting down. See <c>docs/mechanics/mapbattles.md</c>.
/// </summary>
/// <param name="Key">What tells it from every other while it lasts: the battle's province, what it looks like, where it is fought from.</param>
/// <param name="From">Where the attackers stand.</param>
/// <param name="To">Where the defenders stand, or what is bombed; the short way round the map from <paramref name="From"/>.</param>
/// <param name="Share">The attacker's share of the two sides' strength, 0 to 1: the marker's figure, or a half where the player cannot tell.</param>
/// <param name="Size">How large it is, 0 to 1.</param>
/// <param name="Guns">How much of what fights is artillery, 0 to 1, a third of it already the whole.</param>
/// <param name="Armour">How much of it is armour, likewise.</param>
/// <param name="Room">At sea, how far from the middle there is water all round: room for the ships; elsewhere nought.</param>
/// <param name="Defends">Whether the player, or in a friend's fight his friend, is on the defenders' side.</param>
public readonly record struct CBattleScene((int Province, EBattleScene Kind, int From, int Nth) Key, Vector2 From, Vector2 To,
	float Share, float Size, float Guns, float Armour, bool Defends, float Room = 0f)
{
	public EBattleScene Kind => Key.Kind;

	/// <summary>Whether aircraft here cross much water, on which they need a pale edge to be seen.</summary>
	public bool OverWater { get; init; }

	/// <summary>Whether a land battle is fought from the sea: a landing.</summary>
	public bool FromTheSea { get; init; }

	/// <summary>Whether it is a friend's fight and not the player's: where more are in view than are drawn, his own come first.</summary>
	public bool OfFriends { get; init; }

	/// <summary>What its chances are drawn from: the same battle the same, and no generator of the game's.</summary>
	public int Seed => (int)(((uint)Key.Province * 2654435761u ^ (uint)Key.From * 40503u ^ (uint)Key.Kind * 97u ^ (uint)Key.Nth * 7919u) & 0xFFFFF) + 1;
}
