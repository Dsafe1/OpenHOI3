using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The choice <c>front_sectors</c>: a headquarters stands behind its command's stretch of the line - a corps' one or two
/// provinces back, an army's three or four, an army group's five or six - and one with none of the line in the middle of its
/// divisions. Ours, in place of the original's rule, which moves one only once a subordinate is out of its reach. See <c>docs/mechanics/sectors.md</c>, section 5.6.
/// </summary>
public sealed class CCommandPosts
{
	/// <summary>The furthest back any headquarters is wanted, in provinces.</summary>
	private const int Deepest = 6;

	/// <summary>How much nearer another place has to be for one that stands well to move there, in kilometres.</summary>
	private const long WorthMoving = 50;

	/// <summary>So many places it cannot walk to, and it stays with the original's rule: it is cut off from the rest.</summary>
	private const int MostRefused = 8;

	private const long BesideForeign = 1000;

	private const long PoorRoads = 100_000;

	private const long LeastInfrastructure = 200;

	private readonly CGameState _state;

	private readonly CCountry _country;

	private readonly CSupplyNetwork _network;

	private readonly HashSet<int> _line = new();

	/// <summary>Each friendly land province's steps from the line, as far back as any headquarters goes.</summary>
	private readonly Dictionary<int, int> _depth = new();

	/// <summary>The friendly provinces of each block of land.</summary>
	private readonly Dictionary<CSupplyGroup, List<CProvince>> _lands = new();

	/// <summary>The provinces at each depth, by number.</summary>
	private readonly List<int>[] _rings = new List<int>[Deepest + 1];

	public CCommandPosts(CGameState state, CCountry country, CAgent agent)
	{
		_state = state;
		_country = country;
		_network = CSupplyNetworks.Refresh(state);
		foreach (CPosition position in agent.LinePositions)
		{
			_line.Add(position.Province);
			_depth[position.Province] = 0;
		}
		_rings[0] = new List<int>(_line);
		for (int depth = 1; depth <= Deepest; depth++)
		{
			_rings[depth] = new List<int>();
			foreach (int id in _rings[depth - 1])
			{
				foreach (int beside in CApproaches.FriendlyBeside(state, country, id))
				{
					if (_depth.TryAdd(beside, depth))
					{
						_rings[depth].Add(beside);
					}
				}
			}
			_rings[depth].Sort();
		}
	}

	/// <summary>How many provinces behind the line a headquarters of a level is wanted: the least and the most.</summary>
	public static (int Least, int Most) Band(EUnitKind kind) => kind switch
	{
		EUnitKind.Corps => (1, 2),
		EUnitKind.Army => (3, 4),
		_ => (5, Deepest),
	};

	/// <summary>
	/// Where the headquarters is to stand: behind its command's stretch of the line, or, where it has none or holds more
	/// garrison posts than places of the line, in the middle of its divisions; null where none of them stands on its land.
	/// </summary>
	public int? For(CUnit unit)
	{
		// One with nobody under it and no place of its own stands where the command it is of does.
		CUnit command = unit;
		(List<int> home, bool onLine) = Home(command);
		while (home.Count == 0 && !HasDivisions(command) && command.Parent is { } parent && parent.Kind != EUnitKind.Theatre)
		{
			command = parent;
			(home, onLine) = Home(command);
		}
		int now = CAgentUnits.MovementDestinationOrPlace(unit);
		CSupplyGroup? land = now > 0 ? _network.AreaOf(now)?.RegionGroup : null;
		if (land is null)
		{
			return null;
		}
		if (_state.AiTrace is { } trace && trace.Country == _country.Tag)
		{
			trace.Write($"  post of {unit.Name}: from {now}, {(onLine ? "behind" : "amid")} {command.Name} [{string.Join(' ', home)}]");
		}
		// Bound for land an enemy holds it is in an attack, which is not broken off for its place.
		if (CLineFill.IsEnemyHeld(_state, _country, now))
		{
			return now;
		}
		if (home.Count == 0 && !HasDivisions(command))
		{
			// Nobody under it and no command but the theatre's over it: where it is bound, or the original's rule would halt it.
			return now;
		}
		if (!onLine)
		{
			return Among(unit, command, land, now);
		}
		(int least, int most) = Band(unit.Kind);
		// Its own band first; where there is no such ground, the nearest to it - towards the line, then further back.
		int? found = Best(Between(least, most));
		for (int depth = least - 1; found is null && depth > 0; depth--)
		{
			found = Best(_rings[depth]);
		}
		for (int depth = most + 1; found is null && depth <= Deepest; depth++)
		{
			found = Best(_rings[depth]);
		}
		return found;

		List<int> Between(int from, int to)
		{
			var between = new List<int>();
			for (int depth = from; depth <= to; depth++)
			{
				between.AddRange(_rings[depth]);
			}
			return between;
		}

		int? Best(IEnumerable<int> places)
		{
			var ranked = new List<(long Score, int Id)>();
			foreach (int id in places)
			{
				if (ReferenceEquals(_network.AreaOf(id)?.RegionGroup, land) && MayStand(_state.Province(id)))
				{
					ranked.Add((Score(id, home) - (id == now ? WorthMoving : 0), id));
				}
			}
			ranked.Sort();
			foreach ((_, int id) in ranked)
			{
				if (CAiMoves.ReachesByLand(_state, _country, unit, id))
				{
					return id;
				}
			}
			return null;
		}
	}

