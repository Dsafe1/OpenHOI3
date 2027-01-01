using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// How many transports and escorts an own convoy is to keep, each from 0 to 999 or <see cref="CConvoy.AsNeeded"/>. The
/// ships move with the day's sharing out. See <c>docs/mechanics/ownconvoys.md</c>, section 5.
/// </summary>
public sealed class CKeepConvoyShipsCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int _convoy;
	private readonly int _transports;
	private readonly int _escorts;

	public CKeepConvoyShipsCommand(CCountryTag country, int convoy, int transports, int escorts)
	{
		_country = country;
		_convoy = convoy;
		_transports = transports;
		_escorts = escorts;
	}

	/// <summary>Why it would be dropped, were it run now.</summary>
	public EOwnConvoyRefusal Refusal(CGameState state) => COwnConvoyOrders.RefuseKeep(state, _country, _convoy, _transports, _escorts);

	public override bool MayExecute(CGameState state) => Refusal(state) == EOwnConvoyRefusal.None;

	public override void Execute(CGameState state)
	{
		CConvoy convoy = COwnConvoyOrders.Find(state.Country(_country)!, _convoy)!;
		convoy.KeepTransports = _transports;
		convoy.KeepEscorts = _escorts;
		convoy.IsByHand = true;
	}
}
