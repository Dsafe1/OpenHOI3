namespace OpenHOI3.Sim.Provinces;

/// <summary>
/// How many times a province of one game has changed owner or controller. The game state hands one
/// to each of its provinces as it is made, and a province counts here itself whenever either
/// changes, so whatever keeps a picture of who holds what - the supply network, a country's facts -
/// sees the map move however it moved. A change made before the game exists, as the history is
/// read, counts nothing: nothing has been worked out from the map yet.
///
/// Beside it, and apart from it, how many times what is built in a province has been set: a country's facts ask
/// whether it has a harbour, which a naval base built or lost changes without any change of hands.
/// </summary>
public sealed class CHandChanges
{
	public int Count { get; private set; }

	/// <summary>How many times a building's built level has been set in a province. It moves no <see cref="Count"/>.</summary>
	public int BuiltCount { get; private set; }

	internal void Add()
	{
		Count++;
	}

	private int[] _builtOf = System.Array.Empty<int>();

	/// <summary>A building's built level set in a province: counted in <see cref="BuiltCount"/> and in the building's own.</summary>
	internal void AddBuilt(int building)
	{
		BuiltCount++;
		if (building >= _builtOf.Length)
		{
			System.Array.Resize(ref _builtOf, building + 1);
		}
		_builtOf[building]++;
	}

	/// <summary>
	/// How many times one building's built level has been set in a province, by the building's index: what is kept from one
	/// building alone - the roads an area is cut by, the naval base a port needs - watches it, where every other building
	/// moving would only throw it away (<see cref="Modifiers.CProvinceMaking"/>).
	/// </summary>
	public int BuiltCountOf(int building)
	{
		return building >= 0 && building < _builtOf.Length ? _builtOf[building] : 0;
	}

	/// <summary>How many times a province's port has been found blockaded or no longer blockaded. It moves no <see cref="Count"/>.</summary>
	public int BlockadeCount { get; private set; }

	internal void AddBlockade()
	{
		BlockadeCount++;
	}

	/// <summary>How many times a province's underground has been given an owner or lost it. It moves no <see cref="Count"/>.</summary>
	public int UndergroundCount { get; private set; }

	internal void AddUnderground()
	{
		UndergroundCount++;
	}

	/// <summary>
	/// How many cores the game has given a province in play - the place the next goes to on the end of its country's list of
	/// core provinces (<see cref="CProvince.CorePlaces"/>). It moves no <see cref="Count"/>.
	/// </summary>
	public int CoreCount { get; private set; }

	internal void AddCore()
	{
		CoreCount++;
	}
}
