namespace OpenHOI3.Sim.Units;

/// <summary>
/// How many of a unit's brigades, ships or wings are of each named type (<see cref="ENamedType"/>), and how many it
/// has in all - what the original counts into an array by type and then reads at the places of the types it names.
/// </summary>
public sealed class CNamedCounts
{
	private readonly int[] _counts = new int[CNamedTypes.Count];

	/// <summary>Every one counted, of a named type or not.</summary>
	public int Total { get; private set; }

	public int this[ENamedType named] => _counts[(int)named];

	/// <summary>One more of a type, or as many as given - fewer, with a negative figure.</summary>
	public void Add(CSubUnitType type, int by = 1)
	{
		Total += by;
		if (type.Named is { } named)
		{
			_counts[(int)named] += by;
		}
	}

	/// <summary>These and another's together, as one new count.</summary>
	public CNamedCounts With(CNamedCounts other)
	{
		var sum = new CNamedCounts { Total = Total + other.Total };
		for (int at = 0; at < _counts.Length; at++)
		{
			sum._counts[at] = _counts[at] + other._counts[at];
		}
		return sum;
	}

	/// <summary>A unit's own.</summary>
	public static CNamedCounts Of(CUnit unit)
	{
		var counts = new CNamedCounts();
		foreach (CSubUnit part in unit.SubUnits)
		{
			counts.Add(part.Type);
		}
		return counts;
	}
}
