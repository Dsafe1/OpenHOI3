using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country sending units of its own to its stockpile, an enhanced game's: each of those named that may go as the
/// command runs, the others left as they are. See <c>docs/mechanics/unitstockpile.md</c>, section 3.
/// </summary>
public sealed class CStoreUnitsCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int[] _units;

	public CStoreUnitsCommand(CCountryTag country, IEnumerable<int> units)
	{
		_country = country;
		_units = units.ToArray();
	}

	public override bool MayExecute(CGameState state)
	{
		return state.Rules.Enhanced && state.Country(_country) is not null && Storable(state).Count > 0;
	}

	public override void Execute(CGameState state)
	{
		CCountry country = state.Country(_country)!;
		foreach (CUnit unit in Storable(state))
		{
			// An air group named beside its carrier went with it.
			if (!unit.IsRemoved)
			{
				CUnitStockpile.Store(state, country, unit);
			}
		}
	}

	private List<CUnit> Storable(CGameState state)
	{
		var storable = new List<CUnit>();
		foreach (int id in _units.Distinct())
		{
			if (CUnitFinder.Find(state, _country, id) is { } unit && CUnitStockpile.WhyNot(unit, state) == EStockpileRefusal.None)
			{
				storable.Add(unit);
			}
		}
		return storable;
	}
}
