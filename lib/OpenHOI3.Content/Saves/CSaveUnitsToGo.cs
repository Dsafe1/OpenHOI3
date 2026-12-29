using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The units queued to go at the hour's end, in an enhanced game's save, both ways (<c>docs/mechanics/savegame.md</c>,
/// section 34): one list of ours at the top, the units' numbers in the order queued. A game saved between a player's answer
/// to an event and the end of that hour would otherwise keep a unit the answer took. The original does not save its queue, a
/// faithful game's save has no key, and nor has one with nothing queued.
/// </summary>
public static class CSaveUnitsToGo
{
	public const string Key = "openhoi_units_to_go";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (state.Rules.Enhanced && state.PendingUnitRemovals.Count != 0)
		{
			writer.Numbers(Key, state.PendingUnitRemovals.ConvertAll(id => (long)id));
		}
	}

	/// <summary>The list read back, once the units are: each still there queued again, by the script as far as the save says.</summary>
	public static void Read(CGameState state, ClausewitzNode node, IReadOnlyDictionary<int, CUnit> units)
	{
		foreach (long id in node.Children.Select(value => CSaveValues.Whole(value.Value)))
		{
			if (units.TryGetValue((int)id, out CUnit? unit))
			{
				CPendingUnitRemovals.Queue(state, unit, EUnitRemoval.Script);
			}
		}
	}
}
