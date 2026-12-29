using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The units queued to go at the hour's end, in an enhanced game's save, both ways (<c>docs/mechanics/savegame.md</c>,
/// section 34): one block of ours at the top, each unit's number and why it goes, in the order queued - the reason tells
/// <c>on_unit_lost</c> a loss from a unit a script took. A game saved between a player's answer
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
			writer.Begin(Key);
			foreach (int id in state.PendingUnitRemovals)
			{
				writer.Word(id.ToString(CultureInfo.InvariantCulture), state.Playthrough.WaitingReason(id).ToString());
			}
			writer.End();
		}
	}

	/// <summary>The list read back, once the units are: each still there queued again for its reason. A number alone, as a save once held it, went by a script.</summary>
	public static void Read(CGameState state, ClausewitzNode node, IReadOnlyDictionary<int, CUnit> units)
	{
		foreach (ClausewitzNode entry in node.Children)
		{
			if (units.TryGetValue((int)CSaveValues.Whole(entry.Key ?? entry.Value), out CUnit? unit))
			{
				EUnitRemoval reason = entry.Key is not null && Enum.TryParse(entry.Value, out EUnitRemoval said) ? said : EUnitRemoval.Script;
				CPendingUnitRemovals.Queue(state, unit, reason);
			}
		}
	}
}
