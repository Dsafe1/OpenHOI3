using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The lanes an AI's country would like its convoys to keep to: for each the way that is best where a province more and a
/// danger more are weighed against each other. What is dangerous and on no lane is what it may mark, and because the lanes
/// themselves stay open every convoy has a clear way left. A convoy automatic finds its home harbour has its lane from
/// whichever is best, so that Britain's may leave the Channel for Liverpool. One search outward from the home harbours
/// finds the lanes of all those, and one from its own harbour that of any other. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 9, b.
/// </summary>
internal sealed class CConvoyAiLanes
{
	private readonly Dictionary<CConvoy, int> _homes = new();

	/// <summary>The seas on any convoy's lane.</summary>
	public HashSet<int> Seas { get; } = new();

	/// <summary>The home harbour a convoy's lane leads from, or 0 where it keeps its own.</summary>
	public int HomeOf(CConvoy convoy) => _homes.GetValueOrDefault(convoy);

	/// <summary>What a sea a player avoids weighs: more than any way, so that a lane goes through it only where there is no other.</summary>
	private const long AvoidedByHand = 1L << 40;

	/// <param name="ofAProvince">What a province more weighs, in the danger's thousandths.</param>
	/// <param name="ofAMark">What a sea marked already weighs beside its danger: a lane goes back through it only where that is clearly better.</param>
	public CConvoyAiLanes(CGameState state, CSupplyNetwork network, CCountry country, Dictionary<int, int> known,
		SortedDictionary<int, ESeaMark> marks, long ofAProvince, long ofAMark)
	{
		CSupplyArea? home = network.AreaOf(country.ActingCapital);
		// By the harbour the search goes out from, 0 for all the home block's together.
		var fars = new SortedDictionary<int, SortedSet<int>>();
		var free = new List<(CConvoy Convoy, int Far)>();
		foreach (CConvoy convoy in country.Convoys)
		{
			bool startsHome = home is not null && network.AreaOf(convoy.Start) == home;
			(int near, int far) = startsHome ? (convoy.Start, convoy.End) : (convoy.End, convoy.Start);
			if (MovesHome(state, network, country, home, convoy))
			{
				free.Add((convoy, far));
				near = 0;
			}
			if (!fars.TryGetValue(near, out SortedSet<int>? to))
			{
				fars[near] = to = new SortedSet<int>();
			}
			to.Add(far);
		}
		foreach ((int near, SortedSet<int> to) in fars)
		{
			CRouteScratch scratch = CRouteScratch.Take(state, state.Provinces.Count);
			try
			{
				List<int> from = near != 0 ? new List<int> { near } : home!.Ports.FindAll(port => CConvoyRules.IsHarbour(state, state.Province(port)) && !IsShutByHand(country, state.Province(port).PortSea));
				Walk(state, scratch, country, from, to, known, marks, ofAProvince, ofAMark);
				var homes = new Dictionary<int, int>();
				foreach (int far in to)
				{
					if (scratch.Settled[far] != scratch.Stamp)
					{
						continue;
					}
					int at = far;
					while (scratch.CameFrom[at] > 0)
					{
						at = scratch.CameFrom[at];
						if (scratch.CameFrom[at] > 0)
						{
							Seas.Add(at);
						}
					}
					homes[far] = at;
				}
				if (near == 0)
				{
					foreach ((CConvoy convoy, int far) in free)
					{
						_homes[convoy] = homes.GetValueOrDefault(far);
					}
				}
			}
			finally
			{
				scratch.Release();
			}
		}
	}

	/// <summary>Whether a player has marked a sea as never to be entered: no lane leads there.</summary>
	private static bool IsShutByHand(CCountry country, int sea) =>
		country.SeaMarks.GetValueOrDefault(sea) == ESeaMark.Never && country.SeaMarksByHand.Contains(sea);

	/// <summary>Whether automatic finds a convoy its home harbour: a supply or resource convoy, not its own, between the home block and another place.</summary>
	private static bool MovesHome(CGameState state, CSupplyNetwork network, CCountry country, CSupplyArea? home, CConvoy convoy)
	{
		return home is not null && !convoy.IsTrade && !convoy.IsLendLease && !COwnConvoys.IsOwn(state, convoy)
			&& (convoy.IsSupply ? country.AutoSupplyConvoys : country.AutoResourceConvoys)
			&& network.AreaOf(convoy.IsSupply ? convoy.Start : convoy.End) == home
			&& network.AreaOf(convoy.IsSupply ? convoy.End : convoy.Start) != home;
	}

	/// <summary>Outward from some harbours, the least first, until every far harbour is come to or the sea ends.</summary>
	private static void Walk(CGameState state, CRouteScratch scratch, CCountry country, List<int> from, SortedSet<int> to,
		Dictionary<int, int> known, SortedDictionary<int, ESeaMark> marks, long ofAProvince, long ofAMark)
	{
		int stamp = scratch.Stamp;
		int[] reached = scratch.Settled;
		long[] cost = scratch.Cost;
		int[] cameFrom = scratch.CameFrom;
		int[] final = scratch.Next;
		var heap = new CPathHeap();
		foreach (int near in from)
		{
			reached[near] = stamp;
			cost[near] = 0;
			cameFrom[near] = -1;
			final[near] = 0;
			heap.Push(0, near);
		}
		int left = to.Count;
		while (heap.Count > 0 && left > 0)
		{
			int current = heap.Pop();
			if (final[current] != 0)
			{
				continue;
			}
			final[current] = 1;
			CProvince here = state.Province(current);
			if (!here.IsSea && cameFrom[current] != -1)
			{
				left--;
				continue;
			}
			foreach (CProvinceEdge edge in here.Edges)
			{
				if (edge.Kind == EProvinceEdgeKind.Impassable || edge.To <= 0 || edge.To >= state.Provinces.Count)
				{
					continue;
				}
				bool first = reached[edge.To] != stamp;
				if (!first && final[edge.To] != 0)
				{
					continue;
				}
				CProvince there = state.Province(edge.To);
				if (!(CSeaMarks.CanMark(there) ? !CMovementRules.IsClosedWater(state, country, there) && !IsShutByHand(country, there.Id)
					: to.Contains(there.Id) && !IsShutByHand(country, there.PortSea)))
				{
					continue;
				}
				long marked = country.SeaMarksByHand.Contains(there.Id) ? AvoidedByHand : marks.ContainsKey(there.Id) ? ofAMark : 0;
				long total = cost[current] + ofAProvince + known.GetValueOrDefault(there.Id) + marked;
				if (!first && total >= cost[there.Id])
				{
					continue;
				}
				reached[there.Id] = stamp;
				final[there.Id] = 0;
				cost[there.Id] = total;
				cameFrom[there.Id] = current;
				heap.Push(total, there.Id);
			}
		}
	}
}
