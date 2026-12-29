using System.Collections.Generic;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// An agent's garrisons shared over its garrison targets, a threatened one wanting more, and the nearest free garrison
/// sent to each that is short. The original's <c>CAIUnit_FillGarrisons</c>. See <c>docs/mechanics/moving.md</c>, section
/// 7.4.
/// </summary>
public static class CGarrisonFill
{
	/// <param name="ordered">The garrisons in the order the split left them, which is the order a tie goes by.</param>
	public static bool Fill(CGameState state, CCountry country, CAgent agent, int garrisons, List<int> targets, List<CUnit> ordered)
	{
		if (targets.Count == 0)
		{
			return false;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		int stack = CPositionCap.Stack(state);
		// One record a target, a province listed twice being two; a province is looked up as its last record
		// (FINDINGS-liveread.md, section 23).
		int count = targets.Count;
		var want = new int[count];
		var have = new int[count];
		var standing = new int[count];
		var record = new Dictionary<int, int>();
		for (int index = 0; index < count; index++)
		{
			record[targets[index]] = index;
		}
		var score = new Dictionary<int, long>();
		foreach (CHoldProvince hold in agent.HoldProvinces)
		{
			score.TryAdd(hold.Province, hold.Score);
		}
		// The candidates are the garrisons alone. The played country's delegated AI counts its divisions with no agent anywhere
		// above them too, after the garrisons in its units' order - on a copy of the garrisons that only the count reads - so a
		// target they hold wants no more; it never sends one (FINDINGS-moving.md, C.2b; FINDINGS-liveread.md, section 156).
		var garrison = new List<CUnit>(ordered);
		var counted = garrison;
		if (!country.UnitAi.RunsUnits)
		{
			counted = new List<CUnit>(garrison);
			foreach (CUnit unit in country.UnitsInOrder())
			{
				if (unit.Kind == EUnitKind.Division && !unit.IsRemoved && !HasAgentAbove(unit))
				{
					counted.Add(unit);
				}
			}
		}
		CPositionCount.CountAt(state, country, counted, targets, index => have[index]++, index => standing[index]++, divisionsOnly: false);
		int each = ordered.Count / count;
		int extra = ordered.Count % count;
		for (int index = 0; index < count; index++)
		{
			int id = targets[index];
			int wanted = each + (index < extra ? 1 : 0);
			if (agent.Threatened.Contains(id))
			{
				wanted += Incoming(state, country, id);
			}
			want[index] = System.Math.Min(wanted, stack);
		}
		bool moved = false;
		// The AI debugger's journal (docs/aidebug.md, section 5): each target's want, what it had, whom it got and what it lacked.
		Journal.CAiJournal? journal = Journal.CAiJournal.Of(state, country);
		for (int at = 0; at < count; at++)
		{
			int id = targets[at];
			int had = have[at];
			List<int>? sent = journal is null ? null : new List<int>();
			bool threatened = agent.Threatened.Contains(id);
			CSupplyArea? area = network.AreaOf(id);
			bool focus = area is not null && agent.FocusAreas.Contains(area);
			CProvince target = state.Province(id);
			bool depot = network.DepotOf(id) == id;
			long targetScore = score.GetValueOrDefault(id);
			while (have[at] < want[at])
			{
				CUnit? best = null;
				float least = 1e18f;
				foreach (CUnit unit in garrison)
				{
					int bound = CAgentUnits.DestinationOrPlace(unit);
					// An enhanced game's fix garrisons_by_sea: one on its way by sea to another block is that block's, and the sealift's.
					if (Combat.CCombats.IsHoldingGround(unit) || unit.IsRetreating || unit.Location <= 0
						|| CGarrisonsBySea.IsShipped(state, network.AreaOfDelegate, unit)
						|| !CUnitMayLeave.Allows(state, country, unit, null, strict: !IsLetGo(state, agent, unit), notDefending: false))
					{
						continue;
					}
					// Where it is bound decides, not where it stands (FINDINGS-liveread.md, section 13).
					if ((!focus && !ReferenceEquals(network.AreaOf(bound), area)) || bound == id
						|| (state.Province(bound).Controller != country.Tag && CLineFill.IsEnemyHeld(state, country, bound))
						|| agent.Threatened.Contains(bound))
					{
						continue;
					}
					// A position of the list is not stripped to fill another no fuller than it would be left.
					long boundScore = 0;
					if (!threatened && record.TryGetValue(bound, out int boundAt) && (boundScore = score.GetValueOrDefault(bound)) > 0)
					{
						int spare = targetScore > boundScore || depot ? 0 : 1;
						if (have[at] + (depot ? 0 : 1) >= standing[boundAt] - spare)
						{
							continue;
						}
					}
					// Single precision, as the original keeps the distance, from where it is bound; a tie is the first unit's.
					float squared = CMapDistance.Squared(state.Province(bound), target, state.MapWidth);
					if (boundScore > targetScore && CArmyRole.Of(unit) == CArmyRole.Garrison)
					{
						squared = (float)(squared * 2.0);
					}
					if (squared < least && CAiMoves.CanReach(state, country, unit, id))
					{
						least = squared;
						best = unit;
					}
				}
				if (best is null)
				{
					break;
				}
				int previous = CAgentUnits.Destination(best);
				if (previous > 0)
				{
					if (record.TryGetValue(previous, out int previousAt))
					{
						have[previousAt]--;
					}
				}
				else if (record.TryGetValue(best.Location, out int hereAt))
				{
					have[hereAt]--;
					standing[hereAt]--;
				}
				// The original counts it sent whether or not the order takes.
				CAiMoves.Move(state, country, best, id, safe: true);
				moved = true;
				have[at]++;
				sent?.Add(best.Id);
			}
			journal?.Write(new Journal.CJournalGarrisonTarget(state.TotalHours, agent.Unit?.Id ?? 0, id, want[at], had, threatened, sent!,
				System.Math.Max(0, want[at] - have[at])));
		}
		return moved;
	}

	/// <summary>The choice <c>front_sectors</c>: a garrison that still holds a place of the line whose corps has come (sectors.md, 5.8).</summary>
	private static bool IsLetGo(CGameState state, CAgent agent, CUnit unit)
	{
		return CStickyCorps.IsOn(state) && agent.LinePositions.Find(position => position.Province == unit.Location) is { } place
			&& CSectorTakeover.IsLetGo(state, agent, unit, place);
	}

	/// <summary>Whether a unit or any unit above it has an agent of its own: a unit agent or an invasion.</summary>
	private static bool HasAgentAbove(CUnit unit)
	{
		for (CUnit? at = unit; at is not null; at = at.Parent)
		{
			if (at.Agent is not null || at.Invasion is not null)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The brigades of hostile land units bound for the province.</summary>
	private static int Incoming(CGameState state, CCountry country, int province)
	{
		int brigades = 0;
		foreach (CCountry enemy in CThreatenedProvinces.Hostile(state, country))
		{
			foreach (CUnit unit in enemy.AllUnits())
			{
				if (CTheatres.IsLand(unit) && unit.Path.Count > 0 && unit.Path[^1] == province)
				{
					brigades += unit.SubUnits.Count;
				}
			}
		}
		return brigades;
	}
}
