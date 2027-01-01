using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// The own convoys' part in the day's sharing out of a country's transports (<see cref="CConvoyShips"/>): first in line for
/// the free ones, and one left short keeps what it has. Escorts they have by the same rule as every other. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 2.
/// </summary>
public sealed class COwnConvoyShips
{
	/// <summary>Those that take part, in the order of the country's list.</summary>
	private readonly List<CConvoy> _convoys = new();

	/// <summary>The part of a country's own convoys, or null where the game has none: the sharing is then the original's.</summary>
	public static COwnConvoyShips? Of(CGameState state, CCountry country)
	{
		return state.Rules.Chooses(EChoice.OwnConvoys) && country.Convoys.Exists(convoy => COwnConvoys.IsOwn(state, convoy))
			? new COwnConvoyShips()
			: null;
	}

	/// <summary>
	/// Takes in an own convoy that can sail, measured as every other is. Answers false for one that is idle: a run for
	/// resources with nothing to load.
	/// </summary>
	public bool Take(CConvoy convoy)
	{
		if (!convoy.IsSupply && !CResourceConvoys.HoldsResources(convoy.LoadingProduction))
		{
			return false;
		}
		_convoys.Add(convoy);
		return true;
	}

	/// <summary>Each over what it wants gives the rest back. Answers the transports they are short of between them.</summary>
	public int GiveBackTransports(CCountry country)
	{
		int shortOf = 0;
		foreach (CConvoy convoy in _convoys)
		{
			int spare = convoy.Transports - convoy.TransportsWanted;
			if (spare > 0)
			{
				country.Transports += spare;
				convoy.Transports -= spare;
			}
			else
			{
				shortOf -= spare;
			}
		}
		return shortOf;
	}

	/// <summary>
	/// Each is filled from the free transports, before any other convoy, as far as those go. Answers how many they want
	/// between them.
	/// </summary>
	public int FillTransports(CCountry country)
	{
		int wanted = 0;
		foreach (CConvoy convoy in _convoys)
		{
			wanted += convoy.TransportsWanted;
			int given = Math.Min(convoy.TransportsWanted - convoy.Transports, country.Transports);
			if (given > 0)
			{
				country.Transports -= given;
				convoy.Transports += given;
			}
		}
		return wanted;
	}
}