	private static bool HasDivisions(CUnit command)
	{
		foreach (CUnit below in command.WithAllBelow())
		{
			if (below.Kind == EUnitKind.Division && !below.IsRemoved)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// The friendly province nearest the middle of the command's divisions on the land, by where each is bound - not beside
	/// foreign land nor with poor roads where there is another; where the headquarters is, unless that is nearer by more
	/// than 50 kilometres.
	/// </summary>
	private int? Among(CUnit unit, CUnit command, CSupplyGroup land, int now)
	{
		var places = new List<int>();
		foreach (CUnit below in command.WithAllBelow())
		{
			if (below.Kind == EUnitKind.Division && !below.IsRemoved && CAgentUnits.DestinationOrPlace(below) is > 0 and var place
				&& ReferenceEquals(_network.AreaOf(place)?.RegionGroup, land))
			{
				places.Add(place);
			}
		}
		if (CStickyCorps.MiddleOf(_state, places) is not { } middle)
		{
			return null;
		}
		var refused = new HashSet<int>();
		foreach (bool fit in new[] { true, false })
		{
			while (Nearest(fit) is { } found)
			{
				CProvince here = _state.Province(now);
				if (now == found.Id || ((!fit || IsFit(here)) && Away(here) <= Away(found) + WorthMoving))
				{
					return now;
				}
				// Not onto a friend's land it would be called home from the next day (moving.md, section 13).
				if (!MayStand(found))
				{
					return now;
				}
				if (CAiMoves.ReachesByLand(_state, _country, unit, found.Id))
				{
					return found.Id;
				}
				refused.Add(found.Id);
				if (refused.Count >= MostRefused)
				{
					return null;
				}
			}
		}
		return null;

		long Away(CProvince province) => CStickyCorps.Between(_state, middle, (province.CentreX, province.CentreY));

		CProvince? Nearest(bool fit)
		{
			CProvince? nearest = null;
			long least = long.MaxValue;
			foreach (CProvince province in Land(land))
			{
				if (Away(province) is var away && away < least && !refused.Contains(province.Id) && (!fit || IsFit(province)))
				{
					least = away;
					nearest = province;
				}
			}
			return nearest;
		}
	}

	private bool MayStand(CProvince province)
	{
		return province.Controller == _country.Tag || CStrandedRecall.MayStay(_state, _country, _network.AreaOf(province.Id));
	}

	private bool IsFit(CProvince province)
	{
		return !CAreaFronts.BordersForeignLand(_state, province) && CSupplyFigures.MostInfrastructure(_state, province) >= LeastInfrastructure;
	}

	private List<CProvince> Land(CSupplyGroup group)
	{
		if (!_lands.TryGetValue(group, out List<CProvince>? land))
		{
			_lands[group] = land = new List<CProvince>();
			foreach (CSupplyArea area in group.Areas)
			{
				foreach (int id in area.Provinces)
				{
					if (CApproaches.IsFriendly(_state, _country, _state.Province(id).Controller))
					{
						land.Add(_state.Province(id));
					}
				}
			}
			land.Sort((a, b) => a.Id.CompareTo(b.Id));
		}
		return land;
	}

	/// <summary>The mean distance to the command's stretch of the line, a foreign border and poor roads counting against a place.</summary>
	private long Score(int id, List<int> home)
	{
		CProvince province = _state.Province(id);
		long total = 0;
		foreach (int position in home)
		{
			total += CMapDistance.Between(province, _state.Province(position), _state.MapWidth);
		}
		return total / home.Count + (CAreaFronts.BordersForeignLand(_state, province) ? BesideForeign : 0)
			+ (CSupplyFigures.MostInfrastructure(_state, province) < LeastInfrastructure ? PoorRoads : 0);
	}

	/// <summary>The line's positions held by a command and all below it, by number; where those are the fewer of its places, its garrison posts.</summary>
	private (List<int> Places, bool OnLine) Home(CUnit command)
	{
		var line = new SortedSet<int>();
		var posts = new SortedSet<int>();
		foreach (CUnit below in command.WithAllBelow())
		{
			if (!below.IsRemoved && below.Sector is { } sector)
			{
				foreach (int province in sector.Provinces)
				{
					(_line.Contains(province) ? line : posts).Add(province);
				}
			}
		}
		bool onLine = line.Count > 0 && line.Count >= posts.Count;
		return (new List<int>(onLine ? line : posts), onLine);
	}
}
