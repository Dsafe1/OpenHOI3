using System.Collections;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The units standing in one province, as the table of who stands where holds them (<see cref="CUnitPositions.Of"/>,
/// <see cref="CGameState.UnitsIn"/>): a read-only list handed out by value, so that a walk of it - asked for every unit
/// in a province every hour - makes no enumerator on the heap, where the list handed out as its interface made one at
/// every walk. The same units in the same order, and a change to the table under a walk throws as a list's own does.
/// </summary>
public readonly struct CUnitsHere : IReadOnlyList<CUnit>
{
	/// <summary>The list of a province nobody stands in: never added to.</summary>
	private static readonly List<CUnit> Nobody = new();

	private readonly List<CUnit>? _units;

	internal CUnitsHere(List<CUnit>? units)
	{
		_units = units;
	}

	public int Count => _units?.Count ?? 0;

	public CUnit this[int index] => (_units ?? Nobody)[index];

	public bool Contains(CUnit unit) => _units is not null && _units.Contains(unit);

	/// <summary>A copy, to walk while the table changes.</summary>
	public List<CUnit> ToList() => _units is null ? new List<CUnit>() : new List<CUnit>(_units);

	public List<CUnit>.Enumerator GetEnumerator() => (_units ?? Nobody).GetEnumerator();

	IEnumerator<CUnit> IEnumerable<CUnit>.GetEnumerator() => GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
