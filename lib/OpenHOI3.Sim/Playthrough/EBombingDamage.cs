namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// What a wing's bombs took off a province, as the playthrough record's <c>bombing</c> table tells it
/// (<see cref="CPlaythrough.Bombed"/>; <c>docs/mechanics/playthrough.md</c>, section 3): a building's level, goods lying
/// in the province, or the goods it makes that day (<c>CProvinceBombing.Bomb</c>).
/// </summary>
public enum EBombingDamage
{
	/// <summary>A building's level, in thousandths of one: the row's target is the building's key.</summary>
	Building,

	/// <summary>Goods lying in the province, in thousandths: the target is the goods' name (<c>EGoods</c>).</summary>
	Stockpile,

	/// <summary>Goods the province makes that day, in thousandths: the target is the goods' name.</summary>
	Production,
}
