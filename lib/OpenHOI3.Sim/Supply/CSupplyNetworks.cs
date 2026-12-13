using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Supply;

/// <summary>
/// Works out who draws supplies from where: the land is cut into areas, areas on one
/// side are grouped, each group picks a depot, and every province is given how far it
/// is from its own. See <c>docs/mechanics/supply.md</c>, sections 2 to 6.
///
/// The original keeps all of this up to date piece by piece as provinces change hands.
/// This makes it whole each time, which gives what the original has on the first hour
/// of a game and after a load - taking again what its last making worked out where nothing
/// that was worked out from has moved, which gives what a making from nothing gives
/// (<see cref="CSupplyScratch"/>; <c>supply.md</c>, section 2, *Ours*).
/// </summary>
public static class CSupplyNetworks
{
	public const string NavalBase = "naval_base";
	public const string Industry = "industry";

	/// <summary>A province with this much infrastructure at most, in thousandths of a whole, is in no area.</summary>
	public const long LeastInfrastructure = 100;

	/// <summary>What a capital is worth as a depot, over any province that is none.</summary>
	private const long CapitalWorth = 2000;

	/// <summary>What the capital of a country that is nobody's puppet is worth on top.</summary>
	private const long FreeCapitalWorth = 1000000;

	/// <summary>What the capital of a faction's first member is worth on top again, puppet or not.</summary>
	private const long FactionLeaderCapitalWorth = 10000000;

	/// <summary>
	/// What being its holder's acting capital adds to a province's worth as a depot: 2000; a million more where the holder
	/// is nobody's puppet; and ten million more where it is the first member of its faction - asked beside the puppet's
	/// test, not inside it. The original's terms, `confirmed` on the bytes 2026-11-28 (<c>docs/mechanics/supply.md</c>,
	/// section 4).
	/// </summary>
	public static long CapitalTerm(CGameState state, CCountry holder)
	{
		long worth = CapitalWorth;
		if (holder.Overlord is null)
		{
			worth += FreeCapitalWorth;
		}
		List<CCountry> members = CCountryLists.FactionMembers(state, holder.Faction);
		if (members.Count > 0 && members[0] == holder)
		{
			worth += FactionLeaderCapitalWorth;
		}
		return worth;
	}

	/// <summary>
	/// The game's network, made again when a province has changed hands since it was
	/// made or when <paramref name="force"/> says so - a day has passed, say, and with it
	/// whatever else the network hangs on.
	/// </summary>
	public static CSupplyNetwork Refresh(CGameState state, bool force = false)
	{
		if (force || state.SupplyNetwork is not { } network || network.ControlChanges != state.ControlChanges
			|| network.ProvinceCount != state.Provinces.Count)
		{
			// A screen's look keeps nothing and remaps nothing: it is shown the network the game would make now, made
			// beside the game's own, and the game makes its own when a command next asks (CGameState.ScreensLook).
			if (state.LooksOnly)
			{
				return state.SupplyLook ??= Build(state);
			}
			bool had = state.SupplyNetwork is not null;
			long start = System.Diagnostics.Stopwatch.GetTimestamp();
			network = Build(state);
			state.SupplyNetwork = network;
			state.SupplyNetworksMade++;
			long built = System.Diagnostics.Stopwatch.GetTimestamp();
			state.Profile?.Add(CTickProfile.PartPrefix + "the supply network made", built - start);
			if (had)
			{
				Theatres.CAreaRemap.Remap(state, network);
				state.Profile?.Add(CTickProfile.PartPrefix + "the supply network's areas remapped",
					System.Diagnostics.Stopwatch.GetTimestamp() - built);
			}
		}
		return network;
	}

	/// <summary>
	/// The area one province is in, alone and without the rest of the network: the
	/// province and every province its holder controls that is joined to it through such
	/// provinces, each with infrastructure enough to count. Empty for a province that is
	/// in none. It is the rule <see cref="Build"/> cuts the whole map by, for a caller
	/// that asks about one country's home and nothing else.
	/// </summary>
	public static List<int> AreaAround(CGameState state, int start)
	{
		var area = new List<int>();
		CBuilding? roads = null;
		foreach (CBuilding building in state.Buildings)
		{
			if (building.ModifierKey.Equals(CSupplyFigures.Infrastructure, StringComparison.OrdinalIgnoreCase))
			{
				roads = building;
				break;
			}
		}
		bool Counts(CProvince province)
		{
			return province.Controller is not null && roads is not null
				&& province.BuildingMaxLevel(roads).Raw * roads.ModifierValue.Raw / CFixedPoint.Scale > LeastInfrastructure;
		}

		if (start <= 0 || start >= state.Provinces.Count || !Counts(state.Province(start)))
		{
			return area;
		}
		CCountryTag? holder = state.Province(start).Controller;
		var seen = new HashSet<int> { start };
		var waiting = new Stack<int>();
		waiting.Push(start);
		while (waiting.Count > 0)
		{
			int id = waiting.Pop();
			area.Add(id);
			foreach (CProvinceEdge edge in state.Province(id).Edges)
			{
				CProvince next = state.Province(edge.To);
				if (next.Controller == holder && Counts(next) && seen.Add(next.Id))
				{
					waiting.Push(next.Id);
				}
			}
		}
		return area;
	}

