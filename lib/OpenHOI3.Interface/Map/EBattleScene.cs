namespace OpenHOI3.Interface.Map;

/// <summary>
/// What a fight on the map looks like (<c>docs/mechanics/mapbattles.md</c>). The numbers are the shader's.
/// </summary>
public enum EBattleScene
{
	/// <summary>Land units against land units: tracers, shells, smoke.</summary>
	Land = 0,

	/// <summary>Fleets: two lines of ships, their salvos and the columns of water.</summary>
	Sea = 1,

	/// <summary>Bombers over a province, its buildings or the units in it.</summary>
	Bombs = 2,

	/// <summary>Bombers over ships.</summary>
	BombsAtSea = 3,

	/// <summary>Fighters turning about each other.</summary>
	Air = 4,
}
