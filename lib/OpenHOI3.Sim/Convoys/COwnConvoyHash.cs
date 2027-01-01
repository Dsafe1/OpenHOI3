using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Replay;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// What a country holds of own convoys, marked seas and danger known, in the game's fingerprint (<see cref="CStateHash"/>):
/// nothing where it has none of it, so that every other game's fingerprint is what it was. The convoys of a game are not in
/// it otherwise, and so an own one goes in whole. See <c>docs/mechanics/ownconvoys.md</c>, section 6.
/// </summary>
internal static class COwnConvoyHash
{
	public static bool Has(CGameState state, CCountry country)
	{
		return country.SeaMarks.Count > 0 || country.ConvoyDanger.Count > 0 || CConvoyLookAgain.IsWarChangeFresh(state, country)
			|| country.Convoys.Exists(convoy => convoy.IsOwn);
	}

	public static void Add(CHasher hash, CGameState state, CCountry country)
	{
		hash.Add(country.SeaMarks.Count);
		foreach ((int province, ESeaMark mark) in country.SeaMarks)
		{
			hash.Add(province);
			hash.Add((int)mark);
			hash.Add(country.SeaMarksByHand.Contains(province));
		}
		hash.Add(country.ConvoyDanger.Count);
		foreach ((int province, int danger) in country.ConvoyDanger)
		{
			hash.Add(province);
			hash.Add(danger);
		}
		hash.Add(CConvoyLookAgain.IsWarChangeFresh(state, country) ? country.LastWarChangeHour : 0);
		foreach (CConvoy convoy in country.Convoys.Where(convoy => convoy.IsOwn))
		{
			foreach (int figure in new[] { convoy.Id, convoy.Start, convoy.End, convoy.Transports, convoy.Escorts, convoy.KeepTransports, convoy.KeepEscorts })
			{
				hash.Add(figure);
			}
			hash.Add(convoy.IsByHand);
			foreach (bool carries in convoy.Carries)
			{
				hash.Add(carries);
			}
		}
	}
}
