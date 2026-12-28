using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A land unit broken up into one unit for each brigade, an enhanced game's own button (<c>docs/mechanics/unitpanel.md</c>,
/// section 7.2): refused where the button is greyed. The new units take the next numbers as it runs. The selection that
/// follows is the client's.
/// </summary>
public sealed class CBreakUpUnitCommand : CCommand
{
	private readonly CCountryTag _owner;
	private readonly int _unit;

	public CBreakUpUnitCommand(CCountryTag owner, int unit)
	{
		_owner = owner;
		_unit = unit;
	}

	public override bool MayExecute(CGameState state)
	{
		return state.Rules.Enhanced && state.Country(_owner) is not null
			&& CUnitFinder.Find(state, _owner, _unit) is { IsRemoved: false } unit && CUnitSplit.MayBreakUp(unit);
	}

	public override void Execute(CGameState state)
	{
		CUnitSplit.BreakUp(state, state.Country(_owner)!, CUnitFinder.Find(state, _owner, _unit)!);
	}
}
