using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Trade;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// Which harbours a convoy runs between by its owner's marks, and its way: the one answer for the marks a country has made
/// and for those it is only thinking of (<see cref="CSeaMarkLook"/>). Ours. See <c>docs/mechanics/ownconvoys.md</c>,
/// section 3:
///
///     an own convoy keeps the two it was given;
///     a supply or resource convoy made automatically may have another of the home block;
///     a trade or lend-lease convoy no clear way is left to takes another of its owner's, and where none has one another of
///     its partner's too, each in the block its own rule looks in; the cheapest way decides. Opened again, it goes back.
/// </summary>
public static class CConvoyHarbours
{
	/// <summary>Where a convoy would run by some marks, and by what way: null where there is none from any harbour it may use.</summary>
	/// <param name="opened">
	/// Seas marked until now: a trade convoy goes back to where its rule has it where that way leads through them, and with
	/// the last mark gone in any case.
	/// </param>
	public static (int Start, int End, List<int>? Way) By(CGameState state, CSupplyNetwork network, CCountry country, CConvoy convoy,
		SortedDictionary<int, ESeaMark>? marks, ICollection<int>? opened = null)
	{
		// A clear way from the harbours it has is all most of them need.
		List<int>? clear = CConvoyRoute.Find(state, convoy.Start, convoy.End, country.Tag, marks);
		if (convoy.IsTrade || convoy.IsLendLease)
		{
			return Agreed(state, network, country, convoy, marks, opened, clear);
		}
		int port = BetterHome(state, network, country, convoy, marks, hasClearWay: clear is not null);
		if (port == 0)
		{
			return (convoy.Start, convoy.End, clear ?? CConvoyWays.Find(state, convoy.Start, convoy.End, country.Tag, marks));
		}
		(int start, int end) = convoy.IsSupply ? (port, convoy.End) : (convoy.Start, port);
		return (start, end, CConvoyWays.Find(state, start, end, country.Tag, marks));
	}

	/// <summary>
	/// Gives the convoy at a place of its owner's list the harbours and the way worked out for it: the same convoy, and where
	/// its harbours changed the trade route it serves told of it. Answers it as it then is.
	/// </summary>
	public static CConvoy Settle(CGameState state, CCountry country, int at, (int Start, int End, List<int>? Way) run)
	{
		CConvoy convoy = country.Convoys[at];
		CConvoy settled = convoy;
		if (convoy.Start != run.Start || convoy.End != run.End)
		{
			settled = CConvoyMaker.BetweenOthers(convoy, run.Start, run.End);
			country.Convoys[at] = settled;
			foreach (CTradeRoute route in state.TradeRoutes)
			{
				if (route.Convoy == convoy)
				{
					route.Convoy = settled;
				}
			}
		}
		settled.Path.Clear();
		if (run.Way is not null)
		{
			settled.Path.AddRange(run.Way);
		}
		return settled;
	}

	/// <summary>
	/// A trade or lend-lease convoy just made, between the harbours its rule gives, settled by its owner's marks. Nothing
	/// where there are none.
	/// </summary>
	public static CConvoy SettleNew(CGameState state, CSupplyNetwork network, CCountry country, CConvoy convoy)
	{
		return CSeaMarks.Of(state, country.Tag) is { } marks && country.Convoys.IndexOf(convoy) is >= 0 and int at
			? Settle(state, country, at, By(state, network, country, convoy, marks)) : convoy;
	}

	private static (int, int, List<int>?) Agreed(CGameState state, CSupplyNetwork network, CCountry country, CConvoy convoy,
		SortedDictionary<int, ESeaMark>? marks, ICollection<int>? opened, List<int>? clear)
	{
		if (clear is not null && opened is not { Count: > 0 } || Partner(state, convoy) is not { } partner)
		{
			return (convoy.Start, convoy.End, clear ?? CConvoyWays.Find(state, convoy.Start, convoy.End, country.Tag, marks));
		}
		(int Start, int End)? rule = convoy.IsLendLease
			? Aid.CLendLease.ConvoyEnds(state, network, partner, country) : CTradeRules.ConvoyEnds(state, network, country, partner);
		if (rule is { } own && (own.Start != convoy.Start || own.End != convoy.End)
			&& CConvoyRoute.Find(state, own.Start, own.End, country.Tag, marks) is { } back
			&& (clear is null || marks is null || back.Exists(opened!.Contains)))
		{
			return (own.Start, own.End, back);
		}
		if (clear is not null || marks is null)
		{
			return (convoy.Start, convoy.End, clear);
		}

		// Every mark closed first: a harbour a clear way leads to comes before a way through what is only avoided.
		var closed = new SortedDictionary<int, ESeaMark>();
		foreach (int sea in marks.Keys)
		{
			closed[sea] = ESeaMark.Never;
		}
		bool avoids = marks.ContainsValue(ESeaMark.Avoid);
		IReadOnlyList<int> ours = network.AreaOf(country.ActingCapital)?.Ports ?? new List<int>();
		IReadOnlyList<int> theirs = network.AreaOf(partner.ActingCapital)?.Ports ?? new List<int>();
		// A lend-lease convoy comes from its giver, and a trade convoy goes out to the partner.
		bool homeward = convoy.IsLendLease;
		var there = new[] { homeward ? convoy.Start : convoy.End };
		foreach (SortedDictionary<int, ESeaMark> by in avoids ? new[] { closed, marks } : new[] { closed })
		{
			foreach (IReadOnlyList<int> far in new[] { there, theirs })
			{
				if (CConvoyWays.CheapestPair(state, country, partner, ours, far, homeward, by) is { } found)
				{
					(int start, int end) = homeward ? (found.Far, found.Ours) : (found.Ours, found.Far);
					return (start, end, CConvoyWays.Find(state, start, end, country.Tag, marks));
				}
			}
		}
		return (convoy.Start, convoy.End, null);
	}

	/// <summary>The country a trade or lend-lease convoy serves its owner's agreement with, or null where that is over.</summary>
	private static CCountry? Partner(CGameState state, CConvoy convoy)
	{
		if (convoy.IsLendLease)
		{
			return state.Country(convoy.LendLeaseFrom);
		}
		return state.TradeRoutes.Find(route => route.Convoy == convoy) is { } serves
			? state.Country(serves.From == convoy.Owner ? serves.To : serves.From) : null;
	}

	/// <summary>
	/// The home harbour an automatic convoy would run from now, where that is another than it does, or 0. Only one whose
	/// upkeep is the game's to do, and which still runs between the home block and another place.
	/// </summary>
	/// <param name="hasClearWay">A way clear of every mark leads from the harbour it has: it stays where that is the nearest.</param>
	private static int BetterHome(CGameState state, CSupplyNetwork network, CCountry country, CConvoy convoy,
		SortedDictionary<int, ESeaMark>? marks, bool hasClearWay)
	{
		if (COwnConvoys.IsOwn(state, convoy) || !(convoy.IsSupply ? country.AutoSupplyConvoys : country.AutoResourceConvoys)
			|| network.AreaOf(country.ActingCapital) is not { } home)
		{
			return 0;
		}
		int here = convoy.IsSupply ? convoy.Start : convoy.End;
		int far = convoy.IsSupply ? convoy.End : convoy.Start;
		if (network.AreaOf(here) != home || network.AreaOf(far) == home)
		{
			return 0;
		}
		if (hasClearWay && CConvoyRules.NearestPort(state, country, home, far) == here)
		{
			return 0;
		}
		int port = CConvoyWays.HomePort(state, country, home, far, homeward: !convoy.IsSupply, marks);
		return port == here ? 0 : port;
	}
}
