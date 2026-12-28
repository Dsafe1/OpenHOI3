using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The prepared fronts of an enhanced game (<see cref="CPreparedFront"/>): which provinces across its borders each AI
/// country is told how many divisions to line up against this hour. Ours. See <c>docs/mechanics/moving.md</c>, section
/// 11.8.
/// </summary>
public static class CPreparedFronts
{
	/// <summary>
	/// Every country's entries worked out again, before the hour's passes: they run side by side and only read them. None
	/// for a country a person plays, nor in a faithful game. The first entry of the file that names a province has it.
	/// </summary>
	public static void Refresh(CGameState state)
	{
		bool any = state.Rules.Enhanced && state.PreparedFronts.Count > 0;
		// Each entry's provinces and who borders them, looked through the map once for all the countries.
		var borders = new (List<int> Across, HashSet<CCountryTag> Beside)?[state.PreparedFronts.Count];
		foreach (CCountry country in state.Countries)
		{
			Dictionary<int, CPreparedFrontHeld> prepared = country.UnitAi.PreparedProvinces;
			prepared.Clear();
			country.UnitAi.ClosedLands.Clear();
			country.UnitAi.HostLands.Clear();
			if (!any || !country.UnitAi.RunsUnits || state.Played.Contains(country.Tag))
			{
				continue;
			}
			bool? invaded = null;
			for (int index = 0; index < state.PreparedFronts.Count; index++)
			{
				CPreparedFront front = state.PreparedFronts[index];
				// One that faces a whole country looks through the map for it, and an ally's border may do in place of its own:
				// only once its conditions hold.
				bool asked = front.Holders.Count > 0 || front.FromAllies;
				if (asked && !CConditions.Holds(state, front.Trigger, CEventScope.Start(country.Tag)))
				{
					continue;
				}
				// The borders first: they are the cheaper to ask, and most countries have none with it.
				(List<int> across, HashSet<CCountryTag> beside) = borders[index] ??= Borders(state, front);
				if (!front.FromAllies && !beside.Contains(country.Tag))
				{
					continue;
				}
				var facing = new HashSet<int>();
				List<int> faced = Faced(state, country, front, across, prepared, facing);
				if (faced.Count == 0 || (!asked && !CConditions.Holds(state, front.Trigger, CEventScope.Start(country.Tag))))
				{
					continue;
				}
				int least = front.MinDivisions;
				if (least > 0 && (invaded ??= IsInvaded(state, country)))
				{
					least = 0;
				}
				var held = new CPreparedFrontHeld(front, faced.Count, facing.Count, least);
				foreach (int id in faced)
				{
					prepared[id] = held;
					Close(state, country, held, state.Province(id));
					OpenHosts(state, country, held, state.Province(id));
				}
			}
		}
	}

	/// <summary>
	/// The holder of a province faced with a least figure is closed to the country's land units while the two are at peace:
	/// war cannot be declared on a country with one of them standing in it.
	/// </summary>
	private static void Close(CGameState state, CCountry country, CPreparedFrontHeld held, CProvince province)
	{
		if (held.Least > 0 && province.Controller is { } holder && holder.Value != Revolts.CRebelFactions.Rebels
			&& !CCountryLists.IsEnemy(state, country, holder) && !country.UnitAi.ClosedLands.Contains(holder))
		{
			country.UnitAi.ClosedLands.Add(holder);
		}
	}

