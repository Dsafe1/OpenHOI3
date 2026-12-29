using System.Collections.Generic;
using OpenHOI3.Sim.Agents.Journal;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An agent's line shared over its area's positions by their scores, at most a stack a position, and its committed
/// divisions sent to the positions that want them: each division to the best position with room, then each position
/// still short pulling the nearest from a fuller one, or a fit reserve. The original's <c>CAIUnit_FillLinePositions</c>,
/// <c>CAIUnit_GetPositionCap</c> and <c>CAIUnit_SendReservesToPosition</c>. See <c>docs/mechanics/moving.md</c>, section
/// 7.3.
/// </summary>
public static class CLineFill
{
	private const long Whole = 1000;

	private const int ShutOut = -1000;

	private const int MostFort = 6;

	private const int SmallEnemyArea = 6;

	private const int SmallFrontArea = 3;

	private const int FewEnemies = 5;

	private const long Carry = 100;

	private const long SupplyCut = 3500;

	private const long Cheaper = 660;

	private const long ReserveStrength = 750;

	private const long ReserveOrganisation = 900;

	private const long ReserveReach = 80;

	/// <summary>The choice front_sectors: a kilometre away from a division's sector is worth this many on the march.</summary>
	private const long HomeWeight = 2;

	/// <summary>Where the search for the best position starts: nothing is at or above it.</summary>
	private const float StartKey = 1_000_000f;

