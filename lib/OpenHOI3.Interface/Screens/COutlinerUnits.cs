using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The units under a group's row or a section's title of the outliner, whether or not their own rows are shown, and what
/// is counted of them. Two are the same where they hold the same units in the same order, so that a list whose units
/// have not changed is not made again. See <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public sealed class COutlinerUnits : IEquatable<COutlinerUnits>
{
	private readonly List<CUnit> _units;

	public COutlinerUnits(List<CUnit> units)
	{
		_units = units;
	}

	public IReadOnlyList<CUnit> Units => _units;

	public int Count => _units.Count;

	/// <summary>Their ships or wings together.</summary>
	public int Parts => Sum(unit => unit.SubUnits.Count);

	public int Moving => Sum(unit => unit.IsMoving ? 1 : 0);

	/// <summary>How many are in a battle, or bombing.</summary>
	public int Fighting => Sum(unit => unit.IsFighting || unit.Bombing is not null ? 1 : 0);

	private int Sum(Func<CUnit, int> of)
	{
		int sum = 0;
		foreach (CUnit unit in _units)
		{
			sum += of(unit);
		}
		return sum;
	}

	public bool Equals(COutlinerUnits? other)
	{
		if (other is null || other._units.Count != _units.Count)
		{
			return false;
		}
		for (int index = 0; index < _units.Count; index++)
		{
			if (!ReferenceEquals(_units[index], other._units[index]))
			{
				return false;
			}
		}
		return true;
	}

	public override bool Equals(object? other) => Equals(other as COutlinerUnits);

	public override int GetHashCode() => _units.Count;
}