	/// <summary>
	/// The network made in the game's kept arrays, taking what the last making worked out where nothing it was worked out
	/// from has moved (<see cref="CSupplyScratch"/>). Where what is kept is checked (<see cref="CGameState.CheckKept"/>),
	/// the network is made again from nothing beside it, and a difference in anything it gives is thrown.
	/// </summary>
	public static CSupplyNetwork Build(CGameState state)
	{
		CSupplyScratch scratch = CSupplyScratch.Take(state);
		CSupplyNetwork network = Make(state, scratch, timed: true);
		scratch.GiveBack(state);
		if (state.CheckKept)
		{
			CSupplyNetwork whole = Make(state, CSupplyScratch.Unkept(state), timed: false);
			if (CSupplyDigest.Difference(network, whole) is { } difference)
			{
				throw new InvalidOperationException($"the supply network made with what was kept differs from one made from nothing: {difference}");
			}
		}
		return network;
	}

	private static CSupplyNetwork Make(CGameState state, CSupplyScratch scratch, bool timed)
	{
		var network = new CSupplyNetwork(state.Provinces.Count) { ControlChanges = state.ControlChanges };
		// Each part timed where the game is profiled, as a part of the making's step.
		CGameState? profiled = timed ? state : null;
		long at = state.Profile is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
		var build = new CBuild(state, network, scratch);
		build.MakeAreas();
		Timed(profiled, PartAreas, ref at);
		build.MakeGroups();
		Timed(profiled, PartGroups, ref at);
		build.MakeRegionGroups();
		Timed(profiled, PartRegionGroups, ref at);
		build.GiveDepots();
		Timed(profiled, PartDepots, ref at);
		build.MeasureDistances();
		Timed(profiled, PartDistances, ref at);
		return network;
	}

	private const string PartAreas = CTickProfile.PartPrefix + "the supply network made: its areas, ports and neighbours";
	private const string PartGroups = CTickProfile.PartPrefix + "the supply network made: its groups and their depots";
	private const string PartRegionGroups = CTickProfile.PartPrefix + "the supply network made: the AI's grouping";
	private const string PartDepots = CTickProfile.PartPrefix + "the supply network made: each province's depot";
	private const string PartDistances = CTickProfile.PartPrefix + "the supply network made: the distances";

	private static void Timed(CGameState? state, string part, ref long at)
	{
		if (state?.Profile is { } profile)
		{
			long now = System.Diagnostics.Stopwatch.GetTimestamp();
			profile.Add(part, now - at);
			at = now;
		}
	}

	/// <summary>One making of the network: what is looked up over and over, kept for the length of it.</summary>
	private sealed class CBuild
	{
		private readonly CGameState _state;
		private readonly CSupplyNetwork _network;
		private readonly long[] _mostInfrastructure;
		private readonly CBuilding? _navalBase;
		private readonly CBuilding? _industry;
		private readonly Dictionary<CCountryTag, List<CSupplyArea>> _areasOf = new();

		/// <summary>For each province, the area its owner's capital is in, or null: asked for every province near every other.</summary>
		private readonly CSupplyArea?[] _ownersCapitalArea;

		/// <summary>For a province that is its holder's acting capital, that holder; null for any other.</summary>
		private readonly CCountry?[] _capitalHolder;

		/// <summary>Each province's step once it has been asked for; nought until then, a step being one at least.</summary>
		private readonly int[] _step;

		/// <summary>The version of each province's modifier its kept step was worked out at.</summary>
		private readonly int[] _stepVersion;

		/// <summary>Each province's holder's place among the countries where it may be in an area, else -1.</summary>
		private readonly int[] _holderOf;

		private readonly Stack<(int Province, int Edge)> _walk;
		private readonly Stack<(CSupplyArea Area, int Neighbour)> _waiting;
		private readonly Queue<int> _spreading;

		public CBuild(CGameState state, CSupplyNetwork network, CSupplyScratch scratch)
		{
			_state = state;
			_network = network;
			_mostInfrastructure = scratch.MostInfrastructure;
			_step = scratch.Steps;
			_stepVersion = scratch.StepVersions;
			_ownersCapitalArea = scratch.OwnersCapitalArea;
			_capitalHolder = scratch.CapitalHolder;
			_holderOf = scratch.HolderOf;
			_walk = scratch.Walk;
			_waiting = scratch.Waiting;
			_spreading = scratch.Spreading;
			_scratch = scratch;
			CBuilding? roads = CSupplyFigures.Roads(state);
			foreach (CBuilding building in state.Buildings)
			{
				if (building.Key.Equals(NavalBase, StringComparison.OrdinalIgnoreCase))
				{
					_navalBase = building;
				}
				else if (building.Key.Equals(Industry, StringComparison.OrdinalIgnoreCase))
				{
					_industry = building;
				}
			}
			// The most infrastructure and the largest port are what is built, which moves only where a road or a naval base
			// is built, as the game counts each: kept from the last making while neither count has moved.
			int roadsBuilt = state.BuiltChangesOf(roads);
			int portsBuilt = state.BuiltChangesOf(_navalBase);
			if (scratch.RoadsBuilt == roadsBuilt && scratch.PortsBuilt == portsBuilt)
			{
				_mostWithoutCapital = scratch.MostWithoutCapital;
				// A depot scored whole is worth what is built around it, so it is kept only while that is.
				_depotsKept = scratch.DepotsOf;
				return;
			}
			foreach (CProvince province in state.Provinces)
			{
				_mostInfrastructure[province.Id] = CSupplyFigures.MostInfrastructure(province, roads);
			}
			long mostRoads = 0;
			long mostPort = 0;
			foreach (CProvince province in state.Provinces)
			{
				mostRoads = Math.Max(mostRoads, _mostInfrastructure[province.Id]);
				mostPort = Math.Max(mostPort, PortLevel(province));
			}
			_mostWithoutCapital = mostRoads + mostPort;
			scratch.RoadsBuilt = roadsBuilt;
			scratch.PortsBuilt = portsBuilt;
			scratch.MostWithoutCapital = _mostWithoutCapital;
		}

