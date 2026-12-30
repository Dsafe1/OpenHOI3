using System.Collections.Generic;
using OpenHOI3.Sim.Agents.Journal;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Revolts;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An agent's land block: its divisions placed - the line first, the garrisons only where the line moved nothing, the
/// reserve only where neither did - then defenders taken out of a battle they are losing, and its marches looked at.
/// The original's <c>CAIUnit::PositionLandUnits</c>, <c>CAIUnit_FallBackFromLosingDefences</c> and
/// <c>CAIUnit_CheckLandMarches</c>. See <c>docs/mechanics/moving.md</c>, sections 7 to 9.
/// </summary>
public static class CLandBlock
{
	private const long Whole = 1000;

	private const int FewForts = 3;

	private const int OldBattle = 12;

	private const int OldBattleAttacking = 25;

	/// <summary>A defence is given up where the attacker holds more than this share.</summary>
	private const long Losing = 700;

	private const int SmallArea = 3;

	public static void Run(CGameState state, CCountry country, CAgent agent)
	{
		Position(state, country, agent);
		FallBack(state, country, agent);
		if (agent.AirTransports.Count > 0)
		{
			CParadropPlanner.Run(state, country, agent);
		}
		CheckMarches(state, country, agent);
	}

	/// <summary>The dispatcher: the allied-soil budget, the split, the line, else the garrisons, else the reserve.</summary>
	private static void Position(CGameState state, CCountry country, CAgent agent)
	{
		// The original clears it at this step's end, on every pass that runs it, full or not; nothing between reads it, and
		// the fall-back after it may set it again (FINDINGS-liveread.md, section 134).
		agent.FullPassPending = false;
		if (agent.Unit is null)
		{
			return;
		}
		int n = agent.CommittedAtFirst.Count;
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		int budget;
		List<CCountry> members = CCountryLists.FactionMembers(state, country.Faction);
		if (members.Count > 0 && ReferenceEquals(members[0], country))
		{
			budget = n / 2;
		}
		else if (network.AreaOf(country.ActingCapital) is { } capitalArea && CAreaHostility.TouchesHostileArea(state, capitalArea))
		{
			budget = n / 5;
		}
		else
		{
			budget = n / 3;
		}
		budget -= agent.OnAlliedSoil;
		(int garrisons, int line, List<int> targets, List<CUnit> ordered) = CLandSplit.Split(state, country, agent);
		if (CStickyCorps.IsOn(state))
		{
			CGarrisonPosts.Note(agent, targets, ordered);
		}
		bool moved = false;
		var trace = state.AiTrace is { } t && t.Country == country.Tag ? t.Write : null;
		trace?.Invoke($"{state.Date}.{state.Hour} {agent.Unit.Name}: committed {n}, held back {agent.HeldBack.Count}, " +
			$"budget {budget}, line {line}, garrisons {garrisons}, targets {targets.Count} [{string.Join(",", targets)}], positions {agent.LinePositions.Count}");
		trace?.Invoke("  committed: " + string.Join(" ", agent.Committed.ConvertAll(u =>
			$"{u.Name}@{u.Location}{(u.IsGarrison ? "g" : "")}{(u.IsRetreating ? $"r({u.Order},{u.AttackDelay.Raw},{u.Combats.Count})" : "")}{(u.IsFighting ? "f" : "")}{(u.IsMoving ? ">" + u.Path[^1] : "")}{(CAgentUnits.Destination(u) is var d && d > 0 && d != u.Location ? "~" + d : "")}")));
		// Which of the three ran and what each moved, for the AI debugger's journal (docs/aidebug.md, section 5).
		bool lineRan = false;
		bool lineMoved = false;
		bool garrisonsRan = false;
		bool garrisonsMoved = false;
		bool reserveRan = false;
		bool reserveMoved = false;
		if (line > 0 && agent.LinePositions.Count > 0)
		{
			moved = CLineFill.Fill(state, country, agent, line, budget);
			lineRan = true;
			lineMoved = moved;
			trace?.Invoke($"  line moved {moved}: " + string.Join(" ", agent.LinePositions.FindAll(p => p.Want > 0 || p.Standing > 0
				|| p.Have > 0).ConvertAll(p => $"{p.Province}:{p.Want}/{p.Have}/{p.Standing}/{p.Cap}")));
			trace?.Invoke("  scores: " + string.Join(" ", agent.LinePositions.ConvertAll(p => $"{p.Province}={p.Score}")));
		}
		if (!moved && garrisons > 0)
		{
			moved = CGarrisonFill.Fill(state, country, agent, garrisons, targets, ordered);
			garrisonsRan = true;
			garrisonsMoved = moved;
			trace?.Invoke($"  garrisons moved {moved}");
		}
		if (!moved)
		{
			reserveMoved = CReservePlacing.Place(state, country, agent);
			reserveRan = true;
			trace?.Invoke("  reserve placed");
		}
		// The choice front_sectors: two divisions far from their commands' sectors change places (sectors.md, section 5.4).
		if (CStickyCorps.IsOn(state) && CFrontSectors.IsDaily(state, country))
		{
			if (!lineRan)
			{
				CFrontSectors.LeaveToOthers(country, agent, agent.Unit);
			}
			CAgentProfile.Time(state, "the relief", () => CSectorRelief.Run(state, country, agent, agent.Unit));
			// Those the relief has not brought home may come under the corps they stand among (section 6.5).
			if (lineRan && CStickyCorps.IsDue(state))
			{
				CAgentProfile.Time(state, "the adoption", () => CSectorAdoption.Run(state, country, agent, agent.Unit));
			}
		}
		CAiJournal.Of(state, country)?.Write(new CJournalDispatch(state.TotalHours, agent.Unit.Id, n, agent.HeldBack.Count, budget, line,
			garrisons, lineRan, lineMoved, garrisonsRan, garrisonsMoved, reserveRan, reserveMoved));
	}

