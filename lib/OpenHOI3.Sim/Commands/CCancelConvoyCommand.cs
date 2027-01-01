using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country's convoy cancelled: off its list, its ships back in the free pools. It names the country, so that a host
/// refuses one for somebody else's. See <c>docs/mechanics/convoywindows.md</c>, section 5.
/// </summary>
public sealed class CCancelConvoyCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly int _convoy;

	public CCancelConvoyCommand(CCountryTag country, int convoy)
	{
		_country = country;
		_convoy = convoy;
	}

	/// <summary>An order of a recording made before the country was named has none, and is for whoever has the convoy.</summary>
	private (CCountry Owner, CConvoy Convoy)? Find(CGameState state)
	{
		return CConvoyMaker.Find(state, _convoy) is { } found && (!_country.IsValid || found.Owner.Tag == _country) ? found : null;
	}

	public override bool MayExecute(CGameState state) => Find(state) is not null;

	public override void Execute(CGameState state)
	{
		if (Find(state) is { } found)
		{
			CConvoyMaker.Remove(found.Owner, found.Convoy);
			found.Owner.NoteConvoysChanged();
		}
	}
}
