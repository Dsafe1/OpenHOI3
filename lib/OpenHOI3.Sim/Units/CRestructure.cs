using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Transport;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// An enhanced game's restructuring of several units standing together: the brigades, ships or wings they hold are
/// dealt out again so that a number of them are units of one template. Which units may be restructured, what of theirs
/// may be moved, how many units a template can be made of, the plan and its carrying out. Nothing of it is the
/// original's, which hands brigades between exactly two units one at a time (<c>docs/mechanics/reorganise.md</c>); what
/// it does to a unit that gives or takes is that window's own move. See <c>docs/mechanics/restructure.md</c>.
/// </summary>
public static class CRestructure
{
	/// <summary>The fewest units it is offered for: with two, the original's own window is.</summary>
	public const int FewestUnits = 3;

	/// <summary>What a unit holds: brigades, ships or wings.</summary>
	public static EUnitBranch BranchOf(CUnit unit)
	{
		return unit.Kind switch
		{
			EUnitKind.Navy => EUnitBranch.Naval,
			EUnitKind.Air => EUnitBranch.Air,
			_ => EUnitBranch.Land,
		};
	}

	/// <summary>
	/// Whether these units may be restructured together (section 1): an enhanced game; three or more, each named once, of
	/// one owner and one branch; each as the original asks of two it reorganises - not on loan, in no battle, not falling
	/// back, going nowhere, with no attack delay, in the first's province, a group of carrier aircraft only with others -
	/// and, ours: all aboard the same carrier or none aboard one, none carrying anything or carried, none run by an AI
	/// agent at any level above.
	/// </summary>
	public static bool MayRestructure(CGameState state, IReadOnlyList<CUnit> units)
	{
		if (!state.Rules.Enhanced || units.Count < FewestUnits)
		{
			return false;
		}
		CUnit first = units[0];
		EUnitBranch branch = BranchOf(first);
		bool firstCag = CCarriers.IsCarrierAirGroup(first);
		for (int index = 0; index < units.Count; index++)
		{
			CUnit unit = units[index];
			if (unit.IsRemoved || unit.Owner != first.Owner || unit.Lender is not null || unit.IsFighting || unit.IsRetreating
				|| unit.IsMoving || unit.AttackDelay > CFixedPoint.Zero || unit.Location != first.Location
				|| BranchOf(unit) != branch || CCarriers.IsCarrierAirGroup(unit) != firstCag
				|| !ReferenceEquals(unit.CarriedBy, first.CarriedBy)
				|| unit.Passengers.Count > 0 || unit.Transport is not null || unit.Plane is not null)
			{
				return false;
			}
			for (int other = 0; other < index; other++)
			{
				if (ReferenceEquals(units[other], unit))
				{
					return false;
				}
			}
		}
		return !CUnitMerge.HasAgentAbove(units);
	}

	/// <summary>
	/// Whether a brigade may leave its unit (section 2), by the original's own tests of a move: its type is buildable, and
	/// it is not the first brigade of a corps or anything higher, which is that headquarters' own.
	/// </summary>
	public static bool IsMovable(CUnit unit, CSubUnit subUnit)
	{
		return CUnitAvailability.IsBuildableType(subUnit.Type)
			&& !(unit.Kind < EUnitKind.Division && unit.SubUnits.Count > 0 && ReferenceEquals(unit.SubUnits[0], subUnit));
	}

	/// <summary>Everything the units hold that may be moved, unit by unit in the order given, each unit's in its own order.</summary>
	public static List<CSubUnit> Pool(IReadOnlyList<CUnit> units)
	{
		var pool = new List<CSubUnit>();
		foreach (CUnit unit in units)
		{
			foreach (CSubUnit subUnit in unit.SubUnits)
			{
				if (IsMovable(unit, subUnit))
				{
					pool.Add(subUnit);
				}
			}
		}
		return pool;
	}

