using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country taking units out of one of its depots, to stand in its province at once: each on its own, or land brigades as
/// one division where the country may put so many in one. See <c>docs/mechanics/unitstockpile.md</c>, section 5.
/// </summary>
public sealed class CTakeStoredUnitsCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int[] _units;
	private readonly bool _asDivision;

	/// <param name="units">The stored units' numbers, in the order they were chosen.</param>
	public CTakeStoredUnitsCommand(CCountryTag country, IEnumerable<int> units, bool asDivision)
	{
		_country = country;
		_units = units.ToArray();
		_asDivision = asDivision;
	}

	/// <summary>Refused whole where one of them is no longer stored or is in another depot, so that no division comes out short.</summary>
	public override bool MayExecute(CGameState state)
	{
		return state.Rules.Enhanced && state.Country(_country) is { } country && Find(country) is { } units
			&& CUnitStockpile.MayTakeOut(state, country, units) && (!_asDivision || CUnitStockpile.MayFormDivision(state, country, units));
	}

	public override void Execute(CGameState state)
	{
		CCountry country = state.Country(_country)!;
		CUnitStockpile.TakeOut(state, country, Find(country)!, _asDivision);
	}

	private List<CUnit>? Find(CCountry country)
	{
		var units = new List<CUnit>();
		foreach (int id in _units)
		{
			if (country.StoredUnits.Find(unit => unit.Id == id) is not { } unit || units.Contains(unit))
			{
				return null;
			}
			units.Add(unit);
		}
		return units.Count == 0 ? null : units;
	}
}
