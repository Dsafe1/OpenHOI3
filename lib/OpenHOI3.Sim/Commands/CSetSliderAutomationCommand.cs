using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// The production screen's slider automation set, 0 Manual Control to 3 Prioritize Reinforcement; a level above nought
/// sets the sliders by it at once, as the original's arrow does - the clock running or not - and each day after. Until
/// 2026-11-29 the first setting waited for the next hour. See <c>docs/mechanics/frontend.md</c>, section 4.4;
/// <c>docs/mechanics/ministers.md</c>, section 5.
/// </summary>
public sealed class CSetSliderAutomationCommand : CCommand
{
	private readonly int _level;

	public CSetSliderAutomationCommand(int level)
	{
		_level = level;
	}

	public override bool MayExecute(CGameState state)
	{
		return _level is >= 0 and < CPlayerAutomation.SliderLevels;
	}

	public override void Execute(CGameState state)
	{
		state.Automation.Sliders = _level;
		if (_level > 0)
		{
			CProductionAi.BalancePlayers(state);
		}
	}
}
