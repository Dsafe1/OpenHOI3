using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Construction;

/// <summary>
/// One line of a country's build queue: a unit being built, or several of the same one
/// after another. See <c>docs/mechanics/buildqueue.md</c>, section 1.
/// </summary>
public sealed class CConstruction
{
	public CConstruction(CCountryTag country)
	{
		Country = country;
	}

	/// <summary>The number the line is known by, out of the same count as units and brigades.</summary>
	public int Id { get; set; }

	/// <summary>The number the unit it delivers next will take.</summary>
	public int UnitId { get; set; }

	/// <summary>
	/// Who it is for: the country whose queue it is on, unless its file or its save says another, which then prices it
	/// at its levels, takes the unit and the practical - the queue's country paying (<c>buildqueue.md</c>, section 1).
	/// </summary>
	public CCountryTag Country { get; set; }

	/// <summary>
	/// The country whose levels it is built at: a licence's seller, else the country itself on every line ordered in play
	/// or to change a brigade's type, or what a save says; nobody on a line out of the history files. A brigade it delivers
	/// is given it where it is not <see cref="Country"/> (<c>buildqueue.md</c>, section 4; <c>units.md</c>, section 5).
	/// </summary>
	public CCountryTag? Builder { get; set; }

	/// <summary>What the unit will be called. One with no name takes its first brigade's.</summary>
	public string Name { get; set; } = "";

	/// <summary>
	/// An enhanced game's: the player's own names the line's divisions take, one after another, or nothing for the
	/// country's (<c>docs/mechanics/builders.md</c>, section 14).
	/// </summary>
	public string NameScheme { get; set; } = "";

	/// <summary>How many of the unit are still to come, this one included.</summary>
	public int Size { get; set; } = 1;

	/// <summary>The IC a full day's work on it takes.</summary>
	public CFixedPoint Cost { get; set; }

	/// <summary>The days of work one of the unit takes.</summary>
	public CFixedPoint Duration { get; set; }

	/// <summary>The days of work done on the one being built.</summary>
	public CFixedPoint Progress { get; set; }

	/// <summary>
	/// An enhanced game's: the IC a day the line costs whatever its country's price is, from its file's
	/// <c>fixed_build_cost</c>; none for a line priced as any is (<c>buildqueue.md</c>, section 2.1).
	/// </summary>
	public CFixedPoint? FixedCost { get; set; }

	/// <summary>The same for the days one takes, from <c>fixed_build_time</c>.</summary>
	public CFixedPoint? FixedDuration { get; set; }

	/// <summary>Puts the figures a file fixed in place of the price just worked out.</summary>
	public void KeepFixed()
	{
		Cost = FixedCost ?? Cost;
		Duration = FixedDuration ?? Duration;
	}

	/// <summary>
	/// How much of a full day's work it was given the last time the queue was worked
	/// through: 1 for all of it, nothing for none. A line that has never been worked on
	/// counts as fully paid.
	/// </summary>
	public CFixedPoint Status { get; set; } = CFixedPoint.One;

	/// <summary>The number of the headquarters the line was ordered for, by the theatres screen; 0 for none.</summary>
	public int Target { get; set; }

	/// <summary>Whether what it builds are reserves.</summary>
	public bool IsReserve { get; set; }

	/// <summary>
	/// For reserves, what their country's conscription law left of a brigade when the
	/// line was queued: 1 plus <c>reserves_penalty_size</c>. Kept, and not looked up again
	/// until one of the series is delivered.
	/// </summary>
	public CFixedPoint ReservesFactor { get; set; } = CFixedPoint.One;

	/// <summary>How much of the practical building it teaches is given: all of it for a new unit.</summary>
	public CFixedPoint PracticalFactor { get; set; } = CFixedPoint.One;

	/// <summary>The men one of the unit took out of the pool when it was ordered.</summary>
	public CFixedPoint Manpower { get; set; }

	/// <summary>The experience the one being built has gathered, a day's share at a time.</summary>
	public CFixedPoint AccumulatedExperience { get; set; }

	/// <summary>How much of it those days were, where 1 is the whole of the building.</summary>
	public CFixedPoint AccumulatedProgress { get; set; }

	/// <summary>What the unit is made of.</summary>
	public List<CBrigadeOrder> Brigades { get; } = new();

	/// <summary>
	/// The building it builds, for a building line, and none for a unit's (<c>docs/mechanics/buildinglines.md</c>).
	/// </summary>
	public Provinces.CBuilding? Building { get; init; }

	/// <summary>A building line's province, or 0 for one placed from the deploy menu when it is done.</summary>
	public int Location { get; set; }

	/// <summary>How many buildings waiting to be placed the line has made, which numbers the next.</summary>
	public int Placed { get; set; }

	public bool IsBuilding => Building is not null;

	/// <summary>A convoy line: ten transports or escorts an item, priced once (<c>docs/mechanics/convoylines.md</c>).</summary>
	public bool IsConvoy { get; init; }

	/// <summary>For a convoy line, whether it builds escorts rather than transports.</summary>
	public bool IsEscorts { get; init; }

	/// <summary>A line that builds a unit: neither a building nor a convoy.</summary>
	public bool IsUnit => !IsBuilding && !IsConvoy;

	public override string ToString()
	{
		string what = Name.Length != 0 ? Name : Building is { } building ? building.Key
			: IsConvoy ? (IsEscorts ? "escorts" : "transports")
			: Brigades.Count != 0 ? Brigades[0].ToString() : "nothing";
		return $"{Country} {what}";
	}
}