	/// <summary>
	/// The faction members beside a province faced with a least figure, where the entry counts their borders: those that fight
	/// no war beside the country open their land to its agents all the same (<see cref="CHostLands"/>).
	/// </summary>
	private static void OpenHosts(CGameState state, CCountry country, CPreparedFrontHeld held, CProvince province)
	{
		if (held.Least <= 0 || !held.Front.FromAllies)
		{
			return;
		}
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind != EProvinceEdgeKind.Impassable && state.Province(edge.To).Controller is { } holder
				&& IsUnplayedAlly(state, country, holder) && IsAtHome(state, country, state.Province(edge.To))
				&& !country.UnitAi.HostLands.Contains(holder)
				&& !CCountryLists.FightingTogether(state, country.Tag, holder))
			{
				country.UnitAi.HostLands.Add(holder);
			}
		}
	}

	/// <summary>The countries the unit's way keeps out of this hour; null for none, and for a fleet or an air unit.</summary>
	public static List<CCountryTag>? ClosedTo(CCountry country, CUnit unit)
	{
		return country.UnitAi.ClosedLands.Count > 0 && CTheatres.IsLand(unit) ? country.UnitAi.ClosedLands : null;
	}

	/// <summary>
	/// The country's land units and the lands closed to them, at the start of its pass: one on its way in from outside is
	/// stood down, and one standing inside that is bound nowhere outside is sent to the nearest province out of it.
	/// </summary>
	public static void LeadOut(CGameState state, CCountry country)
	{
		List<CCountryTag> closed = country.UnitAi.ClosedLands;
		if (closed.Count == 0)
		{
			return;
		}
		bool IsClosed(int id) => state.Province(id).Controller is { } holder && closed.Contains(holder);
		foreach (CUnit unit in country.AllUnits())
		{
			if (!CTheatres.IsLand(unit) || unit.IsRetreating || unit.IsFighting || unit.Location <= 0)
			{
				continue;
			}
			if (!IsClosed(unit.Location))
			{
				if (unit.Path.Exists(IsClosed))
				{
					CAiMoves.StandDown(state, country, unit, "its way led through a country it prepares a front against");
				}
			}
			else if ((!unit.IsMoving || IsClosed(unit.Path[^1])) && NearestOut(state, country, unit, IsClosed) is var outside && outside > 0)
			{
				CAiMoves.Move(state, country, unit, outside, safe: false);
			}
		}
	}

	/// <summary>The province the fewest steps away the unit may go to that is not closed, by the edges' order; nought for none.</summary>
	private static int NearestOut(CGameState state, CCountry country, CUnit unit, Func<int, bool> isClosed)
	{
		var seen = new HashSet<int> { unit.Location };
		var next = new Queue<int>();
		next.Enqueue(unit.Location);
		while (next.Count > 0)
		{
			CProvince here = state.Province(next.Dequeue());
			foreach (CProvinceEdge edge in here.Edges)
			{
				CProvince there = state.Province(edge.To);
				if (there.IsSea || seen.Contains(edge.To) || !CMovementRules.MayStep(state, country, unit, here, there, edge))
				{
					continue;
				}
				if (!isClosed(edge.To))
				{
					return edge.To;
				}
				seen.Add(edge.To);
				next.Enqueue(edge.To);
			}
		}
		return 0;
	}

	/// <summary>
	/// Whether an enemy holds a province the country owns and has a core on, on its capital's continent. Its least figures are
	/// let go while one does: they are filled before anything else, and would hold divisions on a quiet border away from a
	/// landing. Land taken from another country is no home: the last of its allies' troops there are no invasion.
	/// </summary>
	private static bool IsInvaded(CGameState state, CCountry country)
	{
		if (country.ActingCapital <= 0)
		{
			return false;
		}
		foreach (CProvince province in state.Provinces)
		{
			if (province.Owner == country.Tag && province.Controller is { } holder && holder != country.Tag
				&& province.Cores.Contains(country.Tag) && IsAtHome(state, country, province)
				&& CCountryLists.IsEnemy(state, country, holder))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether a province is on the continent of the country's capital; any is where it has none.</summary>
	private static bool IsAtHome(CGameState state, CCountry country, CProvince province)
	{
		return country.ActingCapital <= 0 || province.Continent == state.Province(country.ActingCapital).Continent;
	}

	/// <summary>Whether a front of the country's is beside a prepared province with a least figure: it is lined up whoever holds that.</summary>
	public static bool IsPrepared(CGameState state, CCountry country, CFront front)
	{
		return country.UnitAi.PreparedProvinces.Count > 0 && front.Provinces.Exists(id => FacedBy(state, country, id) is { Least: > 0 });
	}

	/// <summary>
	/// Whether a theatre lines up on another country's front for an entry that counts the allies' borders: the first of the
	/// country's theatres with a front of its own against that entry does, and no other.
	/// </summary>
	public static bool TakesFromAlly(CGameState state, CCountry country, CTheatre theatre, CFront front)
	{
		if (country.UnitAi.PreparedProvinces.Count == 0)
		{
			return false;
		}
		foreach (int id in front.Provinces)
		{
			if (!IsHeldForAlly(state, country, id) || FacedBy(state, country, id) is not { } held)
			{
				continue;
			}
			return ReferenceEquals(TakerOf(state, country, held), theatre);
		}
		return false;
	}

	/// <summary>The first of the country's theatres with a front of its own against an entry; null for none.</summary>
	private static CTheatre? TakerOf(CGameState state, CCountry country, CPreparedFrontHeld held)
	{
		foreach (CTheatre own in country.Strategy.Theatres)
		{
			if (own.Fronts.Exists(mine => mine.Provinces.Exists(beside => state.Province(beside).Controller == country.Tag
				&& ReferenceEquals(FacedBy(state, country, beside), held))))
			{
				return own;
			}
		}
		return null;
	}

	/// <summary>
	/// The allies' areas an entry is lined up in, put among the focus areas of the theatre that takes them and out of any
	/// other's. By the borders they share they are often another theatre's - Hungary's and Romania's that of the Balkans -
	/// which lines up nothing against the entry, and the one that does would have no agent of its own in them.
	/// </summary>
	public static void ShareFocus(CGameState state, CCountry country, CTheatre theatre, List<CSupplyArea> focus, List<CSupplyGroup> groups)
	{
		if (country.UnitAi.PreparedProvinces.Count == 0)
		{
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		var takers = new Dictionary<CPreparedFrontHeld, bool>();
		var areas = new List<CSupplyArea>();
		var taken = new HashSet<CSupplyArea>();
		foreach (int faced in country.UnitAi.PreparedProvinces.Keys)
		{
			foreach (CProvinceEdge edge in state.Province(faced).Edges)
			{
				if (edge.Kind == EProvinceEdgeKind.Impassable || !IsHeldForAlly(state, country, edge.To)
					|| FacedBy(state, country, edge.To) is not { } held || network.AreaOf(edge.To) is not { } area)
				{
					continue;
				}
				if (!takers.TryGetValue(held, out bool takes))
				{
					// With no border of the country's own against it nobody takes it, and the areas stay as they are.
					if (TakerOf(state, country, held) is not { } taker)
					{
						continue;
					}
					takers[held] = takes = ReferenceEquals(taker, theatre);
				}
				if (!areas.Contains(area))
				{
					areas.Add(area);
				}
				if (takes)
				{
					taken.Add(area);
				}
			}
		}
		foreach (CSupplyArea area in areas)
		{
			if (!taken.Contains(area))
			{
				focus.Remove(area);
			}
			else if (!focus.Contains(area) && area.RegionGroup is { } group && groups.Contains(group))
			{
				focus.Add(area);
			}
		}
	}

	/// <summary>Those of the areas an ally holds that a prepared front is lined up in, in their order.</summary>
	public static List<CSupplyArea> AlliedAreas(CGameState state, CCountry country, List<CSupplyArea> areas)
	{
		var allied = new List<CSupplyArea>();
		if (country.UnitAi.PreparedProvinces.Count == 0)
		{
			return allied;
		}
		foreach (CSupplyArea area in areas)
		{
			if (area.Controller != country.Tag && area.Provinces.Exists(id => IsHeldForAlly(state, country, id)))
			{
				allied.Add(area);
			}
		}
		return allied;
	}

	/// <summary>Whether a province is an ally's beside a front the country prepares from its allies' land too.</summary>
	public static bool IsHeldForAlly(CGameState state, CCountry country, int province)
	{
		return country.UnitAi.PreparedProvinces.Count > 0 && IsUnplayedAlly(state, country, state.Province(province).Controller)
			&& IsAtHome(state, country, state.Province(province))
			&& FacedBy(state, country, province) is { Least: > 0, Front.FromAllies: true };
	}

	/// <summary>
	/// Another member of the country's faction, run by the AI and no enemy of it. The agents of the original line up only in
	/// the land of one fighting a war beside them (<see cref="CFrontSearch.Allows"/>): one at peace has its land opened to them
	/// (<see cref="CHostLands"/>).
	/// </summary>
	private static bool IsUnplayedAlly(CGameState state, CCountry country, CCountryTag? holder)
	{
		return holder is { } tag && tag != country.Tag && country.Faction.Length > 0 && !state.Played.Contains(tag)
			&& state.Country(tag)?.Faction == country.Faction && !CCountryLists.IsEnemy(state, country, tag);
	}

	/// <summary>
	/// The entry's part of what an area's fronts call for held to its figures: <paramref name="sum"/>, in thousandths of a
	/// division, for <paramref name="counted"/> of the provinces it is faced over - the same share of its least and its most.
	/// </summary>
	public static long Clamp(CPreparedFrontHeld held, long sum, int counted)
	{
		sum = Math.Max(sum, Share(held.Least, counted, held.Faced));
		return held.Front.MaxDivisions > 0 ? Math.Min(sum, Share(held.Front.MaxDivisions, counted, held.Faced)) : sum;
	}

	/// <summary>That share of a figure for the whole entry, in thousandths of a division.</summary>
	public static long Share(int divisions, int counted, int of)
	{
		return divisions * 1000L * Math.Min(counted, of) / Math.Max(1, of);
	}

	/// <summary>Whether a theatre lines up against a prepared province whose entry has a least figure.</summary>
	public static bool HasLeast(CCountry country, CAgent agent) => Any(country, agent, held => held.Least > 0);

	/// <summary>Whether a theatre lines up against a prepared province whose entry has a most.</summary>
	public static bool HasMost(CCountry country, CAgent agent) => Any(country, agent, held => held.Front.MaxDivisions > 0);

	/// <summary>
	/// The least divisions each of the line's positions is to have: its entry's least figure over the country's provinces
	/// that border it, the remainder to the first of them. Empty where there is none.
	/// </summary>
	public static Dictionary<int, int> LeastAt(CGameState state, CCountry country, List<CPosition> positions)
	{
		var least = new Dictionary<int, int>();
		if (country.UnitAi.PreparedProvinces.Count == 0)
		{
			return least;
		}
		var seen = new Dictionary<CPreparedFrontHeld, int>();
		foreach (CPosition position in positions)
		{
			if (FacedBy(state, country, position.Province) is not { Least: > 0 } held)
			{
				continue;
			}
			int before = seen.GetValueOrDefault(held);
			seen[held] = before + 1;
			least[position.Province] = held.Least / held.Facing
				+ (before < held.Least % held.Facing ? 1 : 0);
		}
		return least;
	}

	/// <summary>
	/// Whether only the country's own divisions fill its places in a province: one beside an entry that counts the allies'
	/// borders and not their divisions. Null where no entry says so, and an ally's count as on any other front.
	/// </summary>
	public static Predicate<int>? OwnAlone(CGameState state, CCountry country)
	{
		foreach (CPreparedFrontHeld held in country.UnitAi.PreparedProvinces.Values)
		{
			if (held.Front is { FromAllies: true, CountAllies: false })
			{
				return province => FacedBy(state, country, province) is { Front: { FromAllies: true, CountAllies: false } };
			}
		}
		return null;
	}

	/// <summary>
	/// The garrisons of an agent's <paramref name="divisions"/> that leave its line the least of its positions, but no fewer
	/// than have a garrison brigade; as many as they were where no position has a least.
	/// </summary>
	public static int MostGarrisons(int garrisons, int divisions, int brigaded, Dictionary<int, int> least)
	{
		if (least.Count == 0)
		{
			return garrisons;
		}
		int line = 0;
		foreach (int here in least.Values)
		{
			line += here;
		}
		return Math.Min(garrisons, Math.Max(divisions - line, brigaded));
	}

	/// <summary>The entry a province of the country's borders, the first by its edges; null for none.</summary>
	private static CPreparedFrontHeld? FacedBy(CGameState state, CCountry country, int province)
	{
		foreach (CProvinceEdge edge in state.Province(province).Edges)
		{
			if (edge.Kind != EProvinceEdgeKind.Impassable
				&& country.UnitAi.PreparedProvinces.TryGetValue(edge.To, out CPreparedFrontHeld? held))
			{
				return held;
			}
		}
		return null;
	}

	private static bool Any(CCountry country, CAgent agent, Predicate<CPreparedFrontHeld> which)
	{
		Dictionary<int, CPreparedFrontHeld> prepared = country.UnitAi.PreparedProvinces;
		return prepared.Count > 0
			&& agent.FrontProvinces.Exists(id => prepared.TryGetValue(id, out CPreparedFrontHeld? held) && which(held));
	}

	/// <summary>The provinces an entry names, and then those the countries it names hold, each once.</summary>
	private static List<int> Across(CGameState state, CPreparedFront front)
	{
		if (front.Holders.Count == 0)
		{
			return front.Provinces;
		}
		var across = new List<int>(front.Provinces);
		var named = new HashSet<int>(front.Provinces);
		foreach (CProvince province in state.Provinces)
		{
			if (province.Controller is { } holder && front.Holders.Contains(holder) && named.Add(province.Id))
			{
				across.Add(province.Id);
			}
		}
		return across;
	}

	/// <summary>The entry's provinces, and every country that holds one beside them.</summary>
	private static (List<int> Across, HashSet<CCountryTag> Beside) Borders(CGameState state, CPreparedFront front)
	{
		List<int> across = Across(state, front);
		var beside = new HashSet<CCountryTag>();
		foreach (int id in across)
		{
			foreach (CProvinceEdge edge in state.Province(id).Edges)
			{
				if (edge.Kind != EProvinceEdgeKind.Impassable && state.Province(edge.To).Controller is { } holder)
				{
					beside.Add(holder);
				}
			}
		}
		return (across, beside);
	}

	/// <summary>
	/// The entry's provinces no friend holds that border the country's own land, or with <c>from_allies</c> an ally's, and
	/// those beside them.
	/// </summary>
	private static List<int> Faced(CGameState state, CCountry country, CPreparedFront front, List<int> across,
		Dictionary<int, CPreparedFrontHeld> taken, HashSet<int> facing)
	{
		var faced = new List<int>();
		foreach (int id in across)
		{
			CProvince province = state.Province(id);
			if (province.Controller is not { } holder || holder == country.Tag || taken.ContainsKey(id))
			{
				continue;
			}
			bool beside = false;
			foreach (CProvinceEdge edge in province.Edges)
			{
				if (edge.Kind != EProvinceEdgeKind.Impassable && state.Province(edge.To).Controller is { } ours
					&& (ours == country.Tag || (front.FromAllies && IsUnplayedAlly(state, country, ours)
						&& IsAtHome(state, country, state.Province(edge.To)))))
				{
					if (!beside && !CAgentArea.IsHostile(state, country, holder))
					{
						break;
					}
					beside = true;
					facing.Add(edge.To);
				}
			}
			if (beside)
			{
				faced.Add(id);
			}
		}
		return faced;
	}
}
