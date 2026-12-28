using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// How far a place is from a command's home, in the game's kilometres: from the nearest position of its sector. One with
/// none is at home everywhere: gathered about its own middle, which moves with every division, it would never settle. What says which division goes to a place, on the line and off it. See
/// <c>docs/mechanics/sectors.md</c>, section 5.
/// </summary>
public sealed class CSectorHomes
{
	private readonly CGameState _state;

	private readonly CUnit _top;

	private readonly Dictionary<CUnit, List<(long X, long Y)>> _homes = new();

	private readonly Dictionary<(CUnit Command, int Province), long> _distances = new();

	public CSectorHomes(CGameState state, CUnit top)
	{
		_state = state;
		_top = top;
	}

	/// <summary>Nought for a division under no command below the agent's headquarters, or one with no sector.</summary>
	public long Distance(CUnit unit, int province)
	{
		if (unit.Parent is not { } command || ReferenceEquals(command, _top))
		{
			return 0;
		}
		if (_distances.TryGetValue((command, province), out long known))
		{
			return known;
		}
		CProvince place = _state.Province(province);
		long least = long.MaxValue;
		foreach ((long, long) home in Home(command))
		{
			least = Math.Min(least, CStickyCorps.Between(_state, home, (place.CentreX, place.CentreY)));
		}
		return _distances[(command, province)] = least == long.MaxValue ? 0 : least;
	}

	private List<(long X, long Y)> Home(CUnit command)
	{
		if (_homes.TryGetValue(command, out List<(long X, long Y)>? home))
		{
			return home;
		}
		home = new List<(long X, long Y)>();
		foreach (CUnit below in command.WithAllBelow())
		{
			foreach (int province in below.Sector?.Provinces ?? new List<int>())
			{
				home.Add((_state.Province(province).CentreX, _state.Province(province).CentreY));
			}
		}
		return _homes[command] = home;
	}
}
