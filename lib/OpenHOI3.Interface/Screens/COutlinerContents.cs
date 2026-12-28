using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Ai;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Transport;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the outliner lists: each switched-on section that has anything, in the sections' order, its title first and
/// then its rows - the player's battles, units with the trees of those expanded, allied objectives and bombings. See
/// <c>docs/mechanics/outliner.md</c>, section 2.
/// </summary>
public static class COutlinerContents
{
	/// <summary>
	/// The rows, in order. <paramref name="expanded"/> answers whether a unit's row has its subordinates shown under
	/// it: the client's, every unit collapsed to begin with. <paramref name="arranged"/> is an enhanced game's: the fleets
	/// and the air units in the player's own order and groups (section 10), which go before the order of battle (section 2.1).
	/// </summary>
	public static List<COutlinerRow> Gather(CGameState state, CCountryTag player, ICollection<EOutlinerSection> wanted,
		Func<COutlinerRow, bool> expanded, bool arranged = false)
	{
		var rows = new List<COutlinerRow>();
		if (state.Country(player) is not { } country)
		{
			return rows;
		}
		var bySection = new Dictionary<EOutlinerSection, List<COutlinerRow>>();
		foreach (EOutlinerSection section in Enum.GetValues<EOutlinerSection>())
		{
			bySection[section] = new List<COutlinerRow>();
		}
		GatherCombats(country, bySection);
		var titles = new Dictionary<EOutlinerSection, COutlinerRow>();
		if (!arranged && InHierarchy(state))
		{
			GatherHierarchy(country, bySection, expanded);
		}
		else
		{
			GatherUnits(country, bySection, expanded, arranged ? titles : null);
		}
		GatherObjectives(state, player, bySection[EOutlinerSection.AlliedObjectives]);
		foreach (EOutlinerSection section in Enum.GetValues<EOutlinerSection>())
		{
			List<COutlinerRow> held = bySection[section];
			COutlinerRow? title = titles.GetValueOrDefault(section);
			if (!wanted.Contains(section) || held.Count == 0 && title is null)
			{
				continue;
			}
			rows.Add(title ?? new COutlinerRow(section, IsTitle: true));
			rows.AddRange(held);
		}
		return rows;
	}

	/// <summary>Whether the fleets' and the air units' sections go by the order of battle: an enhanced game's choice.</summary>
	public static bool InHierarchy(CGameState state) => state.Rules.Chooses(EChoice.OutlinerHierarchy);

	/// <summary>Every battle and bombing a unit of the player's is in, once each, in the order met.</summary>
	private static void GatherCombats(CCountry country, Dictionary<EOutlinerSection, List<COutlinerRow>> bySection)
	{
		var seen = new HashSet<CCombat>();
		foreach (CUnit unit in country.AllUnits())
		{
			foreach (CCombat combat in unit.Combats)
			{
				EOutlinerSection? section = combat.Kind switch
				{
					ECombatKind.Land => EOutlinerSection.LandCombat,
					ECombatKind.Naval => EOutlinerSection.NavalCombat,
					ECombatKind.Air => EOutlinerSection.AirCombat,
					_ => null,
				};
				if (section is { } kind && seen.Add(combat))
				{
					bySection[kind].Add(new COutlinerRow(kind, Combat: combat, Province: combat.Province));
				}
			}
			// A bombing is ours where the unit of the player's in it is an air unit; whichever side it is on.
			if (unit.Bombing is { } bombing && seen.Add(bombing))
			{
				EOutlinerSection kind = unit.Kind == EUnitKind.Air ? EOutlinerSection.OurBombings : EOutlinerSection.HostileBombing;
				bySection[kind].Add(new COutlinerRow(kind, Combat: bombing, Province: bombing.Province));
			}
		}
	}

