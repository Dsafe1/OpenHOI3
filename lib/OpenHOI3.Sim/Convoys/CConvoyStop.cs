using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// Why a convoy does not sail, or sails empty, with the provinces that are to blame: asked of the same rules the day goes by
/// (<see cref="CConvoyRules.IsRouteUsable"/>, <see cref="CConvoyHarbours"/>, <see cref="CConvoyShips"/>), in their order. It changes
/// nothing and is dear where a way has to be looked for: not for every convoy every frame. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed class CConvoyStop
{
	/// <summary>One that sails and carries something.</summary>
	public static readonly CConvoyStop Sails = new();

	public EConvoyStop Reason { get; private init; }

	/// <summary>Whether it has a way and ships, and only nothing to carry.</summary>
	public bool IsEmptyOnly => Reason >= EConvoyStop.NothingThere;

	/// <summary>The harbour lost, or the one an empty convoy's reason is about; the seas marked never on its way, the first first; or the waters closed.</summary>
	public IReadOnlyList<int> Provinces { get; private init; } = Array.Empty<int>();

	/// <summary>Who holds the harbour, or the land that closes the first water.</summary>
	public CCountryTag? Holder { get; private init; }

	/// <summary>The land that closes the first water.</summary>
	public int ClosedFrom { get; private init; }

	/// <summary>Whether it may sail from other harbours than these, so that none of them has a way either.</summary>
	public bool MayMove { get; private init; }

	/// <summary>In how many days it takes the way that is open again.</summary>
	public int Days { get; private init; }

	public static CConvoyStop Of(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		if (state.Country(convoy.Owner) is not { } owner)
		{
			return Sails;
		}
		return Ends(state, network, owner, convoy) ?? Way(state, network, owner, convoy) ?? Ships(state, network, owner, convoy)
			?? Cargo(state, network, convoy) ?? Sails;
	}

	private static CConvoyStop? Ends(CGameState state, CSupplyNetwork network, CCountry owner, CConvoy convoy)
	{
		if (!convoy.IsTrade && convoy.Carries[(int)EGoods.Money])
		{
			return new CConvoyStop { Reason = EConvoyStop.TradeOver };
		}
		bool agreed = convoy.IsTrade || convoy.IsLendLease;
		foreach (int end in new[] { convoy.Start, convoy.End })
		{
			CProvince port = state.Province(end);
			EConvoyStop reason = port.Controller is null ? EConvoyStop.PortNobodys
				: CMovementRules.IsEnemy(state, port.Controller, owner.Tag) ? EConvoyStop.PortEnemys
				: !agreed && !CConvoyRules.IsOwnersOrPuppets(state, port, owner.Tag) ? EConvoyStop.PortLost
				: EConvoyStop.None;
			if (reason != EConvoyStop.None)
			{
				return new CConvoyStop { Reason = reason, Provinces = new[] { end }, Holder = port.Controller };
			}
		}
		if (COwnConvoys.IsOwn(state, convoy) && !COwnConvoys.EndsHold(state, network, convoy))
		{
			return new CConvoyStop { Reason = EConvoyStop.Ends };
		}
		return !convoy.IsSupply && network.AreaOf(convoy.End) == network.AreaOf(convoy.Start)
			? new CConvoyStop { Reason = EConvoyStop.SameLand } : null;
	}

	private static CConvoyStop? Way(CGameState state, CSupplyNetwork network, CCountry owner, CConvoy convoy)
	{
		if (convoy.Path.Count >= 2 && !CConvoyRules.IsPathBroken(state, convoy))
		{
			return null;
		}
		SortedDictionary<int, ESeaMark>? marks = CSeaMarks.Of(state, owner.Tag);
		(int start, int end, List<int>? way) = CConvoyHarbours.By(state, network, owner, convoy, marks);
		if (way is { Count: >= 2 } && Holds(state, owner, start, way))
		{
			return DaysToLook(state, convoy) is { } days ? new CConvoyStop { Reason = EConvoyStop.WayOpenAgain, Days = days }
				: new CConvoyStop { Reason = EConvoyStop.NoWay };
		}
		if (marks is not null && CConvoyRoute.Find(state, convoy.Start, convoy.End, owner.Tag) is { Count: >= 2 } unmarked
			&& Holds(state, owner, convoy.Start, unmarked))
		{
			List<int> never = unmarked.FindAll(sea => marks.TryGetValue(sea, out ESeaMark mark) && mark == ESeaMark.Never);
			// The sea before a harbour's door closes it, whichever sea the way would come from.
			foreach (int harbour in new[] { convoy.Start, convoy.End })
			{
				if (CSeaMarks.ClosesHarbour(state, marks, harbour) && !never.Contains(state.Province(harbour).PortSea))
				{
					never.Add(state.Province(harbour).PortSea);
				}
			}
			if (never.Count > 0)
			{
				return new CConvoyStop { Reason = EConvoyStop.Never, Provinces = never, MayMove = MayRunFromOthers(state, network, owner, convoy) };
			}
		}
		List<int> closed = ClosedWaters(state, owner, convoy);
		if (closed.Count == 0)
		{
			return new CConvoyStop { Reason = EConvoyStop.NoWay };
		}
		int from = CMovementRules.ClosedFrom(state, state.Province(closed[0]));
		return new CConvoyStop { Reason = EConvoyStop.ClosedWater, Provinces = closed, ClosedFrom = from, Holder = state.Province(from).Controller };
	}

	/// <summary>Whether a way would hold for its owner, whatever it marked: the water joined with the harbour it sails from.</summary>
	private static bool Holds(CGameState state, CCountry owner, int start, List<int> way)
	{
		return way.TrueForAll(id => !state.Province(id).IsSea || CMovementRules.SeaConnected(state, owner, state.Province(id), state.Province(start)));
	}

	/// <summary>
	/// In how many days a convoy looks for its way again: one that has a broken one with the next, one with none on its day
	/// of the week - and null for one the game never looks at again.
	/// </summary>
	private static int? DaysToLook(CGameState state, CConvoy convoy)
	{
		if (convoy.Path.Count != 0)
		{
			return 1;
		}
		if (!COwnConvoys.IsOwn(state, convoy) && !state.Rules.Chooses(EChoice.ConvoySeaMarks))
		{
			return null;
		}
		for (int days = 1; ; days++)
		{
			if (CConvoyLookAgain.IsItsDay(state, convoy, days))
			{
				return days;
			}
		}
	}

	/// <summary>An own one keeps the harbours it was given, and an automatic one those the player's own upkeep leaves it.</summary>
	private static bool MayRunFromOthers(CGameState state, CSupplyNetwork network, CCountry owner, CConvoy convoy)
	{
		if (convoy.IsTrade || convoy.IsLendLease)
		{
			return true;
		}
		return !COwnConvoys.IsOwn(state, convoy) && (convoy.IsSupply ? owner.AutoSupplyConvoys : owner.AutoResourceConvoys);
	}

	/// <summary>
	/// The closed waters to blame: the one on the shortest way with every water open, then the one on the shortest way without
	/// that, until no way is left. Nothing where no way leads there at all.
	/// </summary>
	private static List<int> ClosedWaters(CGameState state, CCountry owner, CConvoy convoy)
	{
		var blamed = new List<int>();
		CCountry? sailing = state.Country(state.Province(convoy.Start).Controller);
		while (Shortest(state, convoy.Start, convoy.End, blamed) is { } way)
		{
			int closed = way.Find(id => CMovementRules.IsClosedWater(state, owner, state.Province(id))
				|| sailing is not null && CMovementRules.IsClosedWater(state, sailing, state.Province(id)));
			if (closed == 0)
			{
				break;
			}
			blamed.Add(closed);
		}
		return blamed;
	}

	/// <summary>The way with the fewest seas from one harbour to another, past some of them, or null.</summary>
	private static List<int>? Shortest(CGameState state, int from, int to, List<int> without)
	{
		var cameFrom = new Dictionary<int, int> { [from] = 0 };
		var next = new Queue<int>();
		next.Enqueue(from);
		while (next.TryDequeue(out int here))
		{
			if (here == to)
			{
				var way = new List<int>();
				for (int at = to; at != 0; at = cameFrom[at])
				{
					way.Add(at);
				}
				way.Reverse();
				return way;
			}
			foreach (CProvinceEdge edge in state.Province(here).Edges)
			{
				if (edge.Kind == EProvinceEdgeKind.Impassable || edge.To <= 0 || edge.To >= state.Provinces.Count
					|| cameFrom.ContainsKey(edge.To) || without.Contains(edge.To)
					|| (edge.To != to && !CSeaMarks.CanMark(state.Province(edge.To))))
				{
					continue;
				}
				cameFrom[edge.To] = here;
				next.Enqueue(edge.To);
			}
		}
		return null;
	}

	private static CConvoyStop? Ships(CGameState state, CSupplyNetwork network, CCountry owner, CConvoy convoy)
	{
		if (convoy.Transports > 0)
		{
			return null;
		}
		bool own = COwnConvoys.IsOwn(state, convoy);
		bool told = own && convoy.KeepTransports != CConvoy.AsNeeded;
		return new CConvoyStop
		{
			Reason = told && convoy.KeepTransports == 0 ? EConvoyStop.KeepsNone
				: !own && !owner.AutoMaintainConvoys ? EConvoyStop.ShipsByHand
				: !convoy.IsSupply && !told && !Yields(state, network, convoy) ? EConvoyStop.NothingToLoad
				: owner.Transports <= 0 ? EConvoyStop.NoShipsFree
				: EConvoyStop.ShipsToCome,
			Provinces = new[] { convoy.Start },
		};
	}

	/// <summary>
	/// Why one that may sail for its country's own supplies or resources carried nothing today: asked of the same rules its
	/// loading goes by (<see cref="CConvoyDelivery"/>). Each is said only where it holds as things lie now; otherwise that it carried nothing.
	/// </summary>
	private static CConvoyStop? Cargo(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		if (convoy.IsTrade || convoy.IsLendLease || Carried(convoy))
		{
			return null;
		}
		CProvince start = state.Province(convoy.Start);
		if (state.Country(start.Controller) is not { } holder || network.AreaOf(convoy.Start) is not { } area)
		{
			return new CConvoyStop { Reason = EConvoyStop.CarriedNothing };
		}
		bool fromHome = network.AreaOf(holder.ActingCapital) == area;
		CGoodsPool? source = fromHome ? state.Stockpile(holder) : start.Pool;
		if (source is null)
		{
			return new CConvoyStop { Reason = EConvoyStop.CarriedNothing };
		}
		if (!Lies(source, convoy.Carries))
		{
			// Goods it does not carry may lie there or come: then it is not for want of any.
			if (fromHome || convoy.IsSupply)
			{
				return new CConvoyStop { Reason = EConvoyStop.NothingThere, Provinces = new[] { convoy.Start } };
			}
			if (!YieldsToHolder(state, network, holder, area, convoy.Carries))
			{
				return new CConvoyStop
				{
					Reason = YieldsToHolder(state, network, holder, area, carries: null) ? EConvoyStop.CarriedNothing : EConvoyStop.NothingThere,
					Provinces = new[] { convoy.Start },
				};
			}
			int gathered = COwnConvoys.LoadingPorts(state, network, holder) is { } own && own.TryGetValue(area, out int chosen)
				? chosen : CResourceConvoys.LoadingPort(network, holder, area);
			return gathered != 0 && gathered != convoy.Start
				? new CConvoyStop { Reason = EConvoyStop.LoadedElsewhere, Provinces = new[] { gathered } }
				: new CConvoyStop { Reason = EConvoyStop.CarriedNothing };
		}
		if (convoy.StartHour / CGameState.HoursPerDay == state.TotalHours / CGameState.HoursPerDay)
		{
			return new CConvoyStop { Reason = EConvoyStop.JustMade };
		}
		if (convoy.IsSupply && HasNoRoom(state, network, holder, convoy, source))
		{
			return new CConvoyStop { Reason = EConvoyStop.EnoughThere, Provinces = new[] { convoy.End } };
		}
		return new CConvoyStop { Reason = EConvoyStop.CarriedNothing };
	}

	private static bool Carried(CConvoy convoy)
	{
		foreach (EGoods goods in Enum.GetValues<EGoods>())
		{
			if (convoy.Daily[goods] != CFixedPoint.Zero)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether any of the goods a convoy carries lies in a pool.</summary>
	private static bool Lies(CGoodsPool pool, bool[] carries)
	{
		foreach (EGoods goods in Enum.GetValues<EGoods>())
		{
			if (carries[(int)goods] && pool[goods] > CFixedPoint.Zero)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Whether anything a convoy carries, or with null anything at all, is gathered in a block in a day: what is left of its
	/// yield after the modifiers, which <see cref="Yields"/> - the sharing out's question - leaves out.
	/// </summary>
	private static bool YieldsToHolder(CGameState state, CSupplyNetwork network, CCountry holder, CSupplyArea area, bool[]? carries)
	{
		bool mended = state.Rules.Has(EFix.YieldModifiers);
		foreach (int id in area.Provinces)
		{
			CProvince province = state.Province(id);
			if (CResources.IsHome(network, holder, province))
			{
				continue;
			}
			foreach (EGoods goods in Enum.GetValues<EGoods>())
			{
				if ((carries is null ? goods != EGoods.Money : carries[(int)goods]) && province.CurrentProducing[goods] != CFixedPoint.Zero
					&& CResources.Yield(holder, province, goods, mended) > CFixedPoint.Zero)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>Whether the land a supply convoy goes to takes none of the goods there are to send it.</summary>
	private static bool HasNoRoom(CGameState state, CSupplyNetwork network, CCountry loader, CConvoy convoy, CGoodsPool source)
	{
		(long supplies, long fuel) = CConvoyDelivery.Room(state, network, loader, state.Province(convoy.End));
		foreach (EGoods goods in Enum.GetValues<EGoods>())
		{
			if (convoy.Carries[(int)goods] && source[goods] > CFixedPoint.Zero
				&& (goods == EGoods.Supplies ? supplies : goods == EGoods.Fuel ? fuel : 1) > 0)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>Whether the land it loads in yields a good at all, which the sharing out of the ships asks for.</summary>
	private static bool Yields(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		if (network.AreaOf(convoy.Start) is not { } area)
		{
			return false;
		}
		foreach (int id in area.Provinces)
		{
			if (CResourceConvoys.HoldsResources(state.Province(id).CurrentProducing))
			{
				return true;
			}
		}
		return false;
	}
}