	/// <summary>
	/// How many units of a template the units' brigades are enough for (section 3): for each type asked for, what there is
	/// of it over how many a unit takes; and for each group asked for, what there is of the group over how many a unit
	/// takes of it, the places that ask for a type of that group counted in. The least of those; nought for no template.
	/// </summary>
	public static int Most(IReadOnlyList<CUnit> units, IReadOnlyList<CRestructureSlot> slots)
	{
		if (slots.Count == 0)
		{
			return 0;
		}
		var have = new Dictionary<CSubUnitType, int>();
		var haveOfGroup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (CSubUnit subUnit in Pool(units))
		{
			have[subUnit.Type] = have.GetValueOrDefault(subUnit.Type) + 1;
			if (subUnit.Type.UnitGroup.Length != 0)
			{
				haveOfGroup[subUnit.Type.UnitGroup] = haveOfGroup.GetValueOrDefault(subUnit.Type.UnitGroup) + 1;
			}
		}
		var want = new Dictionary<CSubUnitType, int>();
		var wantOfGroup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		var groupsAsked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (CRestructureSlot slot in slots)
		{
			if (slot.Type is { } type)
			{
				want[type] = want.GetValueOrDefault(type) + 1;
				if (type.UnitGroup.Length != 0)
				{
					wantOfGroup[type.UnitGroup] = wantOfGroup.GetValueOrDefault(type.UnitGroup) + 1;
				}
			}
			else
			{
				wantOfGroup[slot.Group] = wantOfGroup.GetValueOrDefault(slot.Group) + 1;
				groupsAsked.Add(slot.Group);
			}
		}
		int most = int.MaxValue;
		foreach ((CSubUnitType type, int each) in want)
		{
			most = Math.Min(most, have.GetValueOrDefault(type) / each);
		}
		foreach (string group in groupsAsked)
		{
			most = Math.Min(most, haveOfGroup.GetValueOrDefault(group) / wantOfGroup[group]);
		}
		return most;
	}

	/// <summary>
	/// Whether a province is one the units formed may be sent to (section 5): land units' and fleets' alone - an air unit
	/// goes nowhere by a way - and a neighbour of the province they stand in, by an edge something may pass.
	/// </summary>
	public static bool IsNeighbour(CGameState state, IReadOnlyList<CUnit> units, int province)
	{
		if (units.Count == 0 || BranchOf(units[0]) == EUnitBranch.Air || province <= 0 || province >= state.Provinces.Count
			|| units[0].Location <= 0 || units[0].Location >= state.Provinces.Count)
		{
			return false;
		}
		return state.Province(units[0].Location).EdgeTo(province) is { Kind: not EProvinceEdgeKind.Impassable };
	}

	/// <summary>
	/// The neighbours the window offers to send the units formed to (section 6): each neighbour one of the units may take
	/// a step into as it stands (<see cref="CMovementRules.MayStep"/>), round the compass from the north by the east.
	/// None for air units.
	/// </summary>
	public static List<CProvince> Destinations(CGameState state, CCountry country, IReadOnlyList<CUnit> units)
	{
		var found = new List<(CProvince Province, int Turn)>();
		if (units.Count == 0 || BranchOf(units[0]) == EUnitBranch.Air || units[0].Location <= 0
			|| units[0].Location >= state.Provinces.Count)
		{
			return new List<CProvince>();
		}
		CProvince here = state.Province(units[0].Location);
		foreach (CProvinceEdge edge in here.Edges)
		{
			if (edge.To <= 0 || edge.To >= state.Provinces.Count || found.Exists(entry => entry.Province.Id == edge.To))
			{
				continue;
			}
			CProvince there = state.Province(edge.To);
			foreach (CUnit unit in units)
			{
				if (CMovementRules.MayStep(state, country, unit, here, there, edge))
				{
					// A bearing is in thousandths of a turn, west nought and north a quarter.
					found.Add((there, ((edge.Bearing - 250) % 1000 + 1000) % 1000));
					break;
				}
			}
		}
		var provinces = new List<CProvince>();
		while (found.Count > 0)
		{
			int next = 0;
			for (int index = 1; index < found.Count; index++)
			{
				if (found[index].Turn < found[next].Turn)
				{
					next = index;
				}
			}
			provinces.Add(found[next].Province);
			found.RemoveAt(next);
		}
		return provinces;
	}