		/// <summary>The game's kept arrays, and what the last making worked out (<see cref="CSupplyScratch"/>).</summary>
		private readonly CSupplyScratch _scratch;

		/// <summary>
		/// The most a province that is no capital can be worth as a depot: the most infrastructure and the largest port
		/// anywhere, none below nought - each term of its average being one province's infrastructure and, or not, its port.
		/// </summary>
		private readonly long _mostWithoutCapital;

		// --- areas ---

		/// <summary>Whether a province can be in an area at all: somebody holds it and it has roads enough.</summary>
		private bool Counts(CProvince province)
		{
			return province.Controller is not null && _mostInfrastructure[province.Id] > LeastInfrastructure;
		}

		/// <summary>A country's list's order, <see cref="CCountryLists.SortByControlOrder"/>'s: its place, then its number.</summary>
		private static readonly IComparer<CProvince> ByControlOrder = Comparer<CProvince>.Create(
			static (a, b) => a.ControlOrder != b.ControlOrder ? a.ControlOrder.CompareTo(b.ControlOrder) : a.Id.CompareTo(b.Id));

		/// <summary>Whether provinces gathered in the order of their numbers are in their list's order already: no place falls.</summary>
		private static bool InControlOrder(ArraySegment<CProvince> provinces)
		{
			for (int at = 1; at < provinces.Count; at++)
			{
				if (provinces[at].ControlOrder < provinces[at - 1].ControlOrder)
				{
					return false;
				}
			}
			return true;
		}

		private long PortLevel(CProvince province)
		{
			return _navalBase is null ? 0 : province.BuildingMaxLevel(_navalBase).Raw;
		}

		/// <summary>
		/// What an area's harbours are ranked by, the original's <c>UsableNavalBaseLevel</c>: the naval base's level as it
		/// works - not as it was built - and nought for a port on the Baltic while the Baltic is closed to its owner
		/// (reversing/findings/FINDINGS-supplyconvoys.md, section 4).
		/// </summary>
		private long RankLevel(CProvince province)
		{
			if (_navalBase is null || Movement.CMovementRules.IsShutInBaltic(_state, province))
			{
				return 0;
			}
			return province.BuildingLevel(_navalBase).Raw;
		}

		private bool HasWorkingPort(CProvince province)
		{
			return province.Owner is not null && province.PortSea != 0 && PortLevel(province) > 0;
		}

		private CSupplyArea? CapitalArea(CCountryTag? tag)
		{
			return _state.Country(tag) is { ActingCapital: > 0 } country ? _network.AreaOf(country.ActingCapital) : null;
		}

