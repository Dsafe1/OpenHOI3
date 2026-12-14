using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the restructuring window holds while it is up: the selected units, the template put together so far, how many
/// units of it are wanted, and whether the brigades of the combined arms base groups - the headquarters a division is
/// built on - are taken group by group. It answers the two lists, what may be added, the plan and the order. Nothing of
/// it is the game's: the game is changed by the order alone. See <c>docs/mechanics/restructure.md</c>, section 6.
/// </summary>
public sealed class CRestructureDesign
{
	private readonly CGameState _state;
	private readonly CCountry _country;
	private readonly List<CUnit> _units;
	private readonly List<CRestructureSlot> _template = new();
	private bool _grouped;
	private bool _countChosen;
	private int _count;
	private int _destination;

	/// <param name="grouped">Whether the base groups' brigades are taken group by group; a land unit's alone.</param>
	/// <param name="destination">The province the units formed are sent to as the window comes up - the choice of the
	/// window before it; taken only where these units may be sent there, and staying otherwise.</param>
	public CRestructureDesign(CGameState state, CCountry country, IReadOnlyList<CUnit> units, bool grouped, int destination = 0)
	{
		_state = state;
		_country = country;
		_units = units.ToList();
		_grouped = grouped;
		if (destination != 0 && Destinations().Exists(province => province.Id == destination))
		{
			_destination = destination;
		}
	}

	/// <summary>The province the units stand in; nought with no units.</summary>
	public int Location => _units.Count > 0 ? _units[0].Location : 0;

	public IReadOnlyList<CUnit> Units => _units;

	public bool IsLand => _units.Count > 0 && CRestructure.BranchOf(_units[0]) == EUnitBranch.Land;

	/// <summary>The template: a place for each brigade, ship or wing of one unit, in the order they were added.</summary>
	public IReadOnlyList<CRestructureSlot> Template => _template;

	/// <summary>How many units of the template the selection is enough for.</summary>
	public int Most => CRestructure.Most(_units, _template);

	/// <summary>The most places a template may have: a division's brigades for land units, no end for the others.</summary>
	public int SizeLimit => IsLand ? CUnitAvailability.MostBrigades(_state, _country) : int.MaxValue;

	/// <summary>
	/// How many units are to be formed: as many as there is enough for, until the player says a number - which then
	/// stands, held to what there is enough for.
	/// </summary>
	public int Count => _count;

	/// <summary>
	/// Whether the base groups' brigades are taken group by group. Turned on, a place of the template for a type of such
	/// a group becomes a place for the group; turned off, the group's places go, there being no type to put for them.
	/// </summary>
	public bool Grouped
	{
		get => _grouped;
		set
		{
			if (_grouped == value)
			{
				return;
			}
			_grouped = value;
			for (int index = _template.Count - 1; index >= 0; index--)
			{
				if (_template[index].Type is { } type)
				{
					_template[index] = SlotFor(type);
				}
				else
				{
					_template.RemoveAt(index);
				}
			}
			Settle();
		}
	}

	/// <summary>What stands for a type in the lists: its base group where those are taken as one, else itself.</summary>
	public CRestructureSlot SlotFor(CSubUnitType type)
	{
		if (_grouped && IsLand && type.UnitGroup.Length != 0)
		{
			foreach (CCombinedArmsGroup group in _state.CombinedArmsGroups)
			{
				if (group.IsBase && group.Name.Equals(type.UnitGroup, StringComparison.OrdinalIgnoreCase))
				{
					return CRestructureSlot.OfGroup(group.Name);
				}
			}
		}
		return CRestructureSlot.Of(type);
	}

	/// <summary>
	/// The left list: a line for everything the selected units hold that may be moved, sorted as the lists a brigade is
	/// built from start - by priority, the highest first, equals in the order the game holds the types.
	/// </summary>
	public List<CRestructureRow> Available()
	{
		return Rows(onlyTemplate: false);
	}

	/// <summary>The template's own list: a line for each thing it asks for, with how many, sorted the same way.</summary>
	public List<CRestructureRow> TemplateRows()
	{
		return Rows(onlyTemplate: true);
	}

	private List<CRestructureRow> Rows(bool onlyTemplate)
	{
		var slots = new List<CRestructureSlot>();
		var types = new Dictionary<CRestructureSlot, Dictionary<CSubUnitType, int>>();
		foreach (CSubUnit subUnit in CRestructure.Pool(_units))
		{
			CRestructureSlot slot = SlotFor(subUnit.Type);
			if (!types.TryGetValue(slot, out Dictionary<CSubUnitType, int>? counts))
			{
				counts = new Dictionary<CSubUnitType, int>();
				types[slot] = counts;
				slots.Add(slot);
			}
			counts[subUnit.Type] = counts.GetValueOrDefault(subUnit.Type) + 1;
		}
		var rows = new List<CRestructureRow>();
		foreach (CRestructureSlot slot in slots)
		{
			int each = _template.Count(asked => asked == slot);
			if (onlyTemplate && each == 0)
			{
				continue;
			}
			List<(CSubUnitType Type, int Count)> held = types[slot]
				.OrderByDescending(pair => PriorityOf(pair.Key)).ThenBy(pair => pair.Key.DatabaseIndex)
				.Select(pair => (pair.Key, pair.Value)).ToList();
			rows.Add(new CRestructureRow(slot, held, held.Sum(pair => pair.Count), each, PriorityOf(held[0].Type),
				CCombinedArms.GroupNumber(_state, held[0].Type)));
		}
		return rows.OrderByDescending(row => row.Priority).ThenBy(row => row.Types[0].Type.DatabaseIndex).ToList();
	}

