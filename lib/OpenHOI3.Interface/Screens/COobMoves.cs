using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Which of a country's units were given a place in the order of battle since it was last asked: those new or under
/// another commander, and those put under the commander they had already, which hangs them last again. The original's
/// browser is told by each command; here the order kept is set beside the order now. See
/// <c>docs/mechanics/oobbrowser.md</c>, section 4.
/// </summary>
public sealed class COobMoves
{
	private readonly Dictionary<CUnit, CUnit?> _parents = new();
	private readonly Dictionary<CUnit, List<CUnit>> _children = new();

	/// <summary>Whether an order was ever taken down.</summary>
	public bool IsEmpty => _parents.Count == 0;

	/// <summary>The units that moved, in the order they now stand in, and the order now taken down.</summary>
	public IReadOnlyList<CUnit> Take(CCountry country)
	{
		var moved = new List<CUnit>();
		HashSet<CUnit>? again = null;
		foreach (CUnit unit in country.AllUnits())
		{
			if (!_parents.TryGetValue(unit, out CUnit? parent) || !ReferenceEquals(parent, unit.Parent))
			{
				moved.Add(unit);
				_parents[unit] = unit.Parent;
			}
			else if (again is not null && again.Contains(unit))
			{
				moved.Add(unit);
			}
			TakeChildren(unit, ref again);
		}
		return moved;
	}

	/// <summary>
	/// A unit is only ever hung last, so those that stayed are the head of the list now, in the order they had; what
	/// stands behind them was hung there since. The walk comes to a unit before those under it.
	/// </summary>
	private void TakeChildren(CUnit unit, ref HashSet<CUnit>? again)
	{
		if (!_children.TryGetValue(unit, out List<CUnit>? before))
		{
			if (unit.Children.Count > 0)
			{
				_children[unit] = new List<CUnit>(unit.Children);
			}
			return;
		}
		int stayed = 0;
		foreach (CUnit child in before)
		{
			if (stayed < unit.Children.Count && ReferenceEquals(unit.Children[stayed], child))
			{
				stayed++;
			}
		}
		if (stayed == unit.Children.Count && stayed == before.Count)
		{
			return;
		}
		for (int i = stayed; i < unit.Children.Count; i++)
		{
			(again ??= new HashSet<CUnit>()).Add(unit.Children[i]);
		}
		before.Clear();
		before.AddRange(unit.Children);
	}
}