		public void MakeAreas()
		{
			// What each country holds, in the order of its list of the provinces it controls - as it took them, which at a new
			// game of 1936 is the order of the provinces' numbers (supply.md, section 2).
			// Only the provinces an area can start from: one that cannot be in any is passed over by the walk below wherever
			// it stands in its holder's list. They are gathered country by country into one array, each country's in the
			// order of the provinces' numbers, then put in its list's order - where a country's places are in that order
			// already, as a loaded game's and most of a new game's are, nothing is sorted. Each country's list grown one by
			// one and sorted every time was a third of a making.
			IReadOnlyList<CCountry> countries = _state.Countries;
			var placeOf = new Dictionary<CCountryTag, int>(countries.Count);
			for (int at = 0; at < countries.Count; at++)
			{
				placeOf.TryAdd(countries[at].Tag, at);
			}
			int[] holderOf = _holderOf;
			var starts = new int[countries.Count + 1];
			foreach (CProvince province in _state.Provinces)
			{
				int place = -1;
				if (province.Controller is { } holder && Counts(province) && placeOf.TryGetValue(holder, out int found))
				{
					place = found;
					if (province.Id > 0)
					{
						starts[place + 1]++;
					}
				}
				holderOf[province.Id] = place;
			}
			for (int at = 0; at < countries.Count; at++)
			{
				starts[at + 1] += starts[at];
			}
			var held = new CProvince[starts[countries.Count]];
			int[] next = (int[])starts.Clone();
			foreach (CProvince province in _state.Provinces)
			{
				if (province.Id > 0 && holderOf[province.Id] is int place and >= 0)
				{
					held[next[place]++] = province;
				}
			}

			// A country's areas are its walk's alone: the walk crosses only provinces at its place, so they are what the
			// provinces that can start one, in its list's order, make of the map's edges, which never move - and province
			// nought, which no list holds but an edge could lead to. Where those are the last making's one for one, its areas
			// are the last making's, and are taken as they were found (CSupplyScratch).
			CSupplyScratch scratch = _scratch;
			int[] keptStarts = scratch.HeldStarts;
			CProvince[] keptHeld = scratch.Held;
			bool remembers = scratch.Remembers && scratch.HolderOfNought == holderOf[0];
			List<int[]>?[] keptAreas = scratch.AreasOf;
			var areasFound = new List<int[]>?[countries.Count];
			for (int at = 0; at < countries.Count; at++)
			{
				CCountry country = countries[at];
				var areas = new List<CSupplyArea>();
				_areasOf[country.Tag] = areas;
				var provinces = new ArraySegment<CProvince>(held, starts[at], starts[at + 1] - starts[at]);
				if (!InControlOrder(provinces))
				{
					Array.Sort(held, starts[at], provinces.Count, ByControlOrder);
				}
				if (remembers && at + 1 < keptStarts.Length && keptAreas[at] is { } kept
					&& keptStarts[at + 1] - keptStarts[at] == provinces.Count
					&& provinces.AsSpan().SequenceEqual(new ReadOnlySpan<CProvince>(keptHeld, keptStarts[at], provinces.Count)))
				{
					foreach (int[] keptArea in kept)
					{
						var area = new CSupplyArea(country.Tag) { Number = _network.Areas.Count };
						area.Provinces.AddRange(keptArea);
						foreach (int id in keptArea)
						{
							_network.SetArea(id, area);
						}
						areas.Add(area);
						_network.Areas.Add(area);
						_foundIn.Add(keptArea);
					}
					areasFound[at] = kept;
					continue;
				}
				foreach (CProvince province in provinces)
				{
					int id = province.Id;
					if (_network.AreaOf(id) is null && Counts(province))
					{
						var area = new CSupplyArea(country.Tag) { Number = _network.Areas.Count };
						Flood(area, id, at);
						areas.Add(area);
						_network.Areas.Add(area);
					}
				}
				var found = new List<int[]>(areas.Count);
				foreach (CSupplyArea area in areas)
				{
					int[] provincesFound = area.Provinces.ToArray();
					found.Add(provincesFound);
					_foundIn.Add(provincesFound);
				}
				areasFound[at] = found;
			}
			scratch.Held = held;
			scratch.HeldStarts = starts;
			scratch.HolderOfNought = holderOf[0];
			scratch.AreasOf = areasFound;

			foreach (CSupplyArea area in _network.Areas)
			{
				FindPorts(area);
			}
			// For each area, the area whose neighbours were last being found when it was met, plus one: an area already
			// among them is met again on every edge it shares, and its list was looked through each time.
			var met = new int[_network.Areas.Count];
			foreach (CSupplyArea area in _network.Areas)
			{
				FindNeighbours(area, met);
			}
		}

		/// <summary>
		/// Takes a province into an area and then, edge by edge, every neighbour the same
		/// country holds that counts and is in none yet, each with its own neighbours
		/// before the next: the order the original's own walk leaves them in.
		/// </summary>
		private void Flood(CSupplyArea area, int start, int place)
		{
			// A province's edges are gone through in place up to the first that takes a neighbour in, where the walk was put
			// back on the stack for every edge; the order is the same. Every province taken has the start's holder, and a
			// province has that holder and counts exactly where it stands at the holder's place (_holderOf).
			Stack<(int Province, int Edge)> walk = _walk;
			Take(area, start);
			walk.Push((start, 0));
			while (walk.Count > 0)
			{
				(int id, int at) = walk.Pop();
				CProvinceEdge[] edges = _state.Province(id).Edges;
				while (at < edges.Length)
				{
					int next = _state.Province(edges[at].To).Id;
					at++;
					if (_holderOf[next] == place && _network.AreaOf(next) is null)
					{
						Take(area, next);
						walk.Push((id, at));
						walk.Push((next, 0));
						break;
					}
				}
			}
		}

		private void Take(CSupplyArea area, int province)
		{
			area.Provinces.Add(province);
			_network.SetArea(province, area);
		}

		private void FindPorts(CSupplyArea area)
		{
			CSupplyArea? home = CapitalArea(area.Controller);
			foreach (int id in area.Provinces)
			{
				CProvince province = _state.Province(id);
				if (!HasWorkingPort(province))
				{
					continue;
				}
				// The largest naval base first, and of two alike the one found first: a new
				// one goes behind the last that is no smaller.
				long level = RankLevel(province);
				int at = area.Ports.Count;
				while (at > 0 && RankLevel(_state.Province(area.Ports[at - 1])) < level)
				{
					at--;
				}
				area.Ports.Insert(at, id);
			}
			area.IsLandlocked = area.Ports.Count == 0;
			area.MayHoldDepot = area.Ports.Count > 0;
			if (!area.MayHoldDepot && ReferenceEquals(home, area) && _industry is not null)
			{
				foreach (int id in area.Provinces)
				{
					if (_state.Province(id).BuildingMaxLevel(_industry) > CFixedPoint.Zero)
					{
						area.MayHoldDepot = true;
						break;
					}
				}
			}
		}

