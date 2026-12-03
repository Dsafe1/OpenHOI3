using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Transport;

/// <summary>
/// The enhanced fix <c>stranded_at_sea</c>: a land unit left standing at sea with nothing carrying it is taken out of the
/// game in the day's pass. See <c>docs/mechanics/transport.md</c>, section 5.
/// </summary>
public static class CStranded
{
	/// <summary>
	/// Whether a unit is stranded: a land unit placed in a sea province, aboard no fleet and no plane, with no way to go and
	/// in no battle. A unit landing from the sea without a fleet, as some files an event loads put one, still has its way
	/// ashore, and one fighting its landing is in a battle; neither is stranded until its way is shut.
	/// </summary>
	public static bool IsStranded(CGameState state, CUnit unit)
	{
		return !unit.IsRemoved && CMovementRules.IsLandUnit(unit) && unit.Location > 0
			&& unit.Location < state.Provinces.Count && state.Province(unit.Location).IsSea
			&& unit.Transport is null && unit.Plane is null && !unit.IsMoving && !unit.IsFighting;
	}

	/// <summary>
	/// The day's look, in an enhanced game with the fix: every stranded unit of every country, found first and then taken
	/// out of the game in the order found - a headquarters' units going to the top of its country's, as any removed
	/// headquarters' do. Nothing in a game without the fix, where they stand as the original leaves them.
	/// </summary>
	public static void RemoveDaily(CGameState state)
	{
		if (!state.Rules.Has(EFix.StrandedAtSea))
		{
			return;
		}
		List<CUnit>? stranded = null;
		foreach (CCountry country in state.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				if (IsStranded(state, unit))
				{
					(stranded ??= new List<CUnit>()).Add(unit);
				}
			}
		}
		if (stranded is null)
		{
			return;
		}
		foreach (CUnit unit in stranded)
		{
			if (!unit.IsRemoved)
			{
				CPendingUnitRemovals.Remove(state, unit, EUnitRemoval.Stranded);
			}
		}
	}
}
