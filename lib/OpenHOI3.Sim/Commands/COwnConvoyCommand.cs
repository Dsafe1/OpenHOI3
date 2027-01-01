using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// An own convoy made between two harbours of a country's: an enhanced game's, with the
/// choice <c>own_convoys</c>. An automatic one between the same two becomes it, and one it stands in for hands its ships
/// over; otherwise it starts with none and waits for the sharing out. See <c>docs/mechanics/ownconvoys.md</c>, section 5.
/// </summary>
public sealed class COwnConvoyCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int _from;
	private readonly int _to;
	private readonly bool _supply;
	private readonly bool _byAi;

	/// <param name="supply">Supplies and fuel, or the four resources.</param>
	/// <param name="byAi">The AI gives it, and not a player, whose convoy it leaves alone ever after.</param>
	public COwnConvoyCommand(CCountryTag country, int from, int to, bool supply, bool byAi = false)
	{
		_country = country;
		_from = from;
		_to = to;
		_supply = supply;
		_byAi = byAi;
	}

	/// <summary>Why it would be dropped, were it run now.</summary>
	public EOwnConvoyRefusal Refusal(CGameState state) => COwnConvoyOrders.Refuse(state, _country, _from, _to, _supply);

	public override bool MayExecute(CGameState state) => Refusal(state) == EOwnConvoyRefusal.None;

	public override void Execute(CGameState state)
	{
		COwnConvoyOrders.Make(state, state.Country(_country)!, _from, _to, _supply).IsByHand = !_byAi;
	}
}