		private void FindNeighbours(CSupplyArea area, int[] met)
		{
			int mark = area.Number + 1;
			foreach (int id in area.Provinces)
			{
				foreach (CProvinceEdge edge in _state.Province(id).Edges)
				{
					if (_network.AreaOf(edge.To) is { } other && !ReferenceEquals(other, area) && met[other.Number] != mark)
					{
						met[other.Number] = mark;
						area.Neighbours.Add(other);
					}
				}
			}
		}

		// --- groups ---

		public void MakeGroups()
		{
			// What picking a depot asks of every province near every province, found once: the areas are made by now.
			int count = _state.Provinces.Count;
			// The two province arrays come cleared (CSupplyScratch.Take).
			var capitalAreas = new CSupplyArea?[_state.Countries.Count];
			foreach (CCountry country in _state.Countries)
			{
				capitalAreas[country.Index] = CapitalArea(country.Tag);
				int capital = country.ActingCapital;
				if (capital > 0 && capital < count && ReferenceEquals(_state.Country(_state.Province(capital).Controller), country))
				{
					_capitalHolder[capital] = country;
				}
			}
			foreach (CProvince province in _state.Provinces)
			{
				if (_state.Country(province.Owner) is { } owner)
				{
					_ownersCapitalArea[province.Id] = capitalAreas[owner.Index];
				}
			}

			foreach (CCountry country in _state.Countries)
			{
				foreach (CSupplyArea area in _areasOf[country.Tag])
				{
					if (area.Group is null)
					{
						var group = new CSupplyGroup();
						Collect(group, area);
						PickDepot(group);
						_network.Groups.Add(group);
					}
				}
			}
			_scratch.DepotsOf = _depotsFound;
		}

		/// <summary>
		/// Puts an area in a group and with it every area beside it that belongs: one held
		/// by a country on the side of whoever holds the group's first area, or one with
		/// no port, away from its holder's capital, whose holder may use that country's
		/// ground.
		/// </summary>
		private void Collect(CSupplyGroup group, CSupplyArea start)
		{
			Stack<(CSupplyArea Area, int Neighbour)> waiting = _waiting;
			Join(group, start);
			waiting.Push((start, 0));
			while (waiting.Count > 0)
			{
				(CSupplyArea area, int at) = waiting.Pop();
				if (at >= area.Neighbours.Count)
				{
					continue;
				}
				waiting.Push((area, at + 1));
				CSupplyArea next = area.Neighbours[at];
				if (next.Group is null && Belongs(group, next))
				{
					Join(group, next);
					waiting.Push((next, 0));
				}
			}
		}

		/// <summary>
		/// The AI's grouping: an area joins where its holder is not the rebels and is on the side of whoever holds the
		/// group's first area, or fighting a war beside it and no enemy of it.
		/// </summary>
		public void MakeRegionGroups()
		{
			int made = 0;
			foreach (CCountry country in _state.Countries)
			{
				foreach (CSupplyArea start in _areasOf[country.Tag])
				{
					if (start.RegionGroup is not null)
					{
						continue;
					}
					var group = new CSupplyGroup { Order = made++ };
					Stack<(CSupplyArea Area, int Neighbour)> waiting = _waiting;
					start.RegionGroup = group;
					group.Areas.Add(start);
					waiting.Push((start, 0));
					while (waiting.Count > 0)
					{
						(CSupplyArea area, int at) = waiting.Pop();
						if (at >= area.Neighbours.Count)
						{
							continue;
						}
						waiting.Push((area, at + 1));
						CSupplyArea next = area.Neighbours[at];
						if (next.RegionGroup is null && BelongsToRegion(group, next))
						{
							next.RegionGroup = group;
							group.Areas.Add(next);
							waiting.Push((next, 0));
						}
					}
				}
			}
		}

		private bool BelongsToRegion(CSupplyGroup group, CSupplyArea area)
		{
			if (area.Controller.Value == Revolts.CRebelFactions.Rebels || _state.Country(area.Controller) is not { } holder
				|| _state.Country(group.Areas[0].Controller) is not { } first)
			{
				return false;
			}
			return CSupplyRelations.IsSameSide(holder, first)
				|| (CCountryLists.FightingTogether(_state, first.Tag, holder.Tag) && !CCountryLists.IsEnemy(_state, first, holder.Tag));
		}

		private static void Join(CSupplyGroup group, CSupplyArea area)
		{
			area.Group = group;
			group.Areas.Add(area);
		}

		private bool Belongs(CSupplyGroup group, CSupplyArea area)
		{
			if (_state.Country(area.Controller) is not { } holder
				|| _state.Country(group.Areas[0].Controller) is not { } first)
			{
				return false;
			}
			if (CSupplyRelations.IsSameSide(holder, first))
			{
				return true;
			}
			return area.IsLandlocked && !ReferenceEquals(area, CapitalArea(holder.Tag))
				&& CSupplyRelations.CanOperateIn(_state, holder, first);
		}

