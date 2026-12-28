using System.Collections.Generic;
using OpenHOI3.Sim.Agents.Journal;
using OpenHOI3.Sim.Ai;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An agent's committed divisions split into garrisons of its hold provinces and a line: the garrison-brigade
/// divisions marked, the garrison targets taken off the hold list, the two counts by the front and the enemy on it,
/// and the garrisons matched to their targets block of land by block of land. The original's
/// <c>CAIUnit_SplitGarrisonAndLine</c>. See <c>docs/mechanics/moving.md</c>, section 7.2.
/// </summary>
public static class CLandSplit
{
	private const long Whole = 1000;

	private const long TargetScore = 20 * Whole;

	private const long StrongScore = 50 * Whole;

	private const int SmallVictory = 10;

	private const int PerPosition = 10;

	private const int SmallFrontAreas = 7;

	/// <summary>
	/// The split, and the garrisons in the order the original's vector of them has them: those with a garrison brigade and
	/// those still marked, in the committed order, less any dropped, and then each new pick as it is made
	/// (FINDINGS-liveread.md, section 35). The garrison fill goes through them in that order, a tie to the earlier.
	/// </summary>
	public static (int Garrisons, int Line, List<int> Targets, List<CUnit> Ordered) Split(CGameState state, CCountry country, CAgent agent)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		bool airTransports = agent.AirTransports.Count > 0;
		int brigaded = 0;
		var ordered = new List<CUnit>();
		// The AI debugger's journal, where it is kept for this country (docs/aidebug.md, section 5).
		CAiJournal? journal = CAiJournal.Of(state, country);
		int headquarters = agent.Unit?.Id ?? 0;
		foreach (CUnit unit in agent.CommittedAtFirst)
		{
			if (unit.SubUnits.Exists(brigade => brigade.Type.Named == ENamedType.GarrisonBrigade))
			{
				unit.IsGarrison = true;
				brigaded++;
				ordered.Add(unit);
				journal?.Write(new CJournalGarrison(state.TotalHours, headquarters, unit.Id, EJournalGarrison.Brigaded));
			}
			// An enhanced game's fix garrisons_by_sea: a garrison on its way by sea keeps its mark where it waits in a friend's
			// port or sails, which is no land of the country's - the mark tells the sealift it is the split's.
			else if (unit.IsGarrison && !CGarrisonsBySea.IsShipped(state, network.AreaOfDelegate, unit)
				&& (state.Province(unit.Location).Controller != country.Tag
					|| (CArmyRole.Of(unit) == CArmyRole.Airborne && airTransports)))
			{
				unit.IsGarrison = false;
				journal?.Write(new CJournalGarrison(state.TotalHours, headquarters, unit.Id, EJournalGarrison.Unmarked));
			}
			else if (unit.IsGarrison)
			{
				ordered.Add(unit);
				journal?.Write(new CJournalGarrison(state.TotalHours, headquarters, unit.Id, EJournalGarrison.Kept));
			}
		}
		var targets = new List<int>();
		// Each target's record score beside it, which the drop asks (FINDINGS-liveread.md, section 70).
		var targetScores = new List<long>();
		// The records taken, by their place on the hold list: the top-up skips a record already taken and not a province
		// already listed, so a province the list names twice may be two targets (FINDINGS-liveread.md, section 36).
		var taken = new HashSet<int>();
		int strong = 0;
		for (int at = 0; at < agent.HoldProvinces.Count; at++)
		{
			CHoldProvince hold = agent.HoldProvinces[at];
			CProvince province = state.Province(hold.Province);
			if (hold.Score < TargetScore || province.Controller != country.Tag)
			{
				continue;
			}
			if (agent.Area.Contains(hold.Province) && province.Points < SmallVictory && network.DepotOf(hold.Province) != hold.Province)
			{
				continue;
			}
			Insert(targets, targetScores, agent, hold);
			taken.Add(at);
			if (hold.Score >= StrongScore)
			{
				strong++;
			}
		}
		int n = agent.CommittedAtFirst.Count;
		int positions = agent.LinePositions.Count;
		int garrisons;
		int line;
		// The front and the enemies as the split counted them, for the journal.
		int frontCounted = 0;
		int enemiesCounted = 0;
		if (positions == 0)
		{
			garrisons = n;
			line = 0;
		}
		else if (agent.HoldProvinces.Count == 0)
		{
			line = n - brigaded;
			garrisons = n - line;
		}
		else
		{
			int front = agent.FrontProvinces.Count;
			Enemies(state, country, agent, network, out int enemies, out int areaSum);
			if (agent.FrontierAtWar)
			{
				front *= 2;
				front = System.Math.Max(front, areaSum < SmallFrontAreas ? 2 * enemies : enemies);
				if (front <= enemies / 3 && strong > 1)
				{
					strong = 1;
				}
				enemies *= 2;
			}
			if (state.AiTrace is { } splitTrace && splitTrace.Country == country.Tag)
			{
				splitTrace.Write($"  split: front list {agent.FrontProvinces.Count}, front {front}, enemies {enemies}, area sum {areaSum}, strong {strong}, targets {targets.Count}, brigaded {brigaded}, holds {agent.HoldProvinces.Count}");
			}
			frontCounted = front;
			enemiesCounted = enemies;
			int want = System.Math.Min(System.Math.Max(enemies, front), PerPosition * positions);
			garrisons = System.Math.Min(System.Math.Min(agent.HoldProvinces.Count, n), n - want);
			int floor = System.Math.Min(System.Math.Max(targets.Count, brigaded), n);
			if (garrisons < floor)
			{
				garrisons = System.Math.Min(floor, n - front);
			}
			garrisons = System.Math.Max(garrisons, strong);
			// A mod's prepared front keeps its least in the line, all but the garrison brigades (moving.md, section 11.8).
			garrisons = CPreparedFronts.MostGarrisons(garrisons, n, brigaded, CPreparedFronts.LeastAt(state, country, agent.LinePositions));
			line = n - garrisons;
			if (line > PerPosition * positions)
			{
				garrisons += line - PerPosition * positions;
				line = PerPosition * positions;
			}
		}
		garrisons = System.Math.Max(garrisons, 0);
		line = System.Math.Max(line, 0);
		for (int at = 0; at < agent.HoldProvinces.Count; at++)
		{
			if (targets.Count >= garrisons)
			{
				break;
			}
			if (!taken.Contains(at))
			{
				Insert(targets, targetScores, agent, agent.HoldProvinces[at]);
			}
		}
		journal?.Write(new CJournalSplit(state.TotalHours, headquarters, n, positions, frontCounted, enemiesCounted, strong, brigaded,
			garrisons, line, new List<int>(targets)));
		Match(state, country, agent, network, targets, targetScores, garrisons, ordered, journal, headquarters);
		return (garrisons, line, targets, ordered);
	}

	/// <summary>The target put in its place by score, the higher first and after any of its own score, wherever it was found.</summary>
	private static void Insert(List<int> targets, List<long> scores, CAgent agent, CHoldProvince hold)
	{
		int at = targets.Count;
		while (at > 0 && hold.Score > agent.HoldProvinces.Find(other => other.Province == targets[at - 1])!.Score)
		{
			at--;
		}
		targets.Insert(at, hold.Province);
		scores.Insert(at, hold.Score);
	}

	/// <summary>The non-friendly land units on the front list whose holders are front-worthy, and their areas' provinces.</summary>
	private static void Enemies(CGameState state, CCountry country, CAgent agent, CSupplyNetwork network, out int enemies,
		out int areaSum)
	{
		enemies = 0;
		areaSum = 0;
		foreach (int id in agent.FrontProvinces)
		{
			CProvince province = state.Province(id);
			if (province.Controller is not { } holder || !CFrontWorthy.Is(state, country, holder))
			{
				continue;
			}
			// Its area's size for every such province, the same area again if it comes again (the original's list of areas goes unread).
			if (network.AreaOf(id) is { } area)
			{
				areaSum += area.Provinces.Count;
			}
			int here = 0;
			foreach (CUnit unit in state.Positions.Of(id))
			{
				// Not a friend by CCountry::IsFriend, military access counting (FINDINGS-liveread.md, section 38).
				if (CTheatres.IsLand(unit) && !CCountryLists.IsFriend(state, country, unit.Owner, withAccess: true))
				{
					here++;
				}
			}
			enemies += here;
		}
	}

	/// <summary>Each block of land's garrisons matched to its targets: the worst dropped, the best of the rest marked.</summary>
	private static void Match(CGameState state, CCountry country, CAgent agent, CSupplyNetwork network, List<int> targets,
		List<long> targetScores, int garrisons, List<CUnit> ordered, CAiJournal? journal, int headquarters)
	{
		// An enhanced game's fix garrisons_by_sea: a garrison on its way by sea counts in the block it is shipped to alone, and
		// a block still short once its own ground is spent takes from another by sea (docs/mechanics/moving.md, section 7.2).
		bool bySea = state.Rules.Chooses(Rules.EChoice.GarrisonsBySea);
		var wanted = new Dictionary<CSupplyGroup, int>();
		// Each block's first target's area, the best scored, where a garrison shipped to the block is sent (the fix).
		var firstArea = new Dictionary<CSupplyGroup, CSupplyArea>();
		foreach (int id in targets.GetRange(0, System.Math.Min(garrisons, targets.Count)))
		{
			if (network.AreaOf(id) is { RegionGroup: { } group } area)
			{
				wanted[group] = wanted.GetValueOrDefault(group) + 1;
				firstArea.TryAdd(group, area);
			}
		}
		// The fix: the garrisons beyond the targets, which the largest area's block wants, are not brought to it by sea
		// unless it is the country's home (CGarrisonsBySea.BringsTheRestBySea) - the block they are held back from, and
		// how many.
		CSupplyGroup? heldBackFrom = null;
		int heldBack = 0;
		if (targets.Count < garrisons && CAgents.TheatreOf(state, country, agent) is { } theatre
			&& CTheatreProvinces.LargestArea(theatre) is { RegionGroup: { } largest } largestArea)
		{
			wanted[largest] = wanted.GetValueOrDefault(largest) + garrisons - targets.Count;
			firstArea.TryAdd(largest, largestArea);
			if (bySea && !CGarrisonsBySea.BringsTheRestBySea(country, theatre, network.AreaOfDelegate, largest))
			{
				heldBackFrom = largest;
				heldBack = garrisons - targets.Count;
			}
		}
		// What each block wants by sea: its count, less the rest where that is held back.
		var wantedBySea = new Dictionary<CSupplyGroup, int>();
		// The blocks in the order their groups were made, standing in for the original's map ordered by the groups' addresses
		// (FINDINGS-liveread.md, section 130).
		var blocks = new List<CSupplyGroup>(wanted.Keys);
		blocks.Sort((a, b) => a.Order.CompareTo(b.Order));
		var shortBlocks = new List<(CSupplyGroup Group, List<CUnit> There)>();
		// Every block's garrisons once its own drops and marks are done, for the fix to take a block's surplus from.
		var everyBlock = new List<(CSupplyGroup Group, List<CUnit> There)>();
		// The fix: the divisions on their way by sea that the commitment left out - aboard, or waiting for a transport - by
		// the block each is bound for, so that a block does not take more for those already coming. Told by their targets
		// alone, which a save keeps: nothing is remembered of which were shipped.
		HashSet<CUnit>? committed = bySea ? new HashSet<CUnit>(agent.CommittedAtFirst) : null;
		Dictionary<CSupplyGroup, List<CUnit>> coming = committed is not null
			? CGarrisonsBySea.Coming(agent, network.AreaOfDelegate, committed)
			: new Dictionary<CSupplyGroup, List<CUnit>>();
		// The fix: the marked garrisons under the agent's headquarters that this count leaves out and that are their
		// block's still - the invasion planner's for a day, one it has let go that the agent's lists do not hold yet, one
		// waiting for a transport on its own ground. None is shipped in for one of those (CGarrisonsBySea.Away).
		Dictionary<CSupplyGroup, int> away = committed is not null
			? CGarrisonsBySea.Away(agent, network.AreaOfDelegate, committed)
			: new Dictionary<CSupplyGroup, int>();
		foreach (CSupplyGroup group in blocks)
		{
			int count = wanted[group];
			int countBySea = ReferenceEquals(group, heldBackFrom) ? count - heldBack : count;
			int awayHere = away.GetValueOrDefault(group);
			wantedBySea[group] = countBySea - awayHere;
			List<CUnit>? onTheirWay = coming.GetValueOrDefault(group);
			int arriving = onTheirWay?.Count ?? 0;
			var there = new List<CUnit>();
			// Over the garrisons as the vector has them: standing in the block, or else heading there by where it moves
			// (FINDINGS-moving.md, section A.3; FINDINGS-liveread.md, section 130).
			foreach (CUnit unit in ordered)
			{
				if (CountsIn(network, unit, group, bySea))
				{
					there.Add(unit);
				}
			}
			if (state.AiTrace is { } trace && trace.Country == country.Tag)
			{
				trace.Write($"  block of {targets.Find(id => ReferenceEquals(network.AreaOf(id)?.RegionGroup, group))}: wants {count}, " +
					$"has {there.Count}" + (arriving > 0 ? $", {arriving} more coming by sea" : "")
					+ (countBySea < count ? $", {count - countBySea} of them the rest, not brought by sea" : "")
					+ (awayHere > 0 ? $", {awayHere} of its own out of the count for now" : ""));
			}
			while (there.Count > count && Worst(there, targets, targetScores, bySea) is { } dropped)
			{
				// Out of both by the original's swap with the last, which leaves the rest out of order: the next drop's first of
				// equals and the order the garrisons are sent in hang on it (FINDINGS-liveread.md, section 71).
				dropped.IsGarrison = false;
				CStdVector.SwapRemove(there, dropped);
				CStdVector.SwapRemove(ordered, dropped);
				journal?.Write(new CJournalGarrison(state.TotalHours, headquarters, dropped.Id, EJournalGarrison.Dropped));
			}
			// The fix: in a block whose rest is not brought by sea, one that is the block's only by being shipped to it is
			// marked after those of its own ground and within what the block wants by sea - so a division a save of an
			// earlier build holds bound for a block that only its rest could want is left unmarked, for the sealift to
			// release. Any other block marks the two kinds together, the best first.
			bool restHeldBack = countBySea < count;
			while (there.Count + arriving < count
				&& Best(state, country, agent, unit => OfBlock(network, unit, group, bySea)
					&& (!restHeldBack || CGarrisonsBySea.SeaGroup(network.AreaOfDelegate, unit) is null)) is { } marked)
			{
				marked.IsGarrison = true;
				there.Add(marked);
				ordered.Add(marked);
				journal?.Write(new CJournalGarrison(state.TotalHours, headquarters, marked.Id, EJournalGarrison.Marked));
			}
			while (restHeldBack && there.Count + arriving < countBySea
				&& Best(state, country, agent, unit => OfBlock(network, unit, group, bySea)
					&& CGarrisonsBySea.SeaGroup(network.AreaOfDelegate, unit) is not null) is { } shipped)
			{
				shipped.IsGarrison = true;
				there.Add(shipped);
				ordered.Add(shipped);
				journal?.Write(new CJournalGarrison(state.TotalHours, headquarters, shipped.Id, EJournalGarrison.Marked));
			}
			// The fix: those coming are the block's garrisons while it has room for them beside its own, and are marked so - the
			// mark is what keeps the sealift from releasing one or letting it go at sea (CGarrisonsBySea.IsShipped), and a load
			// loses every mark. One already marked keeps its mark, room or none: a block's count moves by one as a garrison
			// boards and leaves the commitment, and taking the mark off for that would call a sailing back and send it again.
			// The room is of what the block wants by sea: one bound for a block that only its rest could want, as a save of
			// an earlier build holds them, is not marked, and the sealift releases it as surplus.
			if (onTheirWay is not null)
			{
				int room = countBySea - there.Count;
				foreach (CUnit unit in onTheirWay)
				{
					if (room-- > 0)
					{
						unit.IsGarrison = true;
					}
				}
			}
			if (there.Count + arriving + awayHere < countBySea)
			{
				shortBlocks.Add((group, there));
			}
			everyBlock.Add((group, there));
		}
		if (bySea && shortBlocks.Count > 0 && CSealift.SumCapacity(country) >= 1)
		{
			BySea(state, country, agent, network, shortBlocks, everyBlock, wanted, wantedBySea, coming, firstArea, targets,
				targetScores, ordered, journal, headquarters);
		}
	}

	/// <summary>
	/// The fix <c>garrisons_by_sea</c>: each block still short, in the blocks' order, takes the best division standing in
	/// another block that is no garrison, is not already shipped elsewhere and may be shipped to the block's first target's
	/// area, marks it, and gives it that area's sealift target - a port near the objectives, or a landing province - for the
	/// sealift to carry it there. After every block's own drops, so a block's surplus dropped later in the order is there to
	/// be taken. With none of those left, it takes a block's surplus garrisons that the drop never lets go - those with a
	/// garrison brigade, a block with more of them than it wants - the least by the drop's own score first. It keeps its
	/// mark as it comes ashore (CSealiftArrival.OnUnloaded), and the sealift fills no area with a marked garrison, so it is
	/// not shipped back the hour it lands.
	/// </summary>
	private static void BySea(CGameState state, CCountry country, CAgent agent, CSupplyNetwork network,
		List<(CSupplyGroup Group, List<CUnit> There)> shortBlocks, List<(CSupplyGroup Group, List<CUnit> There)> everyBlock,
		Dictionary<CSupplyGroup, int> wanted, Dictionary<CSupplyGroup, int> wantedBySea, Dictionary<CSupplyGroup, List<CUnit>> coming,
		Dictionary<CSupplyGroup, CSupplyArea> firstArea, List<int> targets, List<long> targetScores, List<CUnit> ordered,
		CAiJournal? journal, int headquarters)
	{
		foreach ((CSupplyGroup group, List<CUnit> there) in shortBlocks)
		{
			if (!firstArea.TryGetValue(group, out CSupplyArea? area))
			{
				continue;
			}
			int target = CSealift.TargetFor(state, country, agent, area);
			if (target <= 0)
			{
				continue;
			}
			int arriving = coming.GetValueOrDefault(group)?.Count ?? 0;
			while (there.Count + arriving < wantedBySea[group]
				&& Best(state, country, agent, unit => CGarrisonsBySea.SeaGroup(network.AreaOfDelegate, unit) is null
					&& !OfBlock(network, unit, group, bySea: true) && CSealift.MayShip(state, country, agent, network, unit, area)) is { } marked)
			{
				marked.IsGarrison = true;
				there.Add(marked);
				ordered.Add(marked);
				CSealift.SetTarget(state, country, marked, target, "a garrison by sea");
				journal?.Write(new CJournalGarrison(state.TotalHours, headquarters, marked.Id, EJournalGarrison.MarkedBySea));
			}
			while (there.Count + arriving < wantedBySea[group]
				&& Surplus(state, country, agent, network, everyBlock, wanted, area, targets, targetScores) is { } surplus)
			{
				surplus.From.Remove(surplus.Unit);
				there.Add(surplus.Unit);
				CSealift.SetTarget(state, country, surplus.Unit, target, "a garrison by sea, from a block with more");
				journal?.Write(new CJournalGarrison(state.TotalHours, headquarters, surplus.Unit.Id, EJournalGarrison.MarkedBySea));
			}
		}
	}

	/// <summary>
	/// The fix <c>garrisons_by_sea</c>: of the garrisons of every block holding more than it wants, the one with the least
	/// score by the drop's rule - the last garrison target's where it stands or is bound, 1 on none, more with militia or
	/// police - that may be shipped to the area; a garrison brigade counting as it does for no drop. Nothing where none is.
	/// </summary>
	private static (CUnit Unit, List<CUnit> From)? Surplus(CGameState state, CCountry country, CAgent agent, CSupplyNetwork network,
		List<(CSupplyGroup Group, List<CUnit> There)> everyBlock, Dictionary<CSupplyGroup, int> wanted, CSupplyArea area,
		List<int> targets, List<long> targetScores)
	{
		(CUnit Unit, List<CUnit> From)? least = null;
		long leastScore = long.MaxValue;
		foreach ((CSupplyGroup group, List<CUnit> there) in everyBlock)
		{
			if (there.Count <= wanted[group])
			{
				continue;
			}
			foreach (CUnit unit in there)
			{
				if (CGarrisonsBySea.SeaGroup(network.AreaOfDelegate, unit) is not null
					|| !CSealift.MayShip(state, country, agent, network, unit, area))
				{
					continue;
				}
				long score = DropScore(unit, targets, targetScores);
				if (score < leastScore)
				{
					leastScore = score;
					least = (unit, there);
				}
			}
		}
		return least;
	}

	/// <summary>
	/// Whether a garrison counts in the block: standing in it, or else heading there by where it moves - counted in both - or,
	/// with the fix <c>garrisons_by_sea</c>, in the block it is shipped to alone.
	/// </summary>
	private static bool CountsIn(CSupplyNetwork network, CUnit unit, CSupplyGroup group, bool bySea)
	{
		if (bySea && CGarrisonsBySea.SeaGroup(network.AreaOfDelegate, unit) is { } shippedTo)
		{
			return ReferenceEquals(shippedTo, group);
		}
		int heading = CAgentUnits.MovementDestination(unit);
		return ReferenceEquals(network.AreaOf(unit.Location)?.RegionGroup, group)
			|| (heading > 0 && ReferenceEquals(network.AreaOf(heading)?.RegionGroup, group));
	}

	/// <summary>
	/// Whether a division may be marked for the block from its own ground: standing in it or bound there
	/// (FINDINGS-liveread.md, section 21) - or, with the fix <c>garrisons_by_sea</c>, shipped there alone.
	/// </summary>
	private static bool OfBlock(CSupplyNetwork network, CUnit unit, CSupplyGroup group, bool bySea)
	{
		if (bySea && CGarrisonsBySea.SeaGroup(network.AreaOfDelegate, unit) is { } shippedTo)
		{
			return ReferenceEquals(shippedTo, group);
		}
		int bound = CAgentUnits.Destination(unit);
		return ReferenceEquals(network.AreaOf(unit.Location)?.RegionGroup, group)
			|| (bound > 0 && ReferenceEquals(network.AreaOf(bound)?.RegionGroup, group));
	}

	/// <summary>
	/// The garrison to drop: the least by the score of the last garrison target where it stands or is bound, 1 where it is
	/// on none, +1000 with militia and +500 with police, a garrison brigade never; the first of equals, from 10,000,000
	/// (FINDINGS-liveread.md, section 70). With the fix <c>garrisons_by_sea</c>, never one aboard a transport either: a
	/// ship is not called back, and it lands as its block's garrison.
	/// </summary>
	private static CUnit? Worst(List<CUnit> there, List<int> targets, List<long> targetScores, bool bySea)
	{
		CUnit? worst = null;
		long least = 10_000_000 * Whole;
		foreach (CUnit unit in there)
		{
			if (unit.SubUnits.Exists(brigade => brigade.Type.Named == ENamedType.GarrisonBrigade)
				|| (bySea && unit.Transport is not null))
			{
				continue;
			}
			long score = DropScore(unit, targets, targetScores);
			if (score < least)
			{
				least = score;
				worst = unit;
			}
		}
		return worst;
	}

	/// <summary>
	/// A garrison's score for the drop: that of the last garrison target where it stands or is bound, 1 where it is on none,
	/// +1000 with militia and +500 with police (FINDINGS-liveread.md, section 70).
	/// </summary>
	private static long DropScore(CUnit unit, List<int> targets, List<long> targetScores)
	{
		int place = CAgentUnits.DestinationOrPlace(unit);
		long score = Whole;
		for (int at = 0; at < targets.Count; at++)
		{
			if (targets[at] == place)
			{
				score = targetScores[at];
			}
		}
		if (unit.SubUnits.Exists(brigade => brigade.Type.Named == ENamedType.MilitiaBrigade))
		{
			score += 1000 * Whole;
		}
		if (unit.SubUnits.Exists(brigade => brigade.Type.Named == ENamedType.PoliceBrigade))
		{
			score += 500 * Whole;
		}
		return score;
	}

	/// <summary>The best of the committed divisions not yet garrisons that <paramref name="eligible"/> lets be marked.</summary>
	private static CUnit? Best(CGameState state, CCountry country, CAgent agent, System.Func<CUnit, bool> eligible)
	{
		// The agent's own frontier, not the country's wars: an agent far from the fighting does take armour for a garrison.
		bool atWar = agent.FrontierAtWar;
		bool airTransports = agent.AirTransports.Count > 0;
		CUnit? best = null;
		float bestScore = float.MinValue;
		foreach (CUnit unit in agent.CommittedAtFirst)
		{
			if (unit.IsGarrison || !eligible(unit) || FacesPreparedWar(state, country, unit)
				|| CUnitMayLeave.LeavesOpen(state, country, unit, null))
			{
				continue;
			}
			bool mobile = false;
			bool airborne = false;
			foreach (CSubUnit brigade in unit.SubUnits)
			{
				mobile |= brigade.Type.Named is ENamedType.ArmorBrigade or ENamedType.LightArmorBrigade
					or ENamedType.HeavyArmorBrigade or ENamedType.MechanizedBrigade;
				airborne |= brigade.Type.Named == ENamedType.ParatrooperBrigade;
			}
			if ((atWar && mobile) || (airborne && airTransports))
			{
				continue;
			}
			// Its mean strength share, which the original asks here and not its organisation (FINDINGS-liveread.md, section 34).
			// In the original's own precision, single and double as its listing has them, so that a near tie falls its way
			// (section 35).
			CUnitShares.Of(state, unit, out long strength, out _);
			float pre = (float)((double)CUnitRatings.GarrisonExact(state, unit) * 10.0 + (float)(MeanDistanceExact(state, agent, unit) / 5.0));
			if (CTheatreFigures.IsFrontProvince(state, state.Province(unit.Location), false))
			{
				pre = (float)(pre * 0.75);
			}
			float score = (float)((1.5 - (float)((float)strength / 1000.0)) * pre);
			if (score > bestScore)
			{
				bestScore = score;
				best = unit;
			}
		}
		return best;
	}

	private static bool FacesPreparedWar(CGameState state, CCountry country, CUnit unit)
	{
		foreach (CProvinceEdge edge in state.Province(CAgentUnits.DestinationOrPlace(unit)).Edges)
		{
			if (state.Province(edge.To).Controller is { } holder && holder != country.Tag
				&& CWarTargets.IsPreparingWarWith(state, country, holder))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// The unit's mean distance to the provinces of the area of operations, and ten, in the original's precision: each
	/// distance added in double and kept a single, the mean a single and the ten added only where the area has provinces.
	/// </summary>
	private static float MeanDistanceExact(CGameState state, CAgent agent, CUnit unit)
	{
		if (agent.Area.Count == 0 || unit.Location <= 0)
		{
			return 0;
		}
		float sum = 0;
		CProvince here = state.Province(unit.Location);
		foreach (int id in agent.Area)
		{
			sum = (float)((double)CMapDistance.Between(here, state.Province(id), state.MapWidth) + sum);
		}
		float mean = (float)((double)sum / agent.Area.Count);
		return (float)(mean + 10.0);
	}

	/// <summary>The unit's mean distance to the provinces of the area of operations.</summary>
	public static long MeanDistance(CGameState state, CAgent agent, CUnit unit)
	{
		if (agent.Area.Count == 0 || unit.Location <= 0)
		{
			return 0;
		}
		long sum = 0;
		CProvince here = state.Province(unit.Location);
		foreach (int id in agent.Area)
		{
			sum += CMapDistance.Between(here, state.Province(id), state.MapWidth);
		}
		return sum / agent.Area.Count;
	}
}
