using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Missions;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country giving one of its fleets or air units an order for a province: a move, a
/// change of base, or for a fleet a mission, with how bold it is to be about it. The way
/// there is worked out when the command runs. See
/// <c>docs/mechanics/fleetsandair.md</c>, section 5, and
/// <c>docs/mechanics/navalmissions.md</c>.
/// </summary>
public sealed class CSetUnitOrderCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int _unit;
	private readonly EUnitOrder _order;
	private readonly int _province;
	private readonly int _stance;
	private readonly int _priority;
	private readonly int _convoy;
	private readonly int[] _provinces;
	private readonly int _time;
	private readonly long _endHour;
	private readonly long? _startHour;
	private readonly long? _arriveHour;
	private readonly int _target;
	private readonly bool _ai;
	private readonly CCountryTag[]? _avoid;

	/// <param name="stance">0 aggressive, which is what the orders window starts at; 1 defensive; 2 passive.</param>
	/// <param name="priority">From 0 to 4.</param>
	/// <param name="convoy">The number of the convoy an escort is to sail with.</param>
	/// <param name="provinces">An air mission: the provinces it covers. With none said, the order's own province.</param>
	/// <param name="time">An air mission: 0 by day, 1 by night, 2 both.</param>
	/// <param name="endHour">An air mission: the hour of the game after which it is over.</param>
	/// <param name="startHour">
	/// An air mission: the hour before which it does not fly. With none said, the hour it is given. A land unit's order:
	/// the hour before which the unit does not move, or none (<c>docs/mechanics/landorders.md</c>, section 3).
	/// </param>
	/// <param name="arriveHour">A land unit's order: the hour before which it does not arrive, or none.</param>
	/// <param name="target">
	/// The number of the unit the order names as its target, or nought: the enemy fleet the AI sends an intercept at
	/// (<c>docs/mechanics/moving.md</c>, section 14). One no longer in the game when the command runs is named by none.
	/// </param>
	/// <param name="ai">
	/// The AI's own order, the original's <c>CEU3AI::IssueUnitOrder</c>: a fleet's mission is not refused for its range, which
	/// the original asks only where the player orders (<c>reversing/findings/FINDINGS-liveread.md</c>, section 84).
	/// </param>
	/// <param name="avoid">Ours: the countries a redeployment's way keeps out of (<c>docs/mechanics/moving.md</c>, section 11.8).</param>
	public CSetUnitOrderCommand(CCountryTag country, int unit, EUnitOrder order, int province,
		int stance = CMission.Aggressive, int priority = 0, int convoy = 0,
		System.Collections.Generic.IReadOnlyList<int>? provinces = null, int time = CMission.DayAndNight,
		long endHour = CMission.NoEnd, long? startHour = null, long? arriveHour = null, int target = 0, bool ai = false,
		CCountryTag[]? avoid = null)
	{
		_ai = ai;
		_avoid = avoid;
		_target = target;
		_startHour = startHour;
		_arriveHour = arriveHour;
		_country = country;
		_unit = unit;
		_order = order;
		_province = province;
		_stance = stance;
		_priority = priority;
		_convoy = convoy;
		_provinces = provinces is null ? new[] { province } : System.Linq.Enumerable.ToArray(provinces);
		_time = time;
		_endHour = endHour;
	}

	public override string ToString() => $"order {_order} to unit {_unit} at {_province}";

	public override bool MayExecute(CGameState state)
	{
		if (state.Country(_country) is not { } country || Find(country) is not { } unit
			|| _province <= 0 || _province >= state.Provinces.Count
			|| _stance < CMission.Aggressive || _stance > CMission.Passive)
		{
			return false;
		}
		// The AI's strategic redeployment is asked what the original's command asks and no more: a land unit and a
		// province. An enemy's province at its end is no refusal, as the click's test makes it (FINDINGS-liveread.md,
		// section 122).
		if (_ai && _order == EUnitOrder.StrategicRedeployment)
		{
			return Movement.CMovementRules.IsLandUnit(unit);
		}
		return CUnitOrders.MayGive(state, country, unit, _order, state.Province(_province), _convoy, anyRange: _ai);
	}

	public override void Execute(CGameState state)
	{
		CCountry country = state.Country(_country)!;
		CUnitOrders.Give(state, country, Find(country)!, _order, _province, _stance, _priority, _convoy,
			_provinces, _time, _endHour, _startHour, _arriveHour,
			_target > 0 ? Revolts.CRebelFactions.FindUnit(state, _target) : null, _avoid);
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