		/// <summary>
		/// Gives a group its depot: the province worth most, of all its areas'. Nothing
		/// for a group of one area that may hold no depot on its own.
		/// </summary>
		private void PickDepot(CSupplyGroup group)
		{
			group.Depot = 0;
			if (group.Areas.Count <= 1 && !group.Areas[0].MayHoldDepot)
			{
				return;
			}

			// The capitals first. A province that is no capital is worth an average of terms each of which is at most the
			// most infrastructure and the largest port anywhere (_mostWithoutCapital); where a capital is worth more than
			// that, as a free country's is by its million, nothing else can come near it, and the depot is the first capital
			// worth the most - the one the walk of every province below would keep. Every province of a large group was
			// scored against every province near it to find what its capital had decided.
			long most = long.MinValue;
			int mostAt = 0;
			foreach (CSupplyArea area in group.Areas)
			{
				CSupplyArea? home = null;
				bool homeFound = false;
				foreach (int id in area.Provinces)
				{
					if (_capitalHolder[id] is null)
					{
						continue;
					}
					if (!homeFound)
					{
						home = CapitalArea(_state.Province(area.Provinces[0]).Owner);
						homeFound = true;
					}
					long worth = Worth(group, area, home, id);
					if (worth > most)
					{
						most = worth;
						mostAt = id;
					}
				}
			}
			if (most > _mostWithoutCapital)
			{
				group.Depot = mostAt;
				// Where what is kept is checked (CGameState.CheckKept), every province scored after all.
				if (_state.CheckKept && BestOfAll(group) != mostAt)
				{
					throw new InvalidOperationException($"a group's depot {mostAt} by its capitals, {BestOfAll(group)} scored whole");
				}
				return;
			}
			// Every province scored, unless the last making scored this group and nothing the scoring reads has moved: what is
			// built (the depots are forgotten with it, _depotsKept), and what Facts writes out.
			(int[][] areas, long[] facts) = Facts(group);
			int[] first = areas[0];
			if (_depotsKept is not null && _depotsKept.TryGetValue(first, out (int[][] Areas, long[] Facts, int Depot) kept)
				&& kept.Areas.AsSpan().SequenceEqual(areas) && kept.Facts.AsSpan().SequenceEqual(facts))
			{
				group.Depot = kept.Depot;
			}
			else
			{
				group.Depot = BestOfAll(group);
			}
			_depotsFound[first] = (areas, facts, group.Depot);
		}

		/// <summary>The depots the last making scored whole, by its first area's provinces as found; null where what is built has moved since.</summary>
		private readonly Dictionary<int[], (int[][] Areas, long[] Facts, int Depot)>? _depotsKept;

		/// <summary>The depots this making scored whole or took, for the next (<see cref="CSupplyScratch.DepotsOf"/>).</summary>
		private readonly Dictionary<int[], (int[][] Areas, long[] Facts, int Depot)> _depotsFound = new(ReferenceEqualityComparer.Instance);

		/// <summary>Each area's provinces in the array they were found in, by its number: shared by a kept area with the making it was found in.</summary>
		private readonly List<int[]> _foundIn = new();

		/// <summary>
		/// Everything scoring every province of a group reads that can move, but what is built: its areas and their order,
		/// each by the array its provinces were found in - which a country's areas taken from the last making share with it,
		/// so one array is one list of provinces in one order; for each area, whether it is its first province's owner's
		/// capital's area and whether it may hold a depot; and for each province in order, its holder's capital term where
		/// it is that holder's acting capital, and whether its owner's capital is in its own area (<see cref="Worth"/>). The
		/// provinces near each are the map's, and which of them are in the group are those of its areas.
		/// </summary>
		private (int[][] Areas, long[] Facts) Facts(CSupplyGroup group)
		{
			var areas = new int[group.Areas.Count][];
			int count = group.Areas.Count;
			foreach (CSupplyArea area in group.Areas)
			{
				count += area.Provinces.Count;
			}
			var facts = new long[count];
			int at = 0;
			for (int index = 0; index < group.Areas.Count; index++)
			{
				CSupplyArea area = group.Areas[index];
				areas[index] = _foundIn[area.Number];
				CSupplyArea? home = CapitalArea(_state.Province(area.Provinces[0]).Owner);
				facts[at++] = (ReferenceEquals(home, area) ? 1 : 0) | (area.MayHoldDepot ? 2 : 0);
				foreach (int id in area.Provinces)
				{
					long capital = _capitalHolder[id] is { } holder ? CapitalTerm(_state, holder) : 0;
					facts[at++] = capital * 2 + (ReferenceEquals(_ownersCapitalArea[id], area) ? 1 : 0);
				}
			}
			return (areas, facts);
		}

		/// <summary>The province worth most of every province of the group's areas, the earlier of two alike; 0 for none above nought.</summary>
		private int BestOfAll(CSupplyGroup group)
		{
			long best = 0;
			int depot = 0;
			foreach (CSupplyArea area in group.Areas)
			{
				if (area.Provinces.Count == 0)
				{
					continue;
				}
				CSupplyArea? home = CapitalArea(_state.Province(area.Provinces[0]).Owner);
				foreach (int id in area.Provinces)
				{
					long worth = Worth(group, area, home, id);
					if (worth > best)
					{
						best = worth;
						depot = id;
					}
				}
			}
			return depot;
		}