	/// <summary>
	/// Whether so many units of the template may be formed of these units (section 3): they may be restructured; every
	/// place asks for a type of their branch that may be moved, or - land units alone - for a group; a division's template
	/// is no larger than a division may be; there is enough for that many; and a province to send them to after is a
	/// neighbour (<see cref="IsNeighbour"/>).
	/// </summary>
	public static bool MayForm(CGameState state, CCountry country, IReadOnlyList<CUnit> units,
		IReadOnlyList<CRestructureSlot> slots, int count, int destination = 0)
	{
		if (count < 1 || slots.Count == 0 || !MayRestructure(state, units) || units[0].Owner != country.Tag)
		{
			return false;
		}
		if (destination != 0 && !IsNeighbour(state, units, destination))
		{
			return false;
		}
		EUnitBranch branch = BranchOf(units[0]);
		foreach (CRestructureSlot slot in slots)
		{
			if (slot.Type is { } type ? type.Branch != branch || !CUnitAvailability.IsBuildableType(type)
				: branch != EUnitBranch.Land || slot.Group.Length == 0)
			{
				return false;
			}
		}
		if (branch == EUnitBranch.Land && slots.Count > CUnitAvailability.MostBrigades(state, country))
		{
			return false;
		}
		return count <= Most(units, slots);
	}