	/// <summary>
	/// The units' sections: each root, then the tree under it where expanded. A root is a unit with no superior, or a
	/// fleet or an air unit under a land unit - which is so listed twice.
	/// </summary>
	private static void GatherUnits(CCountry country, Dictionary<EOutlinerSection, List<COutlinerRow>> bySection,
		Func<COutlinerRow, bool> expanded, Dictionary<EOutlinerSection, COutlinerRow>? titles)
	{
		List<CUnit>? fleets = titles is not null ? new() : null;
		List<CUnit>? airUnits = titles is not null ? new() : null;
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.IsRemoved || !IsRoot(unit))
			{
				continue;
			}
			if (SectionOf(unit) is not { } section)
			{
				continue;
			}
			if ((section == EOutlinerSection.NavalUnits ? fleets : section == EOutlinerSection.AirUnits ? airUnits : null) is { } held)
			{
				held.Add(unit);
				continue;
			}
			AddTree(bySection[section], section, unit, 0, expanded);
		}
		if (titles is null)
		{
			return;
		}
		AddSection(EOutlinerSection.NavalUnits, country.NavalLayout, fleets!);
		AddSection(EOutlinerSection.AirUnits, country.AirLayout, airUnits!);

		// A section the player has closed is its title alone.
		void AddSection(EOutlinerSection section, COutlinerLayout layout, List<CUnit> units)
		{
			if (layout.IsOpen)
			{
				if (layout.ByHeadquarters)
				{
					ArrangeByHeadquarters(bySection[section], section, layout, units, expanded);
				}
				else
				{
					Arrange(bySection[section], section, layout, units, expanded);
				}
			}
			// By headquarters with nothing listed it still has the button that goes back to the groups there may be.
			if (units.Count > 0 || bySection[section].Count > 0 || layout.ByHeadquarters && layout.Items.Count > 0)
			{
				titles[section] = new COutlinerRow(section, IsTitle: true, Held: new COutlinerUnits(units), IsClosed: !layout.IsOpen,
					ByHeadquarters: layout.ByHeadquarters);
			}
		}
	}

	/// <summary>
	/// A section in the player's order: his groups, each with its units under it where it is open, and the units in none;
	/// then the units the layout does not name, in the order they come. One it names that is not listed is passed over.
	/// </summary>
	private static void Arrange(List<COutlinerRow> rows, EOutlinerSection section, COutlinerLayout layout, List<CUnit> units,
		Func<COutlinerRow, bool> expanded)
	{
		var left = new Dictionary<int, CUnit>();
		foreach (CUnit unit in units)
		{
			left.TryAdd(unit.Id, unit);
		}
		foreach (COutlinerItem item in layout.Items)
		{
			if (item.Group is not { } group)
			{
				if (left.Remove(item.Unit, out CUnit? alone))
				{
					AddTree(rows, section, alone, 0, expanded);
				}
				continue;
			}
			int title = rows.Count;
			rows.Add(null!);
			var held = new List<CUnit>();
			foreach (int id in group.Units)
			{
				if (!left.Remove(id, out CUnit? unit))
				{
					continue;
				}
				held.Add(unit);
				if (group.IsOpen)
				{
					AddTree(rows, section, unit, 0, expanded, group: group);
				}
			}
			rows[title] = new COutlinerRow(section, Group: group, Held: new COutlinerUnits(held));
		}
		foreach (CUnit unit in units)
		{
			if (left.ContainsKey(unit.Id))
			{
				AddTree(rows, section, unit, 0, expanded);
			}
		}
	}

	/// <summary>
	/// A section by headquarters: each one straight above any of the units, with those under it where it is open, and the
	/// units under none, in the player's order.
	/// </summary>
	private static void ArrangeByHeadquarters(List<COutlinerRow> rows, EOutlinerSection section, COutlinerLayout layout,
		List<CUnit> units, Func<COutlinerRow, bool> expanded)
	{
		var byId = new Dictionary<int, CUnit>();
		foreach (CUnit unit in units)
		{
			byId.TryAdd(unit.Id, unit);
		}
		foreach (COutlinerItem item in layout.Headquarters.UnderHeadquarters(units))
		{
			if (item.Group is not { } group)
			{
				AddTree(rows, section, byId[item.Unit], 0, expanded);
				continue;
			}
			List<CUnit> held = group.Units.ConvertAll(id => byId[id]);
			CUnit headquarters = COutlinerLayout.HeadquartersOf(held[0])!;
			rows.Add(new COutlinerRow(section, Held: new COutlinerUnits(held), IsClosed: !group.IsOpen, Headquarters: headquarters));
			if (group.IsOpen)
			{
				held.ForEach(unit => AddTree(rows, section, unit, 0, expanded, headquarters: headquarters));
			}
		}
	}

	private static bool IsRoot(CUnit unit)
	{
		if (unit.Parent is not { } parent)
		{
			return true;
		}
		return unit.Kind is EUnitKind.Navy or EUnitKind.Air && parent.Kind is not (EUnitKind.Navy or EUnitKind.Air);
	}

	/// <summary>
	/// The section a unit is itself an entry of, its commander aside; none for an air unit whose base is a carrier, which is
	/// the carrier's and not listed on its own.
	/// </summary>
	private static EOutlinerSection? SectionOf(CUnit unit) => unit.Kind switch
	{
		EUnitKind.Navy => EOutlinerSection.NavalUnits,
		EUnitKind.Air when unit.CarriedBy is not null && CCarriers.IsCarrierAirGroup(unit) => null,
		EUnitKind.Air => EOutlinerSection.AirUnits,
		_ => EOutlinerSection.LandUnits,
	};

	/// <summary>
	/// The units' sections by the order of battle, all three: the land section as ever, and the other two each the
	/// top-level units that have a fleet, or an air unit, somewhere under them or are one (outliner.md, section 2.1).
	/// </summary>
	private static void GatherHierarchy(CCountry country, Dictionary<EOutlinerSection, List<COutlinerRow>> bySection,
		Func<COutlinerRow, bool> expanded)
	{
		var naval = new HashSet<CUnit>();
		var air = new HashSet<CUnit>();
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.IsRemoved || unit.Kind is not (EUnitKind.Navy or EUnitKind.Air) || SectionOf(unit) is not { } section)
			{
				continue;
			}
			// Up the chain until a unit is met that another below it has brought in already.
			HashSet<CUnit> leading = section == EOutlinerSection.NavalUnits ? naval : air;
			for (CUnit? at = unit; at is not null && leading.Add(at); at = at.Parent)
			{
			}
		}
		foreach (CUnit unit in country.Units)
		{
			if (unit.IsRemoved)
			{
				continue;
			}
			if (SectionOf(unit) == EOutlinerSection.LandUnits)
			{
				AddTree(bySection[EOutlinerSection.LandUnits], EOutlinerSection.LandUnits, unit, 0, expanded, null);
			}
			if (naval.Contains(unit))
			{
				AddTree(bySection[EOutlinerSection.NavalUnits], EOutlinerSection.NavalUnits, unit, 0, expanded, naval);
			}
			if (air.Contains(unit))
			{
				AddTree(bySection[EOutlinerSection.AirUnits], EOutlinerSection.AirUnits, unit, 0, expanded, air);
			}
		}
	}

	/// <summary>
	/// A unit and, where it is expanded, those under it, depth first. With <paramref name="leading"/> a headquarters shows
	/// only those of its subordinates that are in it; what a fleet carries is always the fleet's to show.
	/// </summary>
	private static void AddTree(List<COutlinerRow> rows, EOutlinerSection section, CUnit unit, int depth,
		Func<COutlinerRow, bool> expanded, HashSet<CUnit>? leading = null,
		COutlinerGroup? group = null, CUnit? headquarters = null)
	{
		var row = new COutlinerRow(section, Unit: unit, Depth: depth, Group: group, Headquarters: headquarters);
		rows.Add(row);
		if (!expanded(row))
		{
			return;
		}
		HashSet<CUnit>? shown = unit.Kind is EUnitKind.Navy or EUnitKind.Air ? null : leading;
		foreach (CUnit child in unit.Children)
		{
			if (!child.IsRemoved && (shown is null || shown.Contains(child)))
			{
				AddTree(rows, section, child, depth + 1, expanded, leading, group, headquarters);
			}
		}
	}

	/// <summary>
	/// How many ships, or wings, a headquarters' row counts in the fleets' or the air units' section: those of every unit
	/// under it that the section lists.
	/// </summary>
	public static int CountUnder(CUnit unit, EOutlinerSection section)
	{
		int count = unit.Kind is EUnitKind.Navy or EUnitKind.Air && SectionOf(unit) == section ? unit.SubUnits.Count : 0;
		foreach (CUnit child in unit.Children)
		{
			if (!child.IsRemoved)
			{
				count += CountUnder(child, section);
			}
		}
		return count;
	}

	/// <summary>
	/// One row a record: first what the player was asked, then what it asked - an emptied record of the first kind among
	/// them, as the original keeps one (provinceview.md, section 6).
	/// </summary>
	private static void GatherObjectives(CGameState state, CCountryTag player, List<COutlinerRow> rows)
	{
		foreach (CAlliedObjective record in state.AlliedObjectives.RecordsAskedOf(player))
		{
			rows.Add(new COutlinerRow(EOutlinerSection.AlliedObjectives, Province: record.Province, AskedOfPlayer: true));
		}
		foreach (CAlliedObjective record in state.AlliedObjectives.RecordsAsking(player))
		{
			rows.Add(new COutlinerRow(EOutlinerSection.AlliedObjectives, Province: record.Province));
		}
	}
}