		/// <summary>What a province of a group is worth as its depot (<c>supply.md</c>, section 4).</summary>
		private long Worth(CSupplyGroup group, CSupplyArea area, CSupplyArea? home, int id)
		{
			CProvince province = _state.Province(id);
			long port = PortLevel(province);
			long worth = _mostInfrastructure[id];
			if (!ReferenceEquals(area, home))
			{
				worth += port;
			}

			IReadOnlyList<int> ring = CNearProvinces.Of(_state, province);
			for (int at = 0; at < ring.Count; at++)
			{
				int near = ring[at];
				if (_network.AreaOf(near) is not { } theirs || !ReferenceEquals(theirs.Group, group))
				{
					continue;
				}
				worth += _mostInfrastructure[near];
				if (!ReferenceEquals(theirs, _ownersCapitalArea[near]))
				{
					worth += port;
				}
			}
			worth /= ring.Count + 1;

			if (_capitalHolder[id] is { } holder)
			{
				worth += CapitalTerm(_state, holder);
			}
			return worth;
		}

		// --- depots ---

		public void GiveDepots()
		{
			// What the asking gave each area, by its number, once it has been asked about one of its provinces: every province
			// of an area has its holder, and the asking reads nothing else of the province it starts from but its owner, which
			// is known by then to be somebody, and its holder - so it answers every province of the area alike. Asked again
			// for each, a large area with no depot of its own was walked once for each of its provinces.
			var found = new int[_network.Areas.Count];
			Array.Fill(found, -1);
			foreach (CProvince province in _state.Provinces)
			{
				if (province.Owner is null || _network.AreaOf(province.Id) is not { } area)
				{
					continue;
				}
				CSupplyGroup? group = area.Group;
				if (group is not null && (group.Areas.Count >= 2 || area.MayHoldDepot) && group.Depot != 0)
				{
					_network.SetDepot(province.Id, group.Depot);
				}
				else if (_state.Country(province.Controller) is { } holder)
				{
					if (found[area.Number] < 0)
					{
						found[area.Number] = Find(holder, province, new List<CSupplyArea>(), null);
					}
					else if (_state.CheckKept && Find(holder, province, new List<CSupplyArea>(), null) != found[area.Number])
					{
						throw new InvalidOperationException($"province {province.Id}: its depot by asking differs from its area's first");
					}
					_network.SetDepot(province.Id, found[area.Number]);
				}
			}
		}

		/// <summary>
		/// The depot of a province whose group gave it none: the capital where the area is
		/// the capital's, and otherwise whatever an area beside it draws on - a friend's
		/// first where the area has no port, then the master's, the country's own and its
		/// fellow puppets', and a friend's again.
		/// </summary>
		private int Find(CCountry self, CProvince province, List<CSupplyArea> visited, CCountry? origin)
		{
			CSupplyArea? area = _network.AreaOf(province.Id);
			if (area is null || visited.Contains(area) || province.Owner is null)
			{
				return 0;
			}
			visited.Add(area);
			origin ??= self;

			if (province.Controller == self.Tag)
			{
				if (!area.MayHoldDepot)
				{
					foreach (CSupplyArea next in area.Neighbours)
					{
						if (!visited.Contains(next) && _state.Country(next.Controller) is { } theirs
							&& CSupplyRelations.IsFriendly(_state, origin, theirs)
							&& Find(theirs, _state.Province(next.Provinces[0]), visited, theirs) is > 0 and int found)
						{
							return found;
						}
					}
				}

				if (origin.Overlord is { } master)
				{
					foreach (CSupplyArea next in area.Neighbours)
					{
						if (!visited.Contains(next) && next.Controller == master && _state.Country(master) is { } theirs
							&& Find(theirs, _state.Province(next.Provinces[0]), visited, theirs) is > 0 and int found)
						{
							return found;
						}
					}
				}
				if (origin.ActingCapital > 0 && ReferenceEquals(area, _network.AreaOf(origin.ActingCapital)))
				{
					return origin.ActingCapital;
				}

				if (ReferenceEquals(origin, self) && area.Ports.Count > 0 && BestBuilt(area) is > 0 and int built)
				{
					return built;
				}

				foreach (CSupplyArea next in area.Neighbours)
				{
					if (visited.Contains(next) || _state.Country(next.Controller) is not { } theirs)
					{
						continue;
					}
					bool ours = theirs.Tag == origin.Tag || theirs.Overlord == origin.Tag
						|| (theirs.Overlord is not null && theirs.Overlord == origin.Overlord);
					if (ours && Find(theirs, _state.Province(next.Provinces[0]), visited, theirs) is > 0 and int found)
					{
						return found;
					}
				}
				foreach (CSupplyArea next in area.Neighbours)
				{
					if (!visited.Contains(next) && _state.Country(next.Controller) is { } theirs
						&& CSupplyRelations.IsFriendly(_state, origin, theirs)
						&& Find(theirs, _state.Province(next.Provinces[0]), visited, theirs) is > 0 and int found)
					{
						return found;
					}
				}
			}

			return ReferenceEquals(origin, self) && area.Ports.Count > 0 ? area.Ports[0] : 0;
		}

