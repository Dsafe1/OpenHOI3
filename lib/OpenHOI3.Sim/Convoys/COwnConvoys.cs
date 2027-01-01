using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// The convoys a country keeps as its own beside the automatic ones, an enhanced game's with the choice
/// <see cref="EChoice.OwnConvoys"/>: what the upkeep may not do with one, how it counts one and gives way to it, and when
/// one sails. Everything here answers as the original has it for a convoy that is not own, and with the choice off for
/// every convoy. See <c>docs/mechanics/ownconvoys.md</c>, section 2.
/// </summary>
public static class COwnConvoys
{
	/// <summary>Whether a convoy is its country's own. Never a trade or a lend-lease one: those are made and ended by what they serve.</summary>
	public static bool IsOwn(CGameState state, CConvoy convoy)
	{
		return convoy.IsOwn && !convoy.IsTrade && !convoy.IsLendLease && state.Rules.Chooses(EChoice.OwnConvoys);
	}

	/// <summary>
	/// Whether a convoy loads no more than lies there: in a game with the choice each for supplies or resources, own or
	/// automatic. The original holds none, and one with ships to spare takes more than there is and leaves the harbour owing
	/// it. Its automatic ones have some to spare for a day at most and its window gives none more than it wants, where
	/// an own one may keep three times that for good, and may be given back with them.
	/// </summary>
	public static bool HoldsLoads(CGameState state, CConvoy convoy)
	{
		return !convoy.IsTrade && !convoy.IsLendLease && state.Rules.Chooses(EChoice.OwnConvoys);
	}

	/// <summary>Whether a convoy has a way and may take it, with ships or without.</summary>
	public static bool CanSail(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		return convoy.Path.Count >= 2 && CConvoyRules.IsRouteUsable(state, network, convoy);
	}

	/// <summary>Whether the upkeep reckons with a convoy: with every one but an own one that cannot sail, which is as if it were not there.</summary>
	public static bool IsReckonedWith(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		return !IsOwn(state, convoy) || CanSail(state, network, convoy);
	}

	/// <summary>
	/// What of its harbour's capacity a supply convoy of a country's meets of a block's need: an automatic one the whole,
	/// manned or not, as the original counts it; an own one as much as it is manned for, at most the whole. That is with
	/// the free transports it can be given the same night: counted empty, one just made
	/// would have automatic send a convoy to the next harbour as well.
	/// </summary>
	public static long Meets(CGameState state, CCountry country, CConvoy convoy, long capacity)
	{
		if (!IsOwn(state, convoy))
		{
			return capacity;
		}
		int wanted = CConvoyRules.DesiredTransports(state, convoy);
		long manned = Math.Min(convoy.KeepTransports == CConvoy.AsNeeded ? wanted : convoy.KeepTransports, convoy.Transports + country.Transports);
		return capacity * Math.Min(manned * CFixedPoint.Scale / wanted, CFixedPoint.Scale) / CFixedPoint.Scale;
	}

	/// <summary>
	/// Whether an own convoy's two ends are still what such a convoy runs between. For supplies, both the country's and the
	/// start in the block its capital stands on: from anywhere else a sailing loads what lies in the harbour and puts it in
	/// the stockpile, the wrong way about. For resources the same turned round: out of another block, its own or a
	/// puppet's, into that one.
	/// </summary>
	public static bool EndsHold(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		if (state.Country(convoy.Owner) is not { } owner || network.AreaOf(owner.ActingCapital) is not { } home)
		{
			return false;
		}
		CProvince start = state.Province(convoy.Start);
		CProvince end = state.Province(convoy.End);
		if (convoy.IsSupply)
		{
			return start.Controller == owner.Tag && end.Controller == owner.Tag && network.AreaOf(start.Id) == home;
		}
		return network.AreaOf(end.Id) == home && network.AreaOf(start.Id) is { } from && from != home
			&& CConvoyRules.IsOwnersOrPuppets(state, start, owner.Tag) && !CConvoyRules.IsHostileGround(state, start, owner.Tag);
	}

	/// <summary>
	/// Whether a way is looked for again today for a convoy that has none: an own one whose ends hold, on one day in seven.
	/// The original never looks again for such a one, and an own one does not go by itself either, so it would stand for good.
	/// </summary>
	public static bool LooksForAWay(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		return convoy.Path.Count == 0 && IsOwn(state, convoy)
			&& (state.TotalHours / CGameState.HoursPerDay + convoy.Id) % 7 == 0
			&& EndsHold(state, network, convoy);
	}

	/// <summary>
	/// Takes away the automatic convoys an own one that can sail stands in for: the supply convoys that end in its harbour,
	/// or the resource convoys that load in its block. Their ships go back to the country's free ones.
	/// </summary>
	public static void GiveWay(CGameState state, CSupplyNetwork network, CCountry country, bool supplies)
	{
		if (!state.Rules.Chooses(EChoice.OwnConvoys))
		{
			return;
		}
		foreach (CConvoy own in country.Convoys.ToArray())
		{
			if (own.IsSupply != supplies || !IsOwn(state, own) || !CanSail(state, network, own))
			{
				continue;
			}
			foreach (CConvoy convoy in country.Convoys.ToArray())
			{
				if (convoy.IsSupply != supplies || convoy.IsTrade || convoy.IsLendLease || IsOwn(state, convoy))
				{
					continue;
				}
				if (StandsInFor(network, own, convoy))
				{
					CConvoyMaker.Remove(country, convoy);
					country.NoteConvoysChanged();
				}
			}
		}
	}

	/// <summary>Whether an own convoy does what another of its kind does: brings supplies to the same harbour, or resources out of the same block of land.</summary>
	public static bool StandsInFor(CSupplyNetwork network, CConvoy own, CConvoy other)
	{
		return own != other && own.IsSupply == other.IsSupply
			&& (own.IsSupply ? other.End == own.End : network.AreaOf(other.Start) == network.AreaOf(own.Start));
	}

	/// <summary>
	/// The harbour the yield waits in for each block of land an own resource convoy of the country's loads in: that
	/// convoy's, where it can sail, and otherwise the one it would be were the own convoy not there
	/// (<see cref="CResourceConvoys.LoadingPort"/>). Null where the country has no such convoy.
	/// </summary>
	public static Dictionary<CSupplyArea, int>? LoadingPorts(CGameState state, CSupplyNetwork network, CCountry country)
	{
		if (!state.Rules.Chooses(EChoice.OwnConvoys))
		{
			return null;
		}
		Dictionary<CSupplyArea, int>? ports = null;
		foreach (CConvoy convoy in country.Convoys)
		{
			if (convoy.IsSupply || !IsOwn(state, convoy) || network.AreaOf(convoy.Start) is not { } area
				|| (ports is not null && ports.ContainsKey(area)))
			{
				continue;
			}
			ports ??= new Dictionary<CSupplyArea, int>();
			ports[area] = LoadingPort(state, network, country, area);
		}
		return ports;
	}

	private static int LoadingPort(CGameState state, CSupplyNetwork network, CCountry country, CSupplyArea area)
	{
		int automatic = 0;
		foreach (CConvoy convoy in country.Convoys)
		{
			if (convoy.IsSupply || network.AreaOf(convoy.Start) != area)
			{
				continue;
			}
			if (!IsOwn(state, convoy))
			{
				automatic = automatic == 0 ? convoy.Start : automatic;
			}
			else if (CanSail(state, network, convoy))
			{
				return convoy.Start;
			}
		}
		return automatic != 0 ? automatic : area.Ports.Count > 0 ? area.Ports[0] : 0;
	}
}
