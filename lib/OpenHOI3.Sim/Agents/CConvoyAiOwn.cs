using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The convoys an AI's country makes its own: supplies along its own coast, which automatic never sends, to a harbour whose
/// land way does not bring enough. One a player made is not its to touch. See <c>docs/mechanics/ownconvoys.md</c>, section
/// 9, d.
/// </summary>
internal static class CConvoyAiOwn
{
	/// <summary>A unit given less than this of the supplies it asked for is badly supplied, in thousandths.</summary>
	private const long Badly = 800;

	/// <summary>A convoy along the coast is not ended before this many days, and then where its harbour holds as many days' asking as the second.</summary>
	private const int CoastDays = 21;
	private const int DaysHeld = 7;

	/// <summary>The transports it has to have free for one.</summary>
	private const int SpareForTheCoast = 10;

	private static bool IsAlongTheCoast(CGameState state, CSupplyNetwork network, CConvoy convoy)
	{
		return convoy.IsSupply && state.Country(convoy.Owner) is { } owner && network.AreaOf(owner.ActingCapital) is { } home
			&& network.AreaOf(convoy.End) == home;
	}

	/// <summary>
	/// Those of its convoys that have done their work ended, and all where its other convoys go short of ships; one that runs
	/// along the coast no more given back to automatic; and at most one made: to the harbour of the home block nearest the
	/// most units badly supplied, where it holds less than a day's asking and more was asked of it than came
	/// through, from the home harbour near the depot that the best way leads to.
	/// </summary>
	internal static IEnumerable<CCommand> AlongTheCoast(CGameState state, CSupplyNetwork network, CCountry country)
	{
		foreach (CConvoy convoy in country.Convoys)
		{
			if (!COwnConvoys.IsOwn(state, convoy) || convoy.IsByHand)
			{
				continue;
			}
			if (!IsAlongTheCoast(state, network, convoy))
			{
				yield return new CSetConvoyOwnCommand(country.Tag, convoy.Id, false);
			}
			else if (country.TransportsAtSharing < country.TransportsNeeded
				|| (state.TotalHours - convoy.StartHour >= CoastDays * CGameState.HoursPerDay && HoldsDays(state.Province(convoy.End), DaysHeld)))
			{
				yield return new CCancelConvoyCommand(country.Tag, convoy.Id);
			}
		}
		// Only with ships to spare: an own convoy is filled before every other, and one along the coast must not take the
		// ships of one across the sea.
		if (network.AreaOf(country.ActingCapital) is not { } home || home.Ports.Count < 2 || country.Transports < SpareForTheCoast
			|| country.TransportsAtSharing < country.TransportsNeeded + SpareForTheCoast)
		{
			yield break;
		}
		var hungry = new SortedDictionary<int, int>();
		foreach (CUnit unit in country.AllUnits())
		{
			if (!CMovementRules.IsLandUnit(unit) || unit.SubUnits.Count == 0 || unit.SuppliesReceived.Raw >= Badly
				|| network.AreaOf(unit.Location) != home)
			{
				continue;
			}
			int port = NearestPort(state, home, unit.Location);
			// One the land way reaches no sooner than the unit: the harbour lies on the unit's side of what is lacking.
			if (port != 0 && network.DepotOf(port) == network.DepotOf(unit.Location))
			{
				hungry[port] = hungry.GetValueOrDefault(port) + 1;
			}
		}
		foreach ((int port, _) in hungry.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key))
		{
			CProvince harbour = state.Province(port);
			if (HoldsDays(harbour, 1) || harbour.SupplyDrawn[EGoods.Supplies].Raw <= harbour.SupplyThroughput[EGoods.Supplies].Raw)
			{
				continue;
			}
			List<int> starts = home.Ports.Where(start => network.HopsOf(start) < network.HopsOf(port)
				&& COwnConvoyOrders.Refuse(state, country.Tag, start, port, supplies: true) == EOwnConvoyRefusal.None).ToList();
			if (starts.Count > 0 && CConvoyWays.CheapestPort(state, country, starts, port, homeward: false, CSeaMarks.Of(state, country.Tag)) is > 0 and int from)
			{
				yield return new COwnConvoyCommand(country.Tag, from, port, supply: true, byAi: true);
				yield break;
			}
		}
	}

	/// <summary>Whether a harbour holds what is asked of it in so many days, of supplies and of fuel. One nothing is asked of does.</summary>
	private static bool HoldsDays(CProvince harbour, int days)
	{
		return harbour.Pool[EGoods.Supplies].Raw >= harbour.SupplyDrawn[EGoods.Supplies].Raw * days
			&& harbour.Pool[EGoods.Fuel].Raw >= harbour.SupplyDrawn[EGoods.Fuel].Raw * days;
	}

	private static int NearestPort(CGameState state, CSupplyArea home, int to)
	{
		int nearest = 0;
		long least = long.MaxValue;
		foreach (int port in home.Ports)
		{
			long far = CMapDistance.Between(state.Province(port), state.Province(to), state.MapWidth);
			if (far < least)
			{
				least = far;
				nearest = port;
			}
		}
		return nearest;
	}
}