		/// <summary>The province of an area with the most infrastructure in and beside it, within the area.</summary>
		private int BestBuilt(CSupplyArea area)
		{
			long best = 0;
			int at = 0;
			foreach (int id in area.Provinces)
			{
				long worth = _mostInfrastructure[id];
				foreach (CProvinceEdge edge in _state.Province(id).Edges)
				{
					if (ReferenceEquals(_network.AreaOf(edge.To), area))
					{
						worth += _mostInfrastructure[edge.To];
					}
				}
				if (worth > best)
				{
					best = worth;
					at = id;
				}
			}
			return at;
		}

		// --- distances ---

		public void MeasureDistances()
		{
			int count = _state.Provinces.Count;
			for (int id = 0; id < count; id++)
			{
				_network.SetDistance(id, _network.DepotOf(id) != 0 ? CSupplyNetwork.Unreached : 0, 0);
			}
			// A depot's spread crosses only the provinces drawing on it, each entered at its step, and reads nothing else: where
			// those provinces are the last making's and no step of theirs has moved, its distances and hops are the last
			// making's (CSupplyScratch). Each depot's provinces are chained by number, and counted less those that drew on it
			// then: a count of nought, every one of them having drawn on it then, is the same provinces.
			CSupplyScratch scratch = _scratch;
			int[] first = scratch.FirstDrawing;
			int[] next = scratch.NextDrawing;
			int[] drawing = scratch.Drawing;
			bool remembers = scratch.Remembers;
			if (remembers)
			{
				Array.Clear(first);
				Array.Clear(drawing);
				for (int id = count - 1; id > 0; id--)
				{
					int depot = _network.DepotOf(id);
					next[id] = 0;
					if (depot > 0)
					{
						next[id] = first[depot];
						first[depot] = id;
						drawing[depot]++;
					}
				}
				int[] was = scratch.Depot;
				for (int id = 1; id < count; id++)
				{
					if (was[id] > 0)
					{
						drawing[was[id]]--;
					}
				}
			}
			for (int id = 1; id < count; id++)
			{
				if (_network.DepotOf(id) != id)
				{
					continue;
				}
				if (remembers && drawing[id] == 0 && SameAsLast(id))
				{
					for (int at = first[id]; at > 0; at = next[at])
					{
						_network.SetDistance(at, scratch.Distance[at], scratch.Hops[at]);
					}
					continue;
				}
				Spread(id);
			}
			for (int id = 0; id < count; id++)
			{
				scratch.Depot[id] = _network.DepotOf(id);
				scratch.Distance[id] = _network.DistanceOf(id);
				scratch.Hops[id] = _network.HopsOf(id);
			}
			scratch.Remembers = true;
		}

		/// <summary>
		/// Whether every province drawing on the depot drew on it at the last making - the counts being the same, none has
		/// come or gone - and no step of theirs has moved since: a step that making worked out is the one kept, and one it
		/// did not ask for was never asked, the province being out of the spread's reach through the same provinces.
		/// </summary>
		private bool SameAsLast(int depot)
		{
			int[] was = _scratch.Depot;
			for (int at = _scratch.FirstDrawing[depot]; at > 0; at = _scratch.NextDrawing[at])
			{
				if (was[at] != depot)
				{
					return false;
				}
				int kept = _step[at];
				if (kept != 0 && StepOf(_state.Province(at)) != kept)
				{
					return false;
				}
			}
			return true;
		}

		/// <summary>
		/// A province's step (<see cref="CSupplyFigures.Step"/>): the one kept from an earlier making where its modifier has
		/// not changed since (<see cref="CSupplyScratch.Steps"/>), else worked out and kept.
		/// </summary>
		private int StepOf(CProvince province)
		{
			int id = province.Id;
			int version = province.Modifier.Version;
			int step = _step[id];
			if (step == 0 || _stepVersion[id] != version)
			{
				_step[id] = step = CSupplyFigures.Step(province);
				_stepVersion[id] = version;
			}
			else if (_state.CheckKept && CSupplyFigures.Step(province) != step)
			{
				throw new InvalidOperationException($"province {id}: step {step} kept, {CSupplyFigures.Step(province)} worked out again");
			}
			return step;
		}

		/// <summary>
		/// From a depot outwards: a province that draws on it is as far as the nearest
		/// province beside it that does, and its own step further. A province that
		/// turns out nearer is looked at again, so what is left is the least there is.
		/// </summary>
		private void Spread(int depot)
		{
			_network.SetDistance(depot, 0, _network.HopsOf(depot));
			Queue<int> waiting = _spreading;
			waiting.Enqueue(depot);
			while (waiting.Count > 0)
			{
				int from = waiting.Dequeue();
				int distance = _network.DistanceOf(from);
				int hops = _network.HopsOf(from);
				foreach (CProvinceEdge edge in _state.Province(from).Edges)
				{
					// Only a province drawing on this depot is crossed, which is asked first: a step is the same whenever it
					// is first worked out, so asking it of none of the others changes nothing.
					if (_network.DepotOf(edge.To) != depot)
					{
						continue;
					}
					int further = distance + StepOf(_state.Province(edge.To));
					if (further < _network.DistanceOf(edge.To))
					{
						_network.SetDistance(edge.To, further, hops + 1);
						waiting.Enqueue(edge.To);
					}
				}
			}
		}
	}
}