	/// <summary>Defenders out of a battle of some hours in which the attacker holds more than 70%, to the best neighbours.</summary>
	private static void FallBack(CGameState state, CCountry country, CAgent agent)
	{
		if (agent.Unit is not { } headquarters)
		{
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		int hours = headquarters.Plan.Stance >= CUnitPlan.Attacking ? OldBattleAttacking : OldBattle;
		var area = new HashSet<int>(agent.Area);
		// The AI debugger's journal (docs/aidebug.md, section 5): every land battle the country defends in the area, and what
		// came of it - asked of each only what the fallback asks, and the battle's share, which reads and changes nothing.
		CAiJournal? journal = CAiJournal.Of(state, country);
		void Note(CCombat combat, EJournalFallBack outcome, IReadOnlyList<int>? ways = null, bool ending = false,
			IReadOnlyList<CJournalSend>? sent = null)
		{
			journal!.Write(new CJournalFallBack(state.TotalHours, headquarters.Id, combat.Province, (int)combat.Hour, hours,
				CCombatShares.AttackerShare(combat), outcome, ways ?? new List<int>(), ending, sent ?? new List<CJournalSend>()));
		}
		bool Defends(CCombat combat, int id) => combat.Province == id && combat.Kind == ECombatKind.Land
			&& combat.Defender.Standing.Contains(country.Tag);
		foreach (int id in agent.Area)
		{
			CProvince province = state.Province(id);
			if (network.DepotOf(id) == id || province.Modifier[CCombatModifiers.FortLevel].Raw >= FewForts * Whole)
			{
				if (journal is not null)
				{
					foreach (CCombat combat in state.Combats)
					{
						if (Defends(combat, id))
						{
							Note(combat, network.DepotOf(id) == id ? EJournalFallBack.Depot : EJournalFallBack.Forts);
						}
					}
				}
				continue;
			}
			foreach (CCombat combat in state.Combats.ToArray())
			{
				// The country among the side's countries still in the fight, as the original asks it.
				if (combat.Province != id || combat.Kind != ECombatKind.Land || combat.Hour < hours
					|| !combat.Defender.Standing.Contains(country.Tag)
					|| CCombatShares.AttackerShare(combat) <= Losing)
				{
					if (journal is not null && Defends(combat, id))
					{
						Note(combat, combat.Hour < hours ? EJournalFallBack.TooYoung : EJournalFallBack.NotLosing);
					}
					continue;
				}
				List<int>? ways = Ways(state, country, network, province, area, out bool ending, out EJournalFallBack refused);
				if (ways is null || ways.Count == 0)
				{
					if (journal is not null)
					{
						Note(combat, ways is null ? refused : EJournalFallBack.NoWay);
					}
					continue;
				}
				List<CJournalSend>? sent = journal is null ? null : new List<CJournalSend>();
				// The defenders are taken from the back of the side's list (FINDINGS-liveread.md, section 24), one to each way
				// in turn and round the ways again - unless the walk came to a way in the area of operations with one outside
				// it, which ends it (section 118).
				int next = 0;
				foreach (CUnit unit in FallBackDefenders(combat))
				{
					if (ending && next >= ways.Count)
					{
						break;
					}
					// An ally's defender is sent too, as the original's: its move is posted for its own country, whose rules
					// it marches by, and left unbound, another country's pass reading it as the hour began.
					bool own = unit.Owner == country.Tag;
					bool taken = false;
					if ((own ? country : state.Country(unit.Owner)) is { } mover
						&& CAiMoves.Move(state, mover, unit, ways[next % ways.Count], safe: false, bind: own))
					{
						agent.FullPassPending = true;
						taken = true;
					}
					sent?.Add(new CJournalSend(unit.Id, ways[next % ways.Count], taken));
					next++;
				}
				if (journal is not null)
				{
					Note(combat, EJournalFallBack.FellBack, ways, ending, sent);
				}
			}
		}
	}

	/// <summary>
	/// The defenders a losing battle's fall-back sends, the last of the side first: every land unit of the defending side
	/// with no blocking order, whatever its country - the original's loop asks no owner, so an ally's defenders go, a
	/// player's among them (<c>docs/mechanics/moving.md</c>, section 8; <c>docs/enhanced.md</c>).
	/// </summary>
	public static List<CUnit> FallBackDefenders(CCombat combat)
	{
		var defenders = new List<CUnit>();
		for (int index = combat.Defender.Units.Count - 1; index >= 0; index--)
		{
			CUnit unit = combat.Defender.Units[index];
			if (CTheatres.IsLand(unit) && !CCommandLadder.IsBlocked(unit))
			{
				defenders.Add(unit);
			}
		}
		return defenders;
	}

	/// <summary>
	/// The province's neighbours to fall back to, best first; null where a hostile one lies across a river. With
	/// <paramref name="ending"/> the list stops at a neighbour in the area of operations where one outside it exists - which
	/// ends the walk, so the list is not gone round again.
	/// </summary>
	/// <param name="refused">Where it answers null, why - an enemy across a river, or a friend coming in - for the AI debugger's journal.</param>
	private static List<int>? Ways(CGameState state, CCountry country, CSupplyNetwork network, CProvince province,
		HashSet<int> area, out bool ending, out EJournalFallBack refused)
	{
		ending = false;
		refused = EJournalFallBack.NoWay;
		var scored = new List<(int Province, long Score)>();
		bool outside = false;
		bool comingIn = false;
		foreach (CProvinceEdge edge in province.Edges)
		{
			if (edge.Kind == EProvinceEdgeKind.Impassable)
			{
				continue;
			}
			CProvince beside = state.Province(edge.To);
			if (beside.IsSea)
			{
				continue;
			}
			// Both kinds of river, and an enemy across one ends the look (FINDINGS-liveread.md, section 24).
			bool river = edge.Kind is EProvinceEdgeKind.River or EProvinceEdgeKind.Crossing;
			if (river && beside.Controller is { } across && CCountryLists.IsEnemy(state, country, across))
			{
				refused = EJournalFallBack.EnemyAcrossRiver;
				return null;
			}
			// A friend's land unit standing beside and bound for the province keeps its defenders in.
			foreach (CUnit unit in state.Positions.Of(edge.To))
			{
				if (CTheatres.IsLand(unit) && CApproaches.MayOperateIn(state, country, unit.Owner)
					&& CAgentUnits.Destination(unit) == province.Id)
				{
					comingIn = true;
				}
			}
			if (!CApproaches.MayOperateIn(state, country, beside.Controller))
			{
				continue;
			}
			long score = CSupplyFigures.EffectiveInfrastructure(beside)
				+ 2 * beside.Modifier[CCombatModifiers.FortLevel].Raw;
			if (river)
			{
				score += 10 * Whole;
			}
			if (network.DepotOf(province.Id) == edge.To)
			{
				score += 100 * Whole;
			}
			if (area.Contains(edge.To))
			{
				score /= 100;
			}
			else
			{
				outside = true;
			}
			int at = 0;
			while (at < scored.Count && scored[at].Score >= score)
			{
				at++;
			}
			scored.Insert(at, (edge.To, score));
		}
		if (comingIn)
		{
			refused = EJournalFallBack.FriendComingIn;
			return null;
		}
		var ways = new List<int>();
		ending = false;
		foreach ((int id, long _) in scored)
		{
			if (outside && area.Contains(id))
			{
				ending = true;
				break;
			}
			ways.Add(id);
		}
		return ways;
	}


	/// <summary>Long marches made strategic redeployments; marches through enemy land cut; a fight on the way stood down.</summary>
	private static void CheckMarches(CGameState state, CCountry country, CAgent agent)
	{
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		// The AI debugger's journal (docs/aidebug.md, section 5): what was done to each unit and why.
		CAiJournal? journal = CAiJournal.Of(state, country);
		int headquarters = agent.Unit?.Id ?? 0;
		foreach (CUnit unit in agent.Land.ToArray())
		{
			if (unit.IsRemoved || unit.IsRetreating || !unit.IsMoving || unit.Location <= 0 || CAgentUnits.Destination(unit) <= 0)
			{
				continue;
			}
			// Where the AI sent it, which this same pass may have changed while its command waits; the way walked below is the
			// one it still has (FINDINGS-liveread.md, section 148).
			int destination = CAgentUnits.Destination(unit);
			if (unit.Order != EUnitOrder.StrategicRedeployment && !unit.IsFighting
				&& CAiMoves.ShouldRedeploy(state, country, unit, destination))
			{
				state.Outbox.Add(new Commands.CSetUnitOrderCommand(country.Tag, unit.Id, EUnitOrder.StrategicRedeployment,
					destination, ai: true));
				journal?.Write(new CJournalMarch(state.TotalHours, headquarters, unit.Id, destination, EJournalMarch.Redeployed, 0));
				continue;
			}
			if (unit.Path.Count > 1 && unit.IsFighting && IsEnemyHeld(state, country, unit.Path[0]))
			{
				journal?.Write(new CJournalMarch(state.TotalHours, headquarters, unit.Id, destination, EJournalMarch.BattleAhead, unit.Path[0]));
				CAiMoves.StandDown(state, country, unit, "march check: battle ahead");
				continue;
			}
			for (int index = 0; index < unit.Path.Count - 1; index++)
			{
				int id = unit.Path[index];
				if (!IsEnemyHeld(state, country, id) || network.AreaOf(id) is not { } area || area.Provinces.Count <= SmallArea)
				{
					continue;
				}
				journal?.Write(new CJournalMarch(state.TotalHours, headquarters, unit.Id, destination,
					unit.Kind != EUnitKind.Division ? EJournalMarch.HeadquartersThroughEnemy : EJournalMarch.CutShort, id));
				if (unit.Kind != EUnitKind.Division)
				{
					CAiMoves.StandDown(state, country, unit, "march check: headquarters");
				}
				else
				{
					CAiMoves.Move(state, country, unit, unit.Path[0], safe: false);
				}
				break;
			}
		}
	}

	private static bool IsEnemyHeld(CGameState state, CCountry country, int province)
	{
		return state.Province(province).Controller is { } holder
			&& (holder.Value == CRebelFactions.Rebels || CCountryLists.IsEnemy(state, country, holder));
	}
}