	/// <summary>Whether a selected unit may end as one of the template's: a division, a fleet or an air unit holding nothing that has to stay in it.</summary>
	private static bool MayHost(CUnit unit)
	{
		if (unit.Kind < EUnitKind.Division)
		{
			return false;
		}
		foreach (CSubUnit subUnit in unit.SubUnits)
		{
			if (!IsMovable(unit, subUnit))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>How many of the template's places a unit's own brigades fill: each type's places first, then each group's from what is left of the group.</summary>
	private static int Fit(CUnit unit, List<(CSubUnitType Type, int Each)> types, List<(string Group, int Each)> groups)
	{
		int fit = 0;
		var spare = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (CSubUnit subUnit in unit.SubUnits)
		{
			if (subUnit.Type.UnitGroup.Length != 0)
			{
				spare[subUnit.Type.UnitGroup] = spare.GetValueOrDefault(subUnit.Type.UnitGroup) + 1;
			}
		}
		foreach ((CSubUnitType type, int each) in types)
		{
			int own = 0;
			foreach (CSubUnit subUnit in unit.SubUnits)
			{
				own += ReferenceEquals(subUnit.Type, type) ? 1 : 0;
			}
			int used = Math.Min(own, each);
			fit += used;
			if (type.UnitGroup.Length != 0)
			{
				spare[type.UnitGroup] = spare.GetValueOrDefault(type.UnitGroup) - used;
			}
		}
		foreach ((string group, int each) in groups)
		{
			fit += Math.Min(Math.Max(spare.GetValueOrDefault(group), 0), each);
		}
		return fit;
	}

	/// <summary>One brigade that may be moved, where it stands, and where the plan puts it.</summary>
	private sealed class CEntry
	{
		public CEntry(CSubUnit subUnit, CUnit unit)
		{
			SubUnit = subUnit;
			Unit = unit;
		}

		public CSubUnit SubUnit { get; }

		public CUnit Unit { get; }

		/// <summary>Whether its unit is one of the template's.</summary>
		public bool InTemplateUnit { get; set; }

		/// <summary>The template unit it is for, by its place among them; -1 for none.</summary>
		public int For { get; set; } = -1;

		/// <summary>Kept by its own unit for a group's place, and so the last to be taken for a type's place elsewhere.</summary>
		public bool IsHeld { get; set; }
	}

	/// <summary>
	/// The plan (section 4), for units and a template that <see cref="MayForm"/> passes:
	/// <list type="number">
	/// <item>The template's units are the selected units that may be one and already hold the most of it, the earlier
	/// selected of equals; a unit is made for each the selection has too few for.</item>
	/// <item>Each of them keeps what it holds of the template: for a type's places its own of the type, then for a group's
	/// places its own of the group.</item>
	/// <item>A type's places still open are filled from what the other template units do not need, then from the other
	/// selected units, and last from what a template unit kept for a group; then the groups' places the same way.</item>
	/// <item>What a template unit holds beyond the template goes to the first other selected division, fleet or air unit
	/// with room, and where none has room into units made for it. Everything else stays where it is.</item>
	/// </list>
	/// </summary>
	public static CRestructurePlan Plan(CGameState state, CCountry country, IReadOnlyList<CUnit> units,
		IReadOnlyList<CRestructureSlot> slots, int count)
	{
		var types = new List<(CSubUnitType Type, int Each)>();
		var groups = new List<(string Group, int Each)>();
		foreach (CRestructureSlot slot in slots)
		{
			if (slot.Type is { } type)
			{
				int at = types.FindIndex(entry => ReferenceEquals(entry.Type, type));
				if (at < 0)
				{
					types.Add((type, 1));
				}
				else
				{
					types[at] = (type, types[at].Each + 1);
				}
			}
			else
			{
				int at = groups.FindIndex(entry => entry.Group.Equals(slot.Group, StringComparison.OrdinalIgnoreCase));
				if (at < 0)
				{
					groups.Add((slot.Group, 1));
				}
				else
				{
					groups[at] = (slot.Group, groups[at].Each + 1);
				}
			}
		}

		// 1. The template's units: the best fitting, the earlier of equals.
		var hosts = new List<CUnit?>();
		var candidates = new List<(CUnit Unit, int Fit)>();
		foreach (CUnit unit in units)
		{
			if (MayHost(unit))
			{
				candidates.Add((unit, Fit(unit, types, groups)));
			}
		}
		while (hosts.Count < count && candidates.Count > 0)
		{
			int best = 0;
			for (int index = 1; index < candidates.Count; index++)
			{
				if (candidates[index].Fit > candidates[best].Fit)
				{
					best = index;
				}
			}
			hosts.Add(candidates[best].Unit);
			candidates.RemoveAt(best);
		}
		while (hosts.Count < count)
		{
			hosts.Add(null);
		}

		var entries = new List<CEntry>();
		foreach (CUnit unit in units)
		{
			bool inTemplateUnit = hosts.Contains(unit);
			foreach (CSubUnit subUnit in unit.SubUnits)
			{
				if (IsMovable(unit, subUnit))
				{
					entries.Add(new CEntry(subUnit, unit) { InTemplateUnit = inTemplateUnit });
				}
			}
		}

		// 2. What each keeps: its own of each type, then its own of each group.
		var openTypes = new int[count, types.Count];
		var openGroups = new int[count, groups.Count];
		for (int host = 0; host < count; host++)
		{
			for (int index = 0; index < types.Count; index++)
			{
				openTypes[host, index] = types[index].Each;
				foreach (CEntry entry in entries)
				{
					if (openTypes[host, index] > 0 && entry.For < 0 && hosts[host] is { } unit && ReferenceEquals(entry.Unit, unit)
						&& ReferenceEquals(entry.SubUnit.Type, types[index].Type))
					{
						entry.For = host;
						openTypes[host, index]--;
					}
				}
			}
		}
		for (int host = 0; host < count; host++)
		{
			for (int index = 0; index < groups.Count; index++)
			{
				openGroups[host, index] = groups[index].Each;
				foreach (CEntry entry in entries)
				{
					if (openGroups[host, index] > 0 && entry.For < 0 && hosts[host] is { } unit && ReferenceEquals(entry.Unit, unit)
						&& IsOfGroup(entry, groups[index].Group))
					{
						entry.For = host;
						entry.IsHeld = true;
						openGroups[host, index]--;
					}
				}
			}
		}

		// 3. The places still open: a type's, then a group's.
		for (int host = 0; host < count; host++)
		{
			for (int index = 0; index < types.Count; index++)
			{
				while (openTypes[host, index] > 0)
				{
					CSubUnitType type = types[index].Type;
					CEntry? found = Free(entries, entry => ReferenceEquals(entry.SubUnit.Type, type));
					if (found is null)
					{
						// What a template unit kept for a group's place: that place is opened again and filled below.
						found = entries.Find(entry => entry.IsHeld && ReferenceEquals(entry.SubUnit.Type, type));
						if (found is null)
						{
							break;
						}
						CEntry held = found;
						openGroups[held.For, groups.FindIndex(asked => IsOfGroup(held, asked.Group))]++;
						held.IsHeld = false;
					}
					found.For = host;
					openTypes[host, index]--;
				}
			}
		}
		for (int host = 0; host < count; host++)
		{
			for (int index = 0; index < groups.Count; index++)
			{
				while (openGroups[host, index] > 0)
				{
					string group = groups[index].Group;
					if (Free(entries, entry => IsOfGroup(entry, group)) is not { } found)
					{
						break;
					}
					found.For = host;
					openGroups[host, index]--;
				}
			}
		}

		var plan = new CRestructurePlan { Formed = count };
		var takers = new Dictionary<CUnit, CRestructurePlanUnit>();
		for (int host = 0; host < count; host++)
		{
			var planned = new CRestructurePlanUnit(hosts[host], isTemplate: true);
			foreach (CEntry entry in entries)
			{
				if (entry.For == host && !ReferenceEquals(entry.Unit, hosts[host]))
				{
					planned.Takes.Add(entry.SubUnit);
				}
			}
			if (hosts[host] is { } kept)
			{
				plan.Kept.Add(kept);
				takers[kept] = planned;
			}
			if (planned.Takes.Count > 0)
			{
				plan.Units.Add(planned);
			}
		}

		// 4. What the template's units hold beyond it: to the first other unit with room, else into units made for it.
		bool land = BranchOf(units[0]) == EUnitBranch.Land;
		int most = land ? CUnitAvailability.MostBrigades(state, country) : int.MaxValue;
		var after = new Dictionary<CUnit, int>();
		foreach (CUnit unit in units)
		{
			after[unit] = unit.SubUnits.Count;
		}
		foreach (CEntry entry in entries)
		{
			if (entry.For >= 0 ? !ReferenceEquals(entry.Unit, hosts[entry.For]) : entry.InTemplateUnit)
			{
				after[entry.Unit]--;
			}
		}
		CRestructurePlanUnit? made = null;
		foreach (CEntry entry in entries)
		{
			if (entry.For >= 0 || !entry.InTemplateUnit)
			{
				continue;
			}
			CRestructurePlanUnit? into = null;
			foreach (CUnit unit in units)
			{
				if (unit.Kind >= EUnitKind.Division && !hosts.Contains(unit) && after[unit] < most)
				{
					if (!takers.TryGetValue(unit, out into))
					{
						into = new CRestructurePlanUnit(unit, isTemplate: false);
						takers[unit] = into;
						plan.Units.Add(into);
					}
					after[unit]++;
					break;
				}
			}
			if (into is null)
			{
				if (made is null || made.Takes.Count >= most)
				{
					made = new CRestructurePlanUnit(null, isTemplate: false);
					plan.Units.Add(made);
				}
				into = made;
			}
			into.Takes.Add(entry.SubUnit);
		}

		foreach (CRestructurePlanUnit planned in plan.Units)
		{
			plan.Moved += planned.Takes.Count;
			plan.Made += planned.Unit is null ? 1 : 0;
			plan.MadeOfTemplate += planned.Unit is null && planned.IsTemplate ? 1 : 0;
			if (planned.Unit is { } taker && planned.IsTemplate)
			{
				after[taker] += planned.Takes.Count;
			}
		}
		foreach (CUnit unit in units)
		{
			plan.Emptied += unit.SubUnits.Count > 0 && after[unit] == 0 ? 1 : 0;
		}
		plan.LeftOver = entries.Count - count * slots.Count;
		return plan;
	}

	private static bool IsOfGroup(CEntry entry, string group)
	{
		return entry.SubUnit.Type.UnitGroup.Equals(group, StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>
	/// The first brigade no template unit has that passes a test: of those standing in a template's unit first, which
	/// would have to leave it anyway, then of the others - each in the order of the selection.
	/// </summary>
	private static CEntry? Free(List<CEntry> entries, Predicate<CEntry> passes)
	{
		return entries.Find(entry => entry.For < 0 && entry.InTemplateUnit && passes(entry))
			?? entries.Find(entry => entry.For < 0 && !entry.InTemplateUnit && passes(entry));
	}

	/// <summary>
	/// Carries a plan out (section 5). A unit is made for each the plan has none for: of the selection's kind, where the
	/// units stand, under the commander of the unit its first brigade comes from - under that unit where it is a
	/// headquarters - if he may take it, or aboard the carrier the units are aboard. Every brigade is moved as the
	/// reorganise window moves one: it joins its unit among the others by priority. Then, as that window's move has it: a
	/// unit made is named for its first brigade; a selected unit left with nothing goes, and a division left with one
	/// brigade loses its leader; a unit that took something and has no leader is given the best where its country chooses
	/// its own and it is not a lone land brigade; and a unit made, or one that took its only brigade, looks for a battle
	/// where it stands. Nothing is tested here. It answers the template's units: the selected units kept as such, then
	/// the units made for it.
	/// </summary>
	public static List<CUnit> Apply(CGameState state, CCountry country, IReadOnlyList<CUnit> units, CRestructurePlan plan)
	{
		CUnit first = units[0];
		var gave = new HashSet<CUnit>();
		var took = new List<CUnit>();
		var made = new List<CUnit>();
		var formed = new List<CUnit>(plan.Kept);
		foreach (CRestructurePlanUnit planned in plan.Units)
		{
			if (planned.Takes.Count == 0)
			{
				continue;
			}
			CUnit? into = planned.Unit;
			if (into is null)
			{
				CUnit from = planned.Takes[0].Unit!;
				into = new CUnit(first.Kind < EUnitKind.Division ? EUnitKind.Division : first.Kind, country.Tag)
				{
					Id = ++state.LastUnitId,
					Location = first.Location,
					Base = from.Base,
				};
				country.Units.Add(into);
				COutlinerLayout.Join(country, from, into);
				if (first.CarriedBy is { } ship)
				{
					CCarriers.BaseOn(state, into, ship);
				}
				else if ((from.Kind < EUnitKind.Division ? from : from.Parent) is { IsRemoved: false } commander
					&& CDeployment.MayTakeSubordinate(state, commander, into))
				{
					CAgentUnits.Attach(state, into, commander);
				}
				made.Add(into);
				if (planned.IsTemplate)
				{
					formed.Add(into);
				}
			}
			foreach (CSubUnit subUnit in planned.Takes)
			{
				CUnit source = subUnit.Unit!;
				source.SubUnits.Remove(subUnit);
				into.AddSubUnit(subUnit);
				subUnit.Unit = into;
				gave.Add(source);
			}
			took.Add(into);
		}
		foreach (CUnit unit in made)
		{
			unit.Name = CUnitNames.ForKind(state, country, unit.Kind, unit.SubUnits[0].Type);
			CUnitNames.Register(country, unit.Name);
		}
		// The units that gave, in the order of the selection: an emptied one goes - and its leader is free for the next.
		foreach (CUnit unit in units)
		{
			if (!gave.Contains(unit))
			{
				continue;
			}
			if (unit.SubUnits.Count == 0)
			{
				if (unit.UpgradeLines.Count == 0)
				{
					CCombatRetreat.RemoveFromGame(state, unit, EUnitRemoval.Disbanded);
				}
				else
				{
					CLeaders.SetLeader(state, unit, null, false, false);
				}
			}
			else if (unit.Kind == EUnitKind.Division && unit.SubUnits.Count == 1)
			{
				CLeaders.SetLeader(state, unit, null, false, false);
			}
			if (unit.Kind == EUnitKind.Navy && !unit.IsRemoved)
			{
				CTransport.CheckOverload(state, unit);
			}
		}
		foreach (CUnit unit in took)
		{
			if (country.AutoAssignLeaders && unit.Leader is null && !unit.IsRemoved
				&& !(unit.Kind <= EUnitKind.Division && unit.SubUnits.Count == 1))
			{
				CLeaders.AssignBest(state, country, unit);
			}
		}
		// Units were made and taken out, so who stands where is made again at the next look.
		state.ForgetPositions();
		foreach (CUnit unit in took)
		{
			if (!unit.IsRemoved && (made.Contains(unit) || unit.SubUnits.Count == 1))
			{
				CCombats.CheckForCombat(state, unit, unit.Location);
			}
		}
		return formed;
	}
}
