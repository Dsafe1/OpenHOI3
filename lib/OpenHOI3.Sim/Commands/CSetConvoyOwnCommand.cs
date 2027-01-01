using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country's convoy marked as its own, or the mark taken off - which gives it back to the automatic upkeep, and the
/// numbers it was to keep go with it. See <c>docs/mechanics/ownconvoys.md</c>, section 5.
/// </summary>
public sealed class CSetConvoyOwnCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int _convoy;
	private readonly bool _own;

	public CSetConvoyOwnCommand(CCountryTag country, int convoy, bool own)
	{
		_country = country;
		_convoy = convoy;
		_own = own;
	}

	/// <summary>Why it would be dropped, were it run now.</summary>
	public EOwnConvoyRefusal Refusal(CGameState state) => COwnConvoyOrders.RefuseMark(state, _country, _convoy, _own);

	public override bool MayExecute(CGameState state) => Refusal(state) == EOwnConvoyRefusal.None;

	public override void Execute(CGameState state)
	{
		CCountry country = state.Country(_country)!;
		CConvoy convoy = COwnConvoyOrders.Find(country, _convoy)!;
		convoy.IsOwn = _own;
		convoy.IsByHand = _own;
		if (!_own)
		{
			convoy.KeepTransports = CConvoy.AsNeeded;
			convoy.KeepEscorts = CConvoy.AsNeeded;
		}
		country.NoteConvoysChanged();
	}
}
