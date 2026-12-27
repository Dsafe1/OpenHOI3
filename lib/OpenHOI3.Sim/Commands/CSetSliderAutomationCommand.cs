using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// The production screen's slider automation set, 0 Manual Control to 3 Prioritize Reinforcement; a level above nought
/// sets the sliders by it at once, as the original's arrow does - the clock running or not - and each day after. At first
/// the first setting waited for the next hour. See <c>docs/mechanics/frontend.md</c>, section 4.4;
/// <c>docs/mechanics/ministers.md</c>, section 5.
/// </summary>
public sealed class CSetSliderAutomationCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int _level;

	public CSetSliderAutomationCommand(CCountryTag country, int level)
	{
		_country = country;
		_level = level;
	}

	public override bool MayExecute(CGameState state)
	{
		return state.Played.Contains(_country) && _level is >= 0 and < CPlayerAutomation.SliderLevels;
	}

	public override void Execute(CGameState state)
	{
		state.AutomationOf(_country).Sliders = _level;
		if (_level > 0)
		{
			CProductionAi.BalancePlayerNow(state, state.Country(_country)!);
		}
	}
}