	private static long PriorityOf(CSubUnitType type) => type.Stats[CSubUnitType.Priority].Raw / CFixedPoint.Scale;

	/// <summary>Whether one more of it may be added: the template has room, and there is enough for one such unit.</summary>
	public bool MayAdd(CRestructureSlot slot)
	{
		if (_template.Count >= SizeLimit)
		{
			return false;
		}
		var with = new List<CRestructureSlot>(_template) { slot };
		return CRestructure.Most(_units, with) >= 1;
	}

	/// <summary>Adds one place to the template where it may be added.</summary>
	public bool Add(CRestructureSlot slot)
	{
		if (!MayAdd(slot))
		{
			return false;
		}
		_template.Add(slot);
		Settle();
		return true;
	}

	/// <summary>Takes one such place out of the template, the last added.</summary>
	public bool Remove(CRestructureSlot slot)
	{
		int at = _template.LastIndexOf(slot);
		if (at < 0)
		{
			return false;
		}
		_template.RemoveAt(at);
		Settle();
		return true;
	}

	/// <summary>The player's own number, held from one - or nought, with nothing to form - to what there is enough for.</summary>
	public void SetCount(int count)
	{
		_countChosen = true;
		_count = count;
		Settle();
	}

	/// <summary>As many as there is enough for, and so again as the template changes.</summary>
	public void ToMost()
	{
		_countChosen = false;
		Settle();
	}

	/// <summary>
	/// Holds the number to what the units are enough for now, and lets go of a province the units may no longer be sent
	/// to: asked when what they hold has changed under the window, and as it is written.
	/// </summary>
	public void Refresh()
	{
		Settle();
		if (_destination != 0 && !Destinations().Exists(province => province.Id == _destination))
		{
			_destination = 0;
		}
	}

	/// <summary>Whether the units formed can be sent anywhere at all: land units and fleets, not air units.</summary>
	public bool OffersDestination => _units.Count > 0 && CRestructure.BranchOf(_units[0]) != EUnitBranch.Air;

	/// <summary>The neighbours the units formed may be sent to, round the compass from the north by the east.</summary>
	public List<CProvince> Destinations()
	{
		return CRestructure.Destinations(_state, _country, _units);
	}

	/// <summary>The neighbour the units formed are sent to once they are formed; nothing where they stay.</summary>
	public CProvince? Destination => _destination != 0 ? _state.Province(_destination) : null;

	/// <summary>
	/// The next choice, or the one before: staying, then each neighbour in turn, and round again. A choice the units may
	/// no longer be sent to counts as staying.
	/// </summary>
	public void StepDestination(bool forward)
	{
		List<CProvince> offered = Destinations();
		// Nought is staying; a neighbour is its place in the list and one.
		int at = offered.FindIndex(province => province.Id == _destination) + 1;
		at = (at + (forward ? 1 : offered.Count)) % (offered.Count + 1);
		_destination = at == 0 ? 0 : offered[at - 1].Id;
	}

	private void Settle()
	{
		int most = Most;
		_count = _countChosen ? Math.Clamp(_count, Math.Min(1, most), most) : most;
	}

	/// <summary>Whether the order may be given: something to form, and the game would take it.</summary>
	public bool MayExecute => _count >= 1 && CRestructure.MayForm(_state, _country, _units, _template, _count, _destination);

	/// <summary>What the order would do, or nothing where it may not be given.</summary>
	public CRestructurePlan? Plan()
	{
		return MayExecute ? CRestructure.Plan(_state, _country, _units, _template, _count) : null;
	}

	/// <summary>The order, or nothing where it may not be given.</summary>
	public CRestructureCommand? Order()
	{
		return MayExecute
			? new CRestructureCommand(_country.Tag, _units.Select(unit => unit.Id), _template, _count, _destination)
			: null;
	}

	/// <summary>
	/// The combined arms bonus a unit of the template would have, as the division designer reckons a design's - a group's
	/// place counted as a brigade of that group.
	/// </summary>
	public CFixedPoint CombinedArms()
	{
		var types = new List<CSubUnitType>();
		foreach (CRestructureRow row in TemplateRows())
		{
			if (row.Shown is { } type)
			{
				types.Add(type);
			}
		}
		return CCombinedArms.Bonus(_state, _country, types);
	}
}
