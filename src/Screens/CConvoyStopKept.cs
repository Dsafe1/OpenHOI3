using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Screens;

/// <summary>
/// Why a convoy does not sail, kept for what asks it every frame - its window, its row's tooltip - and looked for again only
/// as an hour or a command has run or another convoy is asked for: a way may have to be looked for. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed class CConvoyStopKept
{
	private readonly CSimulation _simulation;
	private CConvoy? _for;
	private long _at;
	private CConvoyStop _stop = CConvoyStop.Sails;

	public CConvoyStopKept(CSimulation simulation)
	{
		_simulation = simulation;
	}

	public CConvoyStop Of(CConvoy convoy)
	{
		if (_for != convoy || _at != _simulation.Executed)
		{
			(_for, _at) = (convoy, _simulation.Executed);
			_stop = CConvoyStop.Of(_simulation.State, CSupplyNetworks.Refresh(_simulation.State), convoy);
		}
		return _stop;
	}
}