	public static bool Fill(CGameState state, CCountry country, CAgent agent, int line, int budget)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		var byProvince = new Dictionary<int, CPosition>();
		var small = SmallFronts(state, country, agent, network);
		long carry = 0;
		bool any = false;
		int stack = CPositionCap.Stack(state);
		foreach (CPosition position in agent.LinePositions)
		{
			byProvince[position.Province] = position;
			CProvince province = state.Province(position.Province);
			if (!CApproaches.IsFriendly(state, country, province.Controller))
			{
				continue;
			}
			position.Have = 0;
			position.Standing = 0;
			if (OnlySmallFront(state, agent, province, small))
			{
				position.Want = ShutOut;
				continue;
			}
			position.Cap = CPositionCap.Of(state, country, agent, province, stack);
			// No more than a mod's quiet front lets the country line up there (moving.md, section 11.7).
			int limit = CQuietFronts.LimitAt(state, country, province);
			position.IsLimited = limit < position.Cap;
			position.Cap = System.Math.Min(position.Cap, limit);
			if (position.Score < Whole && agent.PositionSum >= Whole || agent.PositionSum <= 0)
			{
				position.Want = 0;
				continue;
			}
			long exact = line * position.Score;
			long want = exact / agent.PositionSum;
			carry += (exact - want * agent.PositionSum) * Whole / agent.PositionSum;
			if (want > position.Cap)
			{
				carry += (want - position.Cap) * Whole;
				want = position.Cap;
			}
			position.Want = (int)want;
			any |= want > 0;
		}
		CPositionCount.Count(state, country, agent.Committed, agent.LinePositions.ConvertAll(position => position.Province),
			province => byProvince[province].Have++, province => byProvince[province].Standing++, divisionsOnly: true, withAllies: agent,
			ownAlone: CPreparedFronts.OwnAlone(state, country));
		// An enhanced game's fix sealift_line_need: a division on its way by sea to an area counts at the first of its positions,
		// in their order, short of its want - else the first that wants any and is under its cap - so that the line does not
		// send more for the one already coming; and those it counted are kept, for the sealift not to release them as surplus.
		// Sent only to a position short of its want but kept to the cap, so that a want scored a little lower the next day
		// does not undo a sailing. Every one of the agent's, since one paired with a transport is reserved for it and not
		// committed (docs/mechanics/moving.md, 7.3).
		// One not yet aboard is given the area's sealift target as it stands now, where its own is another - one given before
		// the area's port changed, say - so that all bound for an area share the plan's one embark and debark.
		// Not one bound for the theatre's largest area, which the line ships nobody to: divisions waiting overseas for a ship
		// home would stand on paper at its best position, and nobody be sent there on foot.
		agent.LineShipped.Clear();
		if (state.Rules.Chooses(Rules.EChoice.SealiftLineNeed))
		{
			CSupplyArea? largest = CAgents.TheatreOf(state, country, agent) is { } theatre ? CTheatreProvinces.LargestArea(theatre) : null;
			var areaTargets = new Dictionary<CSupplyArea, int>();
			foreach (CUnit unit in agent.Land)
			{
				if (unit.Kind != EUnitKind.Division || unit.IsRemoved || unit.SealiftTarget <= 0
					|| network.AreaOf(unit.SealiftTarget) is not { } bound || !CountsWhileShipped(network.AreaOf(unit.Location), bound, largest))
				{
					continue;
				}
				CPosition? at = null;
				foreach (CPosition position in agent.LinePositions)
				{
					if (position.Want > 0 && position.Have < position.Cap && ReferenceEquals(network.AreaOf(position.Province), bound)
						&& (at is null || (position.Have < position.Want && at.Have >= at.Want)))
					{
						at = position;
					}
				}
				if (at is null)
				{
					continue;
				}
				at.Have++;
				agent.LineShipped.Add(unit.Id);
				if (!areaTargets.TryGetValue(bound, out int target))
				{
					areaTargets[bound] = target = CSealift.TargetFor(state, country, agent, bound);
				}
				if (unit.Transport is null && target > 0 && unit.SealiftTarget != target)
				{
					CSealift.SetTarget(state, country, unit, target, "the line, the area's target");
				}
			}
		}
		if (!any)
		{
			foreach (CPosition position in agent.LinePositions)
			{
				// 1 each: the original's 2 is for a position where a unit standing there has an entry on a list of its own,
				// which no unit in the running game was seen to hold and which nothing here keeps - not where it is dug in
				// (FINDINGS-liveread.md, section 102).
				if (position.Want != ShutOut)
				{
					position.Want = 1;
				}
			}
		}
		else
		{
			while (carry > Carry && Least(agent) is { } least)
			{
				least.Want++;
				carry -= Whole;
			}
		}
		RaiseToLeast(agent.LinePositions, line, CPreparedFronts.LeastAt(state, country, agent.LinePositions));
		SupplyCutBack(state, agent);
		// The choice front_sectors: each command's stretch of the line (docs/mechanics/sectors.md).
		CSectorHomes? homes = null;
		if (CStickyCorps.IsOn(state) && agent.Unit is { } top)
		{
			CAgentProfile.Time(state, "the sectors", () => CFrontSectors.Update(state, country, agent, top, CFrontSectors.IsDaily(state, country)));
			homes = new CSectorHomes(state, top);
		}
		bool moved = SendEach(state, country, agent, network, byProvince, budget, homes);
		moved |= PullShort(state, country, agent, byProvince, budget, homes);
		return moved;
	}

	/// <summary>Front provinces of small areas with few enemy units that a committed division stands in or is bound for.</summary>
	private static HashSet<int> SmallFronts(CGameState state, CCountry country, CAgent agent, CSupplyNetwork network)
	{
		var small = new HashSet<int>();
		var bound = new HashSet<int>();
		foreach (CUnit unit in agent.Committed)
		{
			bound.Add(CAgentUnits.DestinationOrPlace(unit));
		}
		foreach (int id in agent.FrontProvinces)
		{
			if (network.AreaOf(id) is not { } area || area.Provinces.Count > SmallFrontArea || !bound.Contains(id))
			{
				continue;
			}
			int enemies = 0;
			foreach (CUnit unit in state.Positions.Of(id))
			{
				if (CTheatres.IsLand(unit) && !CApproaches.IsFriendly(state, country, unit.Owner))
				{
					enemies++;
				}
			}
			if (enemies < FewEnemies)
			{
				small.Add(id);
			}
		}
		return small;
	}

	private static bool OnlySmallFront(CGameState state, CAgent agent, CProvince province, HashSet<int> small)
	{
		bool any = false;
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (!agent.FrontProvinces.Contains(edge.To))
			{
				continue;
			}
			if (!small.Contains(edge.To))
			{
				return false;
			}
			any = true;
		}
		return any;
	}

	/// <summary>The position with the least want, one at its cap sorted after; the first of equals.</summary>
	private static CPosition? Least(CAgent agent)
	{
		CPosition? least = null;
		long key = long.MaxValue;
		// With a quiet front's limit in the line, what is over every cap waits in the reserve and is not piled on the rest.
		bool limited = agent.LinePositions.Exists(position => position.IsLimited);
		foreach (CPosition position in agent.LinePositions)
		{
			// A position scoring under 1, where the scores come to 1 or more, is given none of the rest either (FINDINGS-liveread.md, section 16).
			if (position.Want == ShutOut || (position.Score < Whole && agent.PositionSum >= Whole))
			{
				continue;
			}
			if (limited && position.Want >= position.Cap)
			{
				continue;
			}
			long mine = position.Want + (position.Want + 1 > position.Cap ? 100 : 0);
			if (mine < key)
			{
				key = mine;
				least = position;
			}
		}
		return least;
	}

	/// <summary>
	/// The positions along a mod's prepared front raised to their least, first with what of the line no position wants - a
	/// quiet front's limit leaves some over - and then one division at a time from the position with the most over its own
	/// least, the first of equals (moving.md, section 11.8).
	/// </summary>
	public static void RaiseToLeast(List<CPosition> positions, int line, Dictionary<int, int> least)
	{
		if (least.Count == 0)
		{
			return;
		}
		int unwanted = line;
		foreach (CPosition position in positions)
		{
			unwanted -= System.Math.Max(position.Want, 0);
		}
		foreach (CPosition position in positions)
		{
			int wanted = System.Math.Min(least.GetValueOrDefault(position.Province), position.Cap);
			while (position.Want != ShutOut && position.Want < wanted)
			{
				if (unwanted > 0)
				{
					unwanted--;
					position.Want++;
					continue;
				}
				CPosition? from = null;
				int most = 0;
				foreach (CPosition other in positions)
				{
					int over = other.Want - System.Math.Min(least.GetValueOrDefault(other.Province), other.Cap);
					if (over > most)
					{
						most = over;
						from = other;
					}
				}
				if (from is null)
				{
					return;
				}
				from.Want--;
				position.Want++;
			}
		}
	}

	/// <summary>A position wanting more than three and a half stacks with no supplies there is cut, the rest given on.</summary>
	private static void SupplyCutBack(CGameState state, CAgent agent)
	{
		int spare = 0;
		foreach (CPosition position in agent.LinePositions)
		{
			int most = (int)(position.Cap * SupplyCut / Whole);
			if (position.Want <= most)
			{
				continue;
			}
			CProvince province = state.Province(position.Province);
			long supplies = CSupplyPass.Held(province.Pool, EGoods.Supplies);
			long need = CSupplyPass.Held(province.SupplyNeed, EGoods.Supplies);
			if (supplies <= 0 || need >= 5 * supplies)
			{
				spare += position.Want - most;
				position.Want = most;
			}
		}
		for (int round = 0; spare > 0 && round < 2; round++)
		{
			bool gave = true;
			while (spare > 0 && gave)
			{
				gave = false;
				foreach (CPosition position in agent.LinePositions)
				{
					bool first = position.Score >= Whole;
					if (spare <= 0 || (round == 0) != first || position.Want == ShutOut
						|| position.Want >= (position.IsLimited ? position.Cap : (int)(position.Cap * SupplyCut / Whole)))
					{
						continue;
					}
					position.Want++;
					spare--;
					gave = true;
				}
			}
		}
	}

	/// <summary>Each committed division kept, sent on or sent to the best position with room.</summary>
	private static bool SendEach(CGameState state, CCountry country, CAgent agent, CSupplyNetwork network,
		Dictionary<int, CPosition> byProvince, int budget, CSectorHomes? homes)
	{
		bool moved = false;
		bool atWar = agent.FrontierAtWar;
		CSupplyArea? capitalArea = network.AreaOf(country.ActingCapital);
		bool airTransports = agent.AirTransports.Count > 0;
		// The AI debugger's journal, where it is kept for this country (docs/aidebug.md, section 5).
		CAiJournal? journal = CAiJournal.Of(state, country);
		int headquarters = agent.Unit?.Id ?? 0;
		// An enhanced game's fix sealift_line_need: a position it cannot walk to, in an area of the theatre it may be shipped to,
		// short of what it wants - never filled past that by sea, where the line spreads spare divisions to the cap by land -
		// is weighed with the rest, and where it is the best the division is given the area's sealift target, the one the
		// sealift would give it, which every division bound there shares (docs/mechanics/moving.md, section 7.3).
		List<CSupplyArea>? seaAreas = SeaAreas(state, country, agent, out CSupplyArea? seaFrom);
		var seaTargets = new Dictionary<CSupplyArea, int>();
		// And only as many as an area cut off from its holder's capital can be fed by its harbours.
		var room = new CAreaSupplyRoom(state, country, network);
		int SeaTarget(CSupplyArea area)
		{
			if (!seaTargets.TryGetValue(area, out int target))
			{
				seaTargets[area] = target = CSealift.TargetFor(state, country, agent, area);
			}
			return target;
		}
		CSpareDivisions? spares = null;
		foreach (CUnit unit in agent.Committed)
		{
			if (unit.IsGarrison || (CArmyRole.Of(unit) == CArmyRole.Airborne && airTransports) || unit.Location <= 0)
			{
				continue;
			}
			int bound = CAgentUnits.DestinationOrPlace(unit);
			List<CJournalKey>? keys = journal is null ? null : new List<CJournalKey>();
			void Line(EJournalLine decision, int to)
			{
				journal?.Write(new CJournalLine(state.TotalHours, headquarters, unit.Id, unit.Location, bound, decision, to, keys!));
			}
			// With the fix, one the sealift is carrying is the sealift's until it is ashore in its target's land.
			if (seaAreas is not null && unit.SealiftTarget > 0)
			{
				Line(EJournalLine.LeftToSealift, unit.SealiftTarget);
				continue;
			}
			if (CAgentUnits.Destination(unit) > 0)
			{
				if (IsEnemyHeld(state, country, bound))
				{
					if (unit.Path.Count < 2 || network.AreaOf(bound) is not { } far || far.Provinces.Count <= SmallFrontArea)
					{
						Line(EJournalLine.KeepsAttack, bound);
						continue;
					}
				}
				else if (!unit.IsRetreating && CCombats.IsHoldingGround(unit) && network.DepotOf(bound) != bound)
				{
					moved |= CAiMoves.Move(state, country, unit, unit.Path.Count > 1 ? unit.Path[0] : bound, safe: false);
				}
			}
			// It stays where it is wanted and the position is not over its cap (FINDINGS-moving.md A.4e).
			// The choice front_sectors: another corps' division goes once one of the sector's own has come, and that one stays
			// (docs/mechanics/sectors.md, 5.8).
			byProvince.TryGetValue(bound, out CPosition? mine);
			bool letGo = homes is not null && mine is not null && CSectorTakeover.IsLetGo(state, agent, unit, mine);
			if (mine is not null && mine.Want > 0 && !letGo
				&& (mine.Standing <= mine.Cap || (homes is not null && CSectorTakeover.KeepsItsPlace(state, agent, unit, mine)))
				&& (!agent.TargetProvinces.Contains(bound) || BesideRoute(state, agent, bound)))
			{
				Line(EJournalLine.Stays, bound);
				continue;
			}
			if (!CUnitMayLeave.Allows(state, country, unit, null, CUnitMayLeave.IsStrict(agent), notDefending: false))
			{
				Line(EJournalLine.MayNotLeave, 0);
				continue;
			}
			// The positions in their order, read on the listing (FINDINGS-liveread.md, section 17): one where the division stands is
			// taken at once, unless it is bound for a target province away from the hostile routes, when only a position beside
			// one will do; otherwise the lowest key, in single precision as the original's, that it can reach.
			bool besideRouteOnly = agent.TargetProvinces.Contains(bound) && !BesideRoute(state, agent, bound);
			CPosition? best = null;
			bool bySea = false;
			float least = StartKey;
			// The choice front_sectors: a position short of its want before one with room, then the key.
			bool leastShort = false;
			foreach (CPosition position in agent.LinePositions)
			{
				if (position.Want == 0 || position.Have >= position.Cap || (letGo && ReferenceEquals(position, mine)))
				{
					continue;
				}
				if (homes is not null && CSectorTakeover.WouldBeLetGo(state, agent, unit, position))
				{
					continue;
				}
				CProvince province = state.Province(position.Province);
				if (budget <= 0 && IsMoveToAlliedSoil(state, country, network, capitalArea, unit, province))
				{
					continue;
				}
				if (besideRouteOnly)
				{
					if (!BesideRoute(state, agent, position.Province))
					{
						continue;
					}
				}
				// With the choice front_sectors only in its own sector - or where it has just attacked from, to regroup for the next.
				else if (position.Province == unit.Location && (homes is null || homes.Distance(unit, position.Province) == 0
					|| (atWar && unit.AttackDelay.Raw > 0)))
				{
					best = position;
					bySea = false;
					break;
				}
				float ratio = (float)((double)(float)position.Have / (float)position.Want);
				float key = (float)((double)ratio * 100.0);
				if (ratio > 1f)
				{
					key = (float)((double)key + ((double)ratio - 1.0) * 100.0);
				}
				if (atWar || homes is not null)
				{
					long distance = CMapDistance.Between(state.Province(bound), province, state.MapWidth);
					// The way home counts with the way there, but in an emergency the nearest goes (docs/mechanics/sectors.md, 5.2).
					if (homes is not null && !IsEmergency(state, country, agent, position))
					{
						distance += HomeWeight * homes.Distance(unit, position.Province);
					}
					key = (float)((double)(float)distance * ((double)ratio + 0.1f));
					if (HasLandBattle(state, position.Province))
					{
						key = (float)((double)key * 0.66f);
					}
				}
				key = (float)((double)key - CUnitRatings.Terrain(state, country, province, unit, attacking: false) / (double)Whole * 50.0);
				if (network.DepotOf(position.Province) == position.Province)
				{
					key = (float)((double)key * 0.66f);
				}
				if (BesideRoute(state, agent, position.Province))
				{
					key = (float)((double)key * 0.66f);
				}
				if (state.AiTrace is { } keyTrace && keyTrace.Country == country.Tag)
				{
					keyTrace.Write($"  key\t{unit.Name}\t{position.Province}\t{position.Have}\t{position.Want}\t{key:F6}");
				}
				keys?.Add(new CJournalKey(position.Province, key));
				bool isShort = homes is not null && position.Have < position.Want;
				if (isShort == leastShort ? key < least : isShort)
				{
					if (CAiMoves.ReachesByLand(state, country, unit, position.Province))
					{
						least = key;
						leastShort = isShort;
						best = position;
						bySea = false;
					}
					else if (seaAreas is not null && network.AreaOf(position.Province) is { } seaArea && seaAreas.Contains(seaArea)
						&& ReferenceEquals(network.AreaOf(unit.Location), seaFrom)
						&& position.Have < position.Want && SeaTarget(seaArea) > 0
						&& CSealift.MayShip(state, country, agent, network, unit, seaArea) && room.Takes(seaArea, unit))
					{
						least = key;
						leastShort = isShort;
						best = position;
						bySea = true;
					}
				}
			}
			if (best is not null && bySea)
			{
				// The fix's: given the area's sealift target, which the sealift run after the land block carries out; counted at
				// the position on its way there.
				Line(EJournalLine.SentBySea, best.Province);
				if (mine is not null)
				{
					mine.Have--;
					if (mine.Province == unit.Location)
					{
						mine.Standing--;
					}
				}
				best.Have++;
				agent.LineShipped.Add(unit.Id);
				room.Take(network.AreaOf(best.Province)!, unit);
				CSealift.SetTarget(state, country, unit, SeaTarget(network.AreaOf(best.Province)!), "the line, by sea");
				agent.ReassignAreasNow = true;
				moved = true;
			}
			else if (best is not null)
			{
				if (best.Province == bound)
				{
					Line(EJournalLine.AlreadyBest, bound);
					continue;
				}
				Line(EJournalLine.Sent, best.Province);
				if (mine is not null)
				{
					mine.Have--;
					if (mine.Province == unit.Location)
					{
						mine.Standing--;
					}
				}
				best.Have++;
				if (best.Province == unit.Location)
				{
					best.Standing++;
				}
				// The original counts it sent whatever the order answers.
				CAiMoves.Move(state, country, unit, best.Province, safe: true);
				moved = true;
			}
			else if ((mine is null || letGo) && homes is not null && agent.SecondRing.Count > 0)
			{
				// The choice front_sectors: it waits behind its own corps' stretch, not at a place drawn by its number (sectors.md, 5.2).
				spares ??= new CSpareDivisions(state, country, agent, homes);
				int waits = spares.PlaceFor(unit, bound);
				if (waits > 0 && waits != bound)
				{
					if (mine is not null)
					{
						mine.Have--;
						mine.Standing--;
					}
					CAiMoves.Move(state, country, unit, waits, safe: true);
					moved = true;
					Line(EJournalLine.SecondRing, waits);
				}
				else
				{
					Line(EJournalLine.Nowhere, 0);
				}
			}
			else if (mine is null && agent.SecondRing.Count > 0)
			{
				// Seeded with the original's own number for the unit - the serial of its save pair, not this game's one count
				// (FINDINGS-liveread.md, section 91).
				var draw = new CRandom((uint)state.OriginalSerial(unit.Id));
				int index = (int)(draw.Next() % agent.SecondRing.Count);
				if (state.AiTrace is { } ringTrace && ringTrace.Country == country.Tag)
				{
					ringTrace.Write($"  second ring for {unit.Name}#{unit.Id} (serial {state.OriginalSerial(unit.Id)}): [{string.Join(' ', agent.SecondRing)}], index {index}");
				}
				// Not where it is bound or stands, only where the land reach test lets it, and counted moved whatever the move
				// does, as the original's.
				int ring = agent.SecondRing[index];
				if (ring > 0 && ring != bound && CAiMoves.ReachesByLand(state, country, unit, ring))
				{
					CAiMoves.Move(state, country, unit, ring, safe: true);
					moved = true;
					Line(EJournalLine.SecondRing, ring);
				}
				else
				{
					Line(EJournalLine.Nowhere, 0);
				}
			}
			else
			{
				Line(EJournalLine.Nowhere, 0);
			}
		}
		return moved;
	}

	/// <summary>
	/// The choice front_sectors: with the frontier at war, a position that wants a division, has nobody in it or bound for
	/// it, and has an enemy's land unit beside it (<c>docs/mechanics/sectors.md</c>, section 5.1).
	/// </summary>
	private static bool IsEmergency(CGameState state, CCountry country, CAgent agent, CPosition position)
	{
		return agent.FrontierAtWar && position.Want > 0 && position.Have <= 0
			&& CSectorRelief.HasEnemyBeside(state, country, position.Province);
	}

	/// <summary>
	/// The original's <c>CAIUnit_IsMoveFromHomeAreaToAlliedSoil</c>: the target held by a friend - not the country, nobody
	/// or the rebels; on its side, or fighting beside it and not its enemy - and the unit in the capital's area: where it is
	/// bound (or stands, bound nowhere) where the country holds that, or where it stands, held by the country, while bound
	/// for enemy ground (reversing/findings/FINDINGS-liveread.md, section 37).
	/// </summary>
	private static bool IsMoveToAlliedSoil(CGameState state, CCountry country, CSupplyNetwork network, CSupplyArea? capitalArea,
		CUnit unit, CProvince target)
	{
		if (target.Controller is not { } holder || holder == country.Tag || holder.Value == Revolts.CRebelFactions.Rebels
			|| state.Country(holder) is not { } friend)
		{
			return false;
		}
		if (!CSupplyRelations.IsSameSide(country, friend) && !CHostLands.IsHost(country, holder)
			&& (!CCountryLists.FightingTogether(state, country.Tag, holder) || CCountryLists.IsEnemy(state, country, holder)))
		{
			return false;
		}
		int bound = CAgentUnits.DestinationOrPlace(unit);
		if (capitalArea is null)
		{
			return false;
		}
		if (state.Province(bound).Controller == country.Tag)
		{
			return ReferenceEquals(network.AreaOf(bound), capitalArea);
		}
		return IsEnemyHeld(state, country, bound) && state.Province(unit.Location).Controller == country.Tag
			&& ReferenceEquals(network.AreaOf(unit.Location), capitalArea);
	}

	/// <summary>Held by a country at war with this one, or by the rebels.</summary>
	internal static bool IsEnemyHeld(CGameState state, CCountry country, int province)
	{
		return state.Province(province).Controller is { } holder
			&& (holder.Value == Revolts.CRebelFactions.Rebels || CCountryLists.IsEnemy(state, country, holder));
	}

	/// <summary>Bound for a province of a country at war with this one beside where it stands: an attack under way.</summary>
	private static bool AttacksBeside(CGameState state, CCountry country, CUnit unit, int bound)
	{
		if (state.Province(bound).Controller is not { } holder || !CCountryLists.IsEnemy(state, country, holder))
		{
			return false;
		}
		foreach (CProvinceEdge edge in state.Province(unit.Location).Edges)
		{
			if (edge.To == bound)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// The areas the line may ship a division to, an enhanced game's fix <c>sealift_line_need</c>: its theatre's but the largest,
	/// where the fix is on and the country can carry at least one unit by sea - the sealift does nothing otherwise, and a target
	/// it is given would wait for ever. <paramref name="from"/> is the largest, the one area it ships from: a division the
	/// sealift landed in a cut-off area to fill its need there is not shipped back by the line to a position short at home, and
	/// two areas do not trade divisions by sea for ever. Null where the line ships nobody, as the original's.
	/// </summary>
	private static List<CSupplyArea>? SeaAreas(CGameState state, CCountry country, CAgent agent, out CSupplyArea? from)
	{
		from = null;
		if (!state.Rules.Chooses(Rules.EChoice.SealiftLineNeed) || CSealift.SumCapacity(country) < 1
			|| CAgents.TheatreOf(state, country, agent) is not { } theatre || CTheatreProvinces.LargestArea(theatre) is not { } largest)
		{
			return null;
		}
		from = largest;
		var areas = new List<CSupplyArea>(theatre.Areas);
		areas.Remove(largest);
		return areas;
	}

	/// <summary>
	/// The choice <c>sealift_line_need</c>: whether a division standing in one area and on its way by sea to another counts at
	/// the line there - not one already in it, which counts where it is bound on foot, nor one bound for the theatre's
	/// largest area, which the line fills by land alone.
	/// </summary>
	public static bool CountsWhileShipped(CSupplyArea? standing, CSupplyArea bound, CSupplyArea? largest)
	{
		return !ReferenceEquals(standing, bound) && !ReferenceEquals(bound, largest);
	}

	/// <summary>Each position still short pulls the nearest division from a fuller one, or a fit reserve.</summary>
	private static bool PullShort(CGameState state, CCountry country, CAgent agent, Dictionary<int, CPosition> byProvince, int budget,
		CSectorHomes? homes)
	{
		bool moved = false;
		bool atWar = agent.FrontierAtWar;
		int stance = agent.Unit?.Plan.Stance ?? CUnitPlan.Defensive;
		bool airTransports = agent.AirTransports.Count > 0;
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		CSupplyArea? capitalArea = network.AreaOf(country.ActingCapital);
		// An enhanced game's fix sealift_line_need: where neither a pull by land nor a reserve fills a position in an area of
		// the theatre, the keyed division that may be shipped there is given the area's sealift target (moving.md, section 7.3).
		List<CSupplyArea>? seaAreas = SeaAreas(state, country, agent, out CSupplyArea? seaFrom);
		var seaTargets = new Dictionary<CSupplyArea, int>();
		// And only as many as an area cut off from its holder's capital can be fed by its harbours.
		var room = new CAreaSupplyRoom(state, country, network);
		int SeaTarget(CSupplyArea area)
		{
			if (!seaTargets.TryGetValue(area, out int target))
			{
				seaTargets[area] = target = CSealift.TargetFor(state, country, agent, area);
			}
			return target;
		}
		foreach (CPosition position in agent.LinePositions)
		{
			if (position.Want <= 0)
			{
				continue;
			}
			// Worked out once for the position, before anybody is pulled to it (FINDINGS-liveread.md, section 17).
			int notDepot = network.DepotOf(position.Province) == position.Province ? 0 : 1;
			float fill = (float)((double)(float)(position.Have + notDepot) / (float)position.Want);
			// The pull counts its picks on a count of its own, from the position's have as the pull begins, one up for each
			// pick whatever the pick does to the records - so a division pulled here already, still a candidate, can be picked
			// again and the pick is spent (FINDINGS-liveread.md, section 110).
			int counted = position.Have;
			// And who stands in it, as the pull begins: the test of a unit standing here reads that, not the record the picks
			// raise (FINDINGS-liveread.md, section 149).
			int standingAtStart = position.Standing;
			while (counted < position.Want)
			{
				CProvince here = state.Province(position.Province);
				// The choice front_sectors: the way there and what it brings the division nearer home or further from it - but for an
				// emergency the nearest, whoever commands it (docs/mechanics/sectors.md, section 5).
				bool homeFirst = homes is not null && !IsEmergency(state, country, agent, position);
				long HomeKey(CUnit unit)
				{
					int bound = CAgentUnits.MovementDestinationOrPlace(unit);
					return CMapDistance.Between(state.Province(unit.Location), here, state.MapWidth)
						+ HomeWeight * (homes!.Distance(unit, position.Province) - homes.Distance(unit, bound));
				}
				var keyed = new List<(float Key, CUnit Unit)>();
				foreach (CUnit unit in agent.Committed)
				{
					if (unit.IsRetreating || unit.IsGarrison || unit.Location <= 0
						|| (CArmyRole.Of(unit) == CArmyRole.Airborne && airTransports))
					{
						continue;
					}
					// With the fix, one the sealift is carrying is the sealift's.
					if (seaAreas is not null && unit.SealiftTarget > 0)
					{
						continue;
					}
					int bound = CAgentUnits.MovementDestinationOrPlace(unit);
					if (network.DepotOf(bound) == bound && CCommandLadder.IsBlocked(unit))
					{
						continue;
					}
					if (budget <= 0 && IsMoveToAlliedSoil(state, country, network, capitalArea, unit, here))
					{
						continue;
					}
					if (AttacksBeside(state, country, unit, bound)
						|| (CCombats.IsHoldingGround(unit) && byProvince.TryGetValue(unit.Location, out CPosition? holding)
							&& holding.Want > 0))
					{
						continue;
					}
					byProvince.TryGetValue(bound, out CPosition? from);
					// The choice front_sectors: one from a place that wants it only where that stays as well filled without it as this
					// gets with it, or short places take it from each other for ever (docs/mechanics/sectors.md, 5.1).
					if (homeFirst && from is { Want: > 0 }
						&& (from.Have - 1) * position.Want < (counted + 1) * from.Want)
					{
						continue;
					}
					// Taken without the test where it is bound for no position, or for one that wants nobody, or - standing
					// elsewhere than it is bound - it stands here and nobody stood here as the pull began (CAIUnit_FillLinePositions
					// on the listing).
					bool bypass = from is null || from.Want <= 0
						|| (unit.Location != bound && standingAtStart < 1 && unit.Location == position.Province);
					if (!bypass)
					{
						int count = unit.Location == bound ? from!.Standing : from!.Have;
						int k = notDepot == 0 ? 0 : counted != 0 ? 1 : count <= 1 ? 1 : 0;
						if (fill >= (float)((double)(float)(count - k) / (float)from.Want))
						{
							continue;
						}
						if (atWar && stance < CUnitPlan.Defensive && count <= from.Want
							&& !WithinTwoSteps(state, unit.Location, position.Province))
						{
							continue;
						}
					}
					// Single precision and in this order, the original's (FINDINGS-liveread.md, section 17).
					long squared = CMapDistance.Squared(state.Province(unit.Location), here, state.MapWidth);
					float key = (float)(squared + (double)(float)(unit.DigIn.Raw / (double)Whole) * 10.0);
					key = (float)((double)key + unit.AttackDelay.Raw / Whole);
					key = (float)((double)key - CUnitRatings.Terrain(state, country, here, unit, attacking: false) / (double)Whole * 100.0);
					if (from is null || from.Want <= 0)
					{
						key = (float)((double)key * 0.25);
					}
					else
					{
						key = (float)((double)key + CUnitRatings.Terrain(state, country, state.Province(bound), unit, attacking: false) / (double)Whole * 100.0);
					}
					keyed.Add((key, unit));
				}
				if (state.AiTrace is { } pullTrace && pullTrace.Country == country.Tag)
				{
					pullTrace.Write($"  pull {position.Province}: want {position.Want}, have {position.Have}, standing {position.Standing}, " +
						$"counted {counted}, not depot {notDepot}, fill {fill:F4}; keyed " + string.Join(" ",
						System.Linq.Enumerable.Select(System.Linq.Enumerable.OrderBy(keyed, entry => entry.Key), entry => $"{entry.Unit.Name}={entry.Key:F2}")));
				}
				CUnit? best = null;
				foreach ((float _, CUnit unit) in homeFirst
					? System.Linq.Enumerable.ThenBy(System.Linq.Enumerable.OrderBy(keyed, entry => HomeKey(entry.Unit)), entry => entry.Key)
					: System.Linq.Enumerable.OrderBy(keyed, entry => entry.Key))
				{
					if (CAiMoves.ReachesByLand(state, country, unit, position.Province)
						&& CUnitMayLeave.Allows(state, country, unit, null, CUnitMayLeave.IsStrict(agent), notDefending: false,
							toEmergency: homes is not null && !homeFirst))
					{
						best = unit;
						break;
					}
				}
				// The AI debugger's journal (docs/aidebug.md, section 5): the pull, its keys lowest first, and what it pulled.
				CAiJournal? journal = CAiJournal.Of(state, country);
				List<int>? reserves = journal is null ? null : new List<int>();
				CUnit? shipped = null;
				if (best is null)
				{
					bool sentReserve = SendReserve(state, country, agent, position, counted, reserves);
					moved |= sentReserve;
					if (!sentReserve && seaAreas is not null && network.AreaOf(position.Province) is { } seaArea && seaAreas.Contains(seaArea)
						&& SeaTarget(seaArea) > 0)
					{
						foreach ((float _, CUnit unit) in System.Linq.Enumerable.OrderBy(keyed, entry => entry.Key))
						{
							if (ReferenceEquals(network.AreaOf(unit.Location), seaFrom)
								&& CSealift.MayShip(state, country, agent, network, unit, seaArea) && room.Takes(seaArea, unit)
								&& CUnitMayLeave.Allows(state, country, unit, null, CUnitMayLeave.IsStrict(agent), notDefending: false))
							{
								shipped = unit;
								break;
							}
						}
					}
				}
				journal?.Write(new CJournalPull(state.TotalHours, agent.Unit?.Id ?? 0, position.Province, position.Want, counted, fill,
					System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(System.Linq.Enumerable.OrderBy(keyed, entry => entry.Key),
						entry => new CJournalKey(entry.Unit.Id, entry.Key))), (best ?? shipped)?.Id ?? 0, reserves!, shipped is not null));
				if (shipped is not null)
				{
					// The fix's: the area's sealift target given, carried out by the sealift run after the land block; counted at
					// this position on its way, and off where it was going.
					int from = CAgentUnits.MovementDestinationOrPlace(shipped);
					agent.LineShipped.Add(shipped.Id);
					room.Take(network.AreaOf(position.Province)!, shipped);
					CSealift.SetTarget(state, country, shipped, SeaTarget(network.AreaOf(position.Province)!), "the line, by sea");
					agent.ReassignAreasNow = true;
					moved = true;
					counted++;
					if (byProvince.TryGetValue(from, out CPosition? gone))
					{
						gone.Have--;
						if (from == shipped.Location)
						{
							gone.Standing--;
						}
					}
					position.Have++;
					continue;
				}
				if (best is null)
				{
					break;
				}
				// Where it was going, read before the order changes it; the original counts it sent whatever the order answers,
				// and takes it off that record even where the record is this position's own.
				int leaving = CAgentUnits.MovementDestinationOrPlace(best);
				CAiMoves.Move(state, country, best, position.Province, safe: true);
				moved = true;
				counted++;
				if (byProvince.TryGetValue(leaving, out CPosition? left))
				{
					left.Have--;
					if (leaving == best.Location)
					{
						left.Standing--;
					}
				}
				position.Have++;
				if (best.Location == position.Province)
				{
					position.Standing++;
				}
			}
		}
		return moved;
	}

	/// <summary>
	/// With the frontier at war, fit held-back divisions sent to a position nobody else can fill, one at a time while it is
	/// short, the nearest first; to one that has anybody only beside a hostile route or under an attack going against it.
	/// The original's <c>CAIUnit_SendReservesToPosition</c>.
	/// </summary>
	/// <param name="sentTo">Where the AI debugger keeps a journal: the reserves sent, filled here; null otherwise.</param>
	private static bool SendReserve(CGameState state, CCountry country, CAgent agent, CPosition position, int have, List<int>? sentTo)
	{
		if (!agent.FrontierAtWar || agent.HeldBack.Count == 0
			|| (have > 0 && !BesideRoute(state, agent, position.Province) && !UnderLosingAttack(state, position.Province)))
		{
			return false;
		}
		CProvince here = state.Province(position.Province);
		bool sent = false;
		for (int short_ = position.Want - have; short_ > 0; short_--)
		{
			CUnit? best = null;
			long least = long.MaxValue;
			foreach (CUnit unit in agent.HeldBack)
			{
				if (unit.IsRetreating || unit.Location <= 0 || CTheatreFigures.IsFrontProvince(state, state.Province(unit.Location), false))
				{
					continue;
				}
				CUnitShares.Of(state, unit, out long strength, out long organisation);
				long distance = CMapDistance.Between(state.Province(unit.Location), here, state.MapWidth);
				if (strength >= ReserveStrength && organisation >= ReserveOrganisation && distance <= ReserveReach && distance < least)
				{
					least = distance;
					best = unit;
				}
			}
			if (best is null)
			{
				break;
			}
			agent.HeldBack.Remove(best);
			best.IsHeldBack = false;
			CAiMoves.Move(state, country, best, position.Province, safe: true);
			sentTo?.Add(best.Id);
			sent = true;
		}
		return sent;
	}

	internal static bool HasLandBattle(CGameState state, int province)
	{
		foreach (CCombat combat in state.Combats)
		{
			if (combat.Province == province && combat.Kind == ECombatKind.Land)
			{
				return true;
			}
		}
		return false;
	}

	private static bool UnderLosingAttack(CGameState state, int province)
	{
		foreach (CCombat combat in state.Combats)
		{
			if (combat.Province == province && combat.Kind == ECombatKind.Land
				&& CCombatShares.AttackerShare(combat) > Whole / 2)
			{
				return true;
			}
		}
		return false;
	}

	public static bool BesideRoute(CGameState state, CAgent agent, int province)
	{
		foreach (int route in agent.HostileRoutes)
		{
			if (CAreaScores.Borders(state, route, province))
			{
				return true;
			}
		}
		return false;
	}

	private static bool WithinTwoSteps(CGameState state, int from, int to)
	{
		if (from == to || CAreaScores.Borders(state, from, to))
		{
			return true;
		}
		foreach (CProvinceEdge edge in state.Province(from).Edges)
		{
			if (CAreaScores.Borders(state, edge.To, to))
			{
				return true;
			}
		}
		return false;
	}
}
