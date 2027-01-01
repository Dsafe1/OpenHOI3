using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// The own convoys' part in the day's sharing out of a country's ships (<see cref="CConvoyShips"/>): first in line for the
/// free ones, each to the number it is to keep, and one left short keeps what it has. Where the country has that sharing
/// switched off they have a small one of their own (<see cref="ShareAlone"/>). See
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
	/// The own convoys' ships where the country has the sharing out switched off, which is the switch of the automatic ones: a
	/// number the player set is what it gets, from the free ships alone, and no other convoy's are moved. One that cannot sail
	/// or is idle gives its ships back. Escorts as needed are the original's rule again: what is over goes back, and more go
	/// only to one that lost a ship in the last hundred days.
	/// </summary>
	public static void ShareAlone(CGameState state, CSupplyNetwork network, CCountry country)
	{
		if (Of(state, country) is not { } own)
		{
			return;
		}
		foreach (CConvoy convoy in country.Convoys)
		{
			if (!COwnConvoys.IsOwn(state, convoy))
			{
				continue;
			}
			if (COwnConvoys.CanSail(state, network, convoy))
			{
				CConvoyShips.Measure(state, network, convoy);
				if (own.Take(convoy))
				{
					continue;
				}
			}
			country.Transports += convoy.Transports;
			country.Escorts += convoy.Escorts;
			convoy.Transports = 0;
			convoy.Escorts = 0;
		}
		own.GiveBackTransports(country);
		own.FillTransports(country);
		own.ShareEscorts(country);
		foreach (CConvoy convoy in own._convoys)
		{
			if (KeepsEscorts(convoy))
			{
				continue;
			}
			int due = (convoy.Transports == 0 ? 0 : convoy.EscortsWanted) - convoy.Escorts;
			int moved = due < 0 ? due : CConvoyShips.WasAttackedLately(state, convoy) ? Math.Min(due, country.Escorts) : 0;
			country.Escorts -= moved;
			convoy.Escorts += moved;
		}
	}

	/// <summary>
	/// Takes in an own convoy that can sail, measured as every other is; a number it is to keep stands in for what it
	/// wants. Answers false for one that is idle: a run for resources with nothing to load and no number of its own.
	/// </summary>
	public bool Take(CConvoy convoy)
	{
		if (convoy.KeepTransports != CConvoy.AsNeeded)
		{
			convoy.TransportsWanted = convoy.KeepTransports;
		}
		else if (!convoy.IsSupply && !CResourceConvoys.HoldsResources(convoy.LoadingProduction))
		{
			return false;
		}
		if (KeepsEscorts(convoy))
		{
			convoy.EscortsWanted = convoy.KeepEscorts;
		}
		_convoys.Add(convoy);
		return true;
	}

	/// <summary>Whether an own convoy was given a number of escorts, which leaves it out of the sharing of the others'.</summary>
	public static bool KeepsEscorts(CConvoy convoy) => convoy.KeepEscorts != CConvoy.AsNeeded;

	/// <summary>Each over its number gives the rest back. Answers the transports they are short of between them.</summary>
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

	/// <summary>
	/// Each with a number of escorts gives back what is over it, and is filled to it from the free ones as far as those go.
	/// One left with no transports sends none. Answers how many they are to have between them, which are not the others' to share.
	/// </summary>
	public int ShareEscorts(CCountry country)
	{
		int due = 0;
		foreach (CConvoy convoy in _convoys)
		{
			int spare = convoy.Escorts - Escorts(convoy);
			if (KeepsEscorts(convoy) && spare > 0)
			{
				country.Escorts += spare;
				convoy.Escorts -= spare;
			}
		}
		foreach (CConvoy convoy in _convoys)
		{
			if (!KeepsEscorts(convoy))
			{
				continue;
			}
			due += Escorts(convoy);
			int given = Math.Min(Escorts(convoy) - convoy.Escorts, country.Escorts);
			if (given > 0)
			{
				country.Escorts -= given;
				convoy.Escorts += given;
			}
		}
		return due;
	}

	private static int Escorts(CConvoy convoy) => convoy.Transports == 0 ? 0 : convoy.KeepEscorts;
}
