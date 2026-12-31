using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// What the AI keeps on some units under the choice <c>front_sectors</c>: each one's sector, and the day it was last given
/// to another theatre. Never posted: a recording keeps one with the step of the AI's that changed any
/// (<see cref="Replay.CSectorWatch"/>), and a game playing the step back, which runs none of the AI, takes them from it, so
/// that a save written from it holds them (<c>docs/mechanics/sectors.md</c>, section 7).
/// </summary>
public sealed class CSetSectorsCommand : CCommand
{
	private readonly List<int> _units;
	private readonly List<int> _givenDays;

	/// <summary>The day each one's sector was last cut, or -1 for a unit with no sector.</summary>
	private readonly List<int> _cutDays;
	private readonly List<List<int>> _provinces;

	public CSetSectorsCommand(IReadOnlyList<CUnit> units)
	{
		_units = units.Select(unit => unit.Id).ToList();
		_givenDays = units.Select(unit => unit.TheatreGivenDay).ToList();
		_cutDays = units.Select(unit => unit.Sector?.CutDay ?? -1).ToList();
		_provinces = units.Select(unit => new List<int>(unit.Sector?.Provinces ?? new List<int>())).ToList();
	}

	public override void Execute(CGameState state)
	{
		Dictionary<int, int> places = Enumerable.Range(0, _units.Count).ToDictionary(at => _units[at]);
		foreach (CUnit unit in state.Countries.SelectMany(country => country.AllUnits()))
		{
			if (places.TryGetValue(unit.Id, out int at))
			{
				unit.TheatreGivenDay = _givenDays[at];
				unit.Sector = _cutDays[at] < 0 ? null : new CSector { CutDay = _cutDays[at], Provinces = new List<int>(_provinces[at]) };
			}
		}
	}
}
