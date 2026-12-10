using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours: what the map's counters and buildings are made from, worked out once from the game as it stood after some
/// command had run - on the hours' own thread after the hours beside the frame, while the game is still the worker's
/// (<c>CSimulation.AfterHoursBeside</c>) - and handed to the frame as plain data. The frame takes it only where nothing
/// has run since and it was made for the same player and names, so what it draws is what it would have worked out itself
/// (<c>docs/mechanics/mapunits.md</c>, section 3; <c>docs/performance.md</c>, section 20).
/// </summary>
public sealed class CMapUnitsRead
{
	private CMapUnitsRead(CGameState state, long executed, CCountryTag? player, bool showUnitNames, List<CMapStack> stacks,
		List<CMapBuilding> buildings, List<CMapCapital> capitals)
	{
		State = state;
		Executed = executed;
		Player = player;
		ShowUnitNames = showUnitNames;
		Stacks = stacks;
		Buildings = buildings;
		Capitals = capitals;
	}

	/// <summary>The game it was read from.</summary>
	public CGameState State { get; }

	/// <summary>How many commands that game had run when it was read (<c>CSimulation.Executed</c>).</summary>
	public long Executed { get; }

	/// <summary>Whose eyes it was read with.</summary>
	public CCountryTag? Player { get; }

	/// <summary>The player's <c>show_unit_names</c> it was read with.</summary>
	public bool ShowUnitNames { get; }

	/// <summary>Every stack the player may see (<see cref="CMapCounters.Build"/>), in the order of their kinds.</summary>
	public List<CMapStack> Stacks { get; }

	/// <summary>The buildings on the map (<see cref="CMapBuildings.Build(CGameState, CMap, CCountryTag?)"/>).</summary>
	public List<CMapBuilding> Buildings { get; }

	/// <summary>The capitals' markers (<see cref="CMapCapitals.Build(CGameState, CMap)"/>).</summary>
	public List<CMapCapital> Capitals { get; }

	/// <summary>Reads the game: it may only read, and nothing may change the game while it does.</summary>
	public static CMapUnitsRead Read(CGameState state, CMap map, long executed, CCountryTag? player, bool showUnitNames)
	{
		// In the original's order of a province's stacks - standing, moving, a battle's two sides, air - so that one drawn
		// over another is drawn later and is the one a click there finds.
		List<CMapStack> stacks = CMapCounters.Build(state, player, showUnitNames).OrderBy(stack => stack.Kind).ToList();
		return new CMapUnitsRead(state, executed, player, showUnitNames, stacks, CMapBuildings.Build(state, map, player),
			CMapCapitals.Build(state, map));
	}

	/// <summary>Whether it stands for that game as it is now, seen by that player with those names.</summary>
	public bool Fits(CGameState state, long executed, CCountryTag? player, bool showUnitNames)
	{
		return ReferenceEquals(State, state) && Executed == executed && Player == player && ShowUnitNames == showUnitNames;
	}
}
