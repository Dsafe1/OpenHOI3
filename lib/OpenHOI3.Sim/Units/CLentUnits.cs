using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// Every unit on loan, found in one walk of every country's units and kept for one pass of the officers' count
/// (<see cref="COfficers.Update"/>): by its lender, each with the country whose list it stands in, in the order of the
/// countries and each country's units in the order of its walk. It answers what each lender's own walk of the other
/// members' units would - the units it has lent to another member of its own faction - without each member of a faction
/// walking every other's.
///
/// What it answers hangs on every country's units, each unit's lender and every country's faction; it is made for one pass,
/// in which none of them changes, and kept nowhere. <c>docs/performance.md</c>, section 17.
/// </summary>
public sealed class CLentUnits
{
	private readonly Dictionary<CCountryTag, List<(CCountry Holder, CUnit Unit)>> _byLender = new();

	public CLentUnits(CGameState state)
	{
		foreach (CCountry holder in state.Countries)
		{
			if (holder.Faction.Length == 0)
			{
				continue;                                    // no lender's faction can be the holder's
			}
			foreach (CUnit unit in holder.AllUnits())
			{
				if (unit.Lender is { } lender)
				{
					if (!_byLender.TryGetValue(lender, out List<(CCountry, CUnit)>? units))
					{
						_byLender[lender] = units = new List<(CCountry, CUnit)>();
					}
					units.Add((holder, unit));
				}
			}
		}
	}

	/// <summary>
	/// Fills <paramref name="lentOut"/> with the units <paramref name="country"/> has lent to another member of its own
	/// faction; empty for a country with none.
	/// </summary>
	public void Of(CCountry country, List<CUnit> lentOut)
	{
		lentOut.Clear();
		if (country.Faction.Length == 0 || !_byLender.TryGetValue(country.Tag, out List<(CCountry Holder, CUnit Unit)>? units))
		{
			return;
		}
		foreach ((CCountry holder, CUnit unit) in units)
		{
			if (holder != country && holder.Faction == country.Faction)
			{
				lentOut.Add(unit);
			}
		}
	}
}
