using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// Several units standing together dealt out again so that a number of them are units of one template: the order of an
/// enhanced game's restructuring window (<c>docs/mechanics/restructure.md</c>). An enhanced game's alone - a faithful one
/// refuses it. It names its units, the template and the number itself, so it does the same on every machine and in a
/// replay; the template is the types asked for, each as often as a unit is to hold it, and the combined arms groups
/// asked for the same way.
///
/// Refused whole where the units may not be restructured together, a type or a group is not one of the game's, there
/// is not enough for so many units, or the province to send them to is no neighbour of theirs
/// (<see cref="CRestructure.MayForm"/>).
///
/// With a province named, each of the template's units is then sent there as a player's click sends a unit: asked the
/// click's whole test and the move order's own, and given its way by that order (<see cref="CMoveUnitCommand"/>). One
/// that may not go stays where it is, formed all the same.
/// </summary>
public sealed class CRestructureCommand : CCommand
{
	private readonly CCountryTag _owner;
	private readonly int[] _units;
	private readonly string[] _types;
	private readonly string[] _groups;
	private readonly int _count;
	private readonly int _destination;

	/// <param name="units">The units, in the order they were selected.</param>
	/// <param name="slots">The template: a place for each brigade, ship or wing a unit of it holds.</param>
	/// <param name="count">How many units of the template to form.</param>
	/// <param name="destination">The neighbouring province the units formed are sent to after; nought for none.</param>
	public CRestructureCommand(CCountryTag owner, IEnumerable<int> units, IEnumerable<CRestructureSlot> slots, int count,
		int destination = 0)
	{
		_destination = destination;
		_owner = owner;
		_units = units.ToArray();
		var types = new List<string>();
		var groups = new List<string>();
		foreach (CRestructureSlot slot in slots)
		{
			if (slot.Type is { } type)
			{
				types.Add(type.Key);
			}
			else
			{
				groups.Add(slot.Group);
			}
		}
		_types = types.ToArray();
		_groups = groups.ToArray();
		_count = count;
	}

	public override string ToString() => $"{_owner} forms {_count} units of {_types.Length + _groups.Length} from {_units.Length}"
		+ (_destination != 0 ? $" and sends them to {_destination}" : "");

	public override bool MayExecute(CGameState state)
	{
		return state.Country(_owner) is { } country && Units(state) is { } units && Slots(state) is { } slots
			&& CRestructure.MayForm(state, country, units, slots, _count, _destination);
	}

	public override void Execute(CGameState state)
	{
		if (state.Country(_owner) is not { } country || Units(state) is not { } units || Slots(state) is not { } slots
			|| !CRestructure.MayForm(state, country, units, slots, _count, _destination))
		{
			return;
		}
		List<CUnit> formed = CRestructure.Apply(state, country, units, CRestructure.Plan(state, country, units, slots, _count));
		if (_destination == 0)
		{
			return;
		}
		// Each sent as a click sends one: the click's whole test, then the move order's own, and that order's giving of the way.
		CProvince goal = state.Province(_destination);
		foreach (CUnit unit in formed)
		{
			if (unit.IsRemoved || unit.SubUnits.Count == 0 || unit.Location == _destination)
			{
				continue;
			}
			var move = new CMoveUnitCommand(_owner, unit.Id, _destination);
			if (CMovementRules.MayMoveTo(state, country, unit, goal) && move.MayExecute(state))
			{
				move.Execute(state);
			}
		}
	}

	/// <summary>The command's units in its order, or null where one is not the owner's or not in the game.</summary>
	private List<CUnit>? Units(CGameState state)
	{
		var units = new List<CUnit>();
		foreach (int id in _units)
		{
			if (CUnitFinder.Find(state, _owner, id) is not { IsRemoved: false } unit)
			{
				return null;
			}
			units.Add(unit);
		}
		return units;
	}

	/// <summary>The template, or null where a type or a group is not one of the game's.</summary>
	private List<CRestructureSlot>? Slots(CGameState state)
	{
		var slots = new List<CRestructureSlot>();
		foreach (string key in _types)
		{
			if (!state.SubUnitTypes.TryGetValue(key, out CSubUnitType? type))
			{
				return null;
			}
			slots.Add(CRestructureSlot.Of(type));
		}
		foreach (string name in _groups)
		{
			CCombinedArmsGroup? group = state.CombinedArmsGroups.FirstOrDefault(
				each => each.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
			if (group is null)
			{
				return null;
			}
			slots.Add(CRestructureSlot.OfGroup(group.Name));
		}
		return slots;
	}
}
