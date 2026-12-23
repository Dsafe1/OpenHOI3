using System.Collections.Generic;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country ordering one of its units to a province. The way there is worked out when
/// the command runs, so every machine works out the same one. It replaces the path the
/// unit has, or with <c>append</c> starts where that path ends and is added to it. A
/// unit with no way there keeps what it had. See <c>docs/mechanics/movement.md</c>,
/// section 1.
///
/// A land unit and a fleet take it; a fleet a player orders only within its range - the original asks it where the player
/// orders (<c>CUnit::OrderToProvince</c>, the orders window), not in the command, so the AI's own move asks none
/// (<c>reversing/findings/FINDINGS-liveread.md</c>, section 84). It leaves the unit with no order. An air unit takes it
/// from a player's right click while it is in a battle, which sends it straight there with nothing asked
/// (<c>CUnit::OrderToProvince</c>; <c>docs/mechanics/fleetsandair.md</c>, section 4): the route alone decides, and the
/// unit leaves its battle as any unit given a way does. Otherwise an air unit is sent by an order of its own - see
/// <c>CSetUnitOrderCommand</c> - and the AI's move takes none (ours: the AI sends its air units by orders).
/// </summary>
public sealed class CMoveUnitCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int _unit;
	private readonly int _province;
	private readonly bool _append;
	private readonly ERouteSafety _landSafety;
	private readonly bool _ai;
	private readonly CCountryTag[]? _avoid;

	/// <param name="landSafety">How a land unit's way keeps clear of the enemy: the original command's two flags, which the
	/// AI sets and a player's click does not.</param>
	/// <param name="ai">The AI's own move, the original's <c>CEU3AI::MoveUnit</c>: a fleet's range is not asked.</param>
	/// <param name="avoid">Ours: the countries its way keeps out of, which every machine is told so that all work out the same
	/// way (<c>docs/mechanics/moving.md</c>, section 11.8).</param>
	public CMoveUnitCommand(CCountryTag country, int unit, int province, bool append = false,
		ERouteSafety landSafety = ERouteSafety.Plain, bool ai = false, CCountryTag[]? avoid = null)
	{
		_country = country;
		_unit = unit;
		_province = province;
		_append = append;
		_landSafety = landSafety;
		_ai = ai;
		_avoid = avoid;
	}

	public override string ToString() => $"move unit {_unit} to {_province}";

	public override bool MayExecute(CGameState state)
	{
		if (state.Country(_country) is not { } country || Find(country) is not { } unit)
		{
			return false;
		}
		if ((unit.Kind == EUnitKind.Air && _ai) || unit.Location <= 0 || unit.SubUnits.Count == 0
			|| _province <= 0 || _province >= state.Provinces.Count)
		{
			return false;
		}
		// An air unit's click asks nothing, and neither does the original's command: whether it may stand there is the
		// route's to ask (movement.md, section 1).
		if (unit.Kind == EUnitKind.Air)
		{
			return true;
		}
		if (unit.Kind == EUnitKind.Navy && !_ai && !CUnitOrders.IsInRange(state, unit, unit.Order, state.Province(_province)))
		{
			return false;
		}
		// Not the whole test of CMovementRules.MayMoveTo: the original's command asks none of it; whoever posts the command
		// - the click, the AI's MoveUnit - asks the whole of it first.
		return CMovementRules.MayCommandMoveTo(state, country, unit, state.Province(_province));
	}

	public override void Execute(CGameState state)
	{
		CCountry country = state.Country(_country)!;
		CUnit unit = Find(country)!;
		// A fleet in a battle is not given its way at once: the province is kept and it
		// starts counting the hours until it may break away.
		if (CNavalDisengage.Defer(state, unit, _province))
		{
			return;
		}
		bool append = _append && unit.IsMoving;
		int from = append ? unit.Path[^1] : unit.Location;
		List<int>? route = CRouteFinder.Find(state, country, unit, from, _province, landSafety: _landSafety, avoid: _avoid);
		if (route is not null)
		{
			// A unit ordered away from a battle leaves it, and falls back if it was holding ground.
			CCombats.LeaveForMarch(state, unit);
			// An enhanced game's fix plane_passenger_march: a land unit aboard an air unit gets off before it marches.
			Transport.CAirTransport.LeaveForMarch(state, unit);
			CMovement.SetPath(unit, route, clear: !append);
			// A landing on a player's ground is noted for the warning (transport.md, section 11).
			Transport.CInvasionWarnings.Note(state, unit);
			CUnitOrders.Clear(unit);
			// A plain move empties both of the land orders window's dates (landorders.md, section 5).
			unit.NotBeforeHour = null;
			unit.ArriveNotBeforeHour = null;
		}
	}

	private CUnit? Find(CCountry country)
	{
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.Id == _unit)
			{
				return unit;
			}
		}
		return null;
	}
}
