using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The choice <c>front_sectors</c>: where a division waits that no position of the line has room for. The original draws one
/// province of the second ring by the division's number, the same each time, however far that is from its corps, and sends
/// it back there whatever brought it nearer. Here it waits behind its corps' stretch and stays. See
/// <c>docs/mechanics/sectors.md</c>, section 5.2.
/// </summary>
public sealed class CSpareDivisions
{
	/// <summary>How much better another place has to be for one that waits in a fit place to leave it, in kilometres.</summary>
	private const long WorthMoving = 100;

	/// <summary>What each division waiting in a place already counts against it, in kilometres.</summary>
	private const long Crowd = 25;

	private const long HomeWeight = 8;

	private const long Quarter = 4;

	private readonly CGameState _state;

	private readonly CCountry _country;

	private readonly CAgent _agent;

	private readonly CSectorHomes _homes;

	private readonly HashSet<int> _line = new();

	private readonly Dictionary<int, int> _waiting = new();

	public CSpareDivisions(CGameState state, CCountry country, CAgent agent, CSectorHomes homes)
	{
		_state = state;
		_country = country;
		_agent = agent;
		_homes = homes;
		foreach (CPosition position in agent.LinePositions)
		{
			_line.Add(position.Province);
		}
		foreach (CUnit unit in agent.Committed)
		{
			int place = CAgentUnits.DestinationOrPlace(unit);
			_waiting[place] = _waiting.GetValueOrDefault(place) + 1;
		}
	}

	/// <summary>
	/// The place on the second ring nearest its corps' sector - for a corps that holds garrison posts alone, one of those -
	/// the less crowded and the shorter way counting too; where it is bound while that is about as good; 0 where it can reach
	/// none.
	/// </summary>
	public int PlaceFor(CUnit unit, int bound)
	{
		var places = new SortedSet<int>(_agent.SecondRing);
		if (unit.Parent?.Sector is { Provinces.Count: > 0 } sector && !sector.Provinces.Exists(_line.Contains))
		{
			places = new SortedSet<int>(sector.Provinces);
		}
		var ranked = new List<(long Key, int Place)>();
		foreach (int place in places)
		{
			if (place > 0)
			{
				ranked.Add((Key(unit, place, bound), place));
			}
		}
		ranked.Sort();
		foreach ((long key, int place) in ranked)
		{
			if (places.Contains(bound) && Key(unit, bound, bound) <= key + WorthMoving)
			{
				return bound;
			}
			if (CAiMoves.ReachesByLand(_state, _country, unit, place))
			{
				_waiting[bound] = _waiting.GetValueOrDefault(bound) - 1;
				_waiting[place] = _waiting.GetValueOrDefault(place) + 1;
				return place;
			}
		}
		return 0;
	}

	private long Key(CUnit unit, int place, int bound)
	{
		long way = CMapDistance.Between(_state.Province(unit.Location), _state.Province(place), _state.MapWidth);
		int others = _waiting.GetValueOrDefault(place) - (place == bound ? 1 : 0);
		return (HomeWeight * _homes.Distance(unit, place) + way) / Quarter + Crowd * others;
	}
}
