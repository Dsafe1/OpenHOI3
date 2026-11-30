using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The air reserves whose arrival still owes a change of base's cost, under the enhanced fix <c>air_reserve_rebase</c>, in
/// an enhanced game's save, both ways (<c>docs/mechanics/fleetsandair.md</c>, section 5.1; <c>savegame.md</c>, section
/// 21): one list of ours at the top, the units' numbers. The units' orders stay the original's. A game with none writes
/// no key, and a faithful game none.
/// </summary>
public static class CSaveReserveRebase
{
	public const string Key = "openhoi_reserve_rebase";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (!state.Rules.Enhanced)
		{
			return;
		}
		var owed = new List<long>();
		foreach (CCountry country in state.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				if (!unit.IsRemoved && unit.Order == EUnitOrder.AirReserve && unit.Mission.RebaseOwed)
				{
					owed.Add(unit.Id);
				}
			}
		}
		if (owed.Count != 0)
		{
			owed.Sort();
			writer.Numbers(Key, owed);
		}
	}

	/// <summary>The list read back, once the units and their orders are: each unit on an air reserve given its debt; any other passed over.</summary>
	public static void Read(ClausewitzNode node, IReadOnlyDictionary<int, CUnit> units)
	{
		foreach (long id in node.Children.Select(value => CSaveValues.Whole(value.Value)))
		{
			if (units.TryGetValue((int)id, out CUnit? unit) && unit.Order == EUnitOrder.AirReserve)
			{
				unit.Mission.RebaseOwed = true;
			}
		}
	}
}
