using System;
using System.Collections;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The units standing in one province, as the table of who stands where holds them (<see cref="CUnitPositions.Of"/>,
/// <see cref="CGameState.UnitsIn"/>): a read-only list handed out by value, so that a walk of it - asked for every unit
/// in a province every hour - makes no enumerator on the heap, where the list handed out as its interface made one at
/// every walk. The same units in the same order, and a change to the table under a walk throws as a list's own does.
/// A province nobody stands in has no list at all, and its walk is empty.
/// </summary>
public readonly struct CUnitsHere : IReadOnlyList<CUnit>
{
	private readonly List<CUnit>? _units;

	internal CUnitsHere(List<CUnit>? units)
	{
		_units = units;
	}

	public int Count => _units?.Count ?? 0;

	public CUnit this[int index] => _units is { } units ? units[index] : throw new ArgumentOutOfRangeException(nameof(index));

	public bool Contains(CUnit unit) => _units is not null && _units.Contains(unit);

	/// <summary>A copy, to walk while the table changes.</summary>
	public List<CUnit> ToList() => _units is null ? new List<CUnit>() : new List<CUnit>(_units);

	public Enumerator GetEnumerator() => new(_units);

	IEnumerator<CUnit> IEnumerable<CUnit>.GetEnumerator() => GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	/// <summary>The list's own enumerator where there is a list, and an empty walk where there is none.</summary>
	public struct Enumerator : IEnumerator<CUnit>
	{
		private List<CUnit>.Enumerator _inner;
		private readonly bool _any;

		internal Enumerator(List<CUnit>? units)
		{
			_any = units is not null;
			_inner = units is null ? default : units.GetEnumerator();
		}

		public CUnit Current => _inner.Current;

		object IEnumerator.Current => Current;

		public bool MoveNext() => _any && _inner.MoveNext();

		void IEnumerator.Reset() => throw new NotSupportedException();

		public void Dispose()
		{
		}
	}
}
