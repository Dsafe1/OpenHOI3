using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A brigade changed into another type. <b>The brigade is gone the moment the order runs</b>: its men and its name go to a line
/// of the queue, and cancelling the line gives back the men and not the brigade. Neither the men nor the IC are asked for, and
/// whether the type is on the brigade's list is left to the interface. See <c>docs/mechanics/upgrades.md</c>, section 2.
/// </summary>
public sealed class CUpgradeRegimentCommand : CCommand
{
	private readonly CCountryTag _owner;
	private readonly int _brigade;
	private readonly string _target;

	public CUpgradeRegimentCommand(CCountryTag owner, int brigade, string target)
	{
		_owner = owner;
		_brigade = brigade;
		_target = target;
	}

	public override bool MayExecute(CGameState state)
	{
		return CUnitFinder.FindSubUnit(state, _owner, _brigade) is { Unit: not null } brigade
			&& CBrigadeUpgrades.MayUpgradeWhereItStands(state, brigade)
			&& state.SubUnitTypes.TryGetValue(_target, out CSubUnitType? target)
			&& state.Country(_owner) is { } country && CUnitAvailability.StillBuildable(state, country, target) >= 1;
	}

	public override void Execute(CGameState state)
	{
		CBrigadeUpgrades.Start(state, CUnitFinder.FindSubUnit(state, _owner, _brigade)!, state.SubUnitTypes[_target]);
	}
}
