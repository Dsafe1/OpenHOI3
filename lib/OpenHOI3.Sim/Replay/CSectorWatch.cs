using System.Collections.Generic;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Replay;

/// <summary>
/// Watches, for a recording, what the AI keeps on the units under the choice <c>front_sectors</c> - each command's sector
/// and the day a division was last given to another theatre - and keeps a <see cref="CSetSectorsCommand"/> with the step
/// that changed any. The hour reads neither, but a save holds both, so one written from a game played back, or by a
/// machine that follows another's, would lack them (<c>docs/replay.md</c>, section 3). Unlike <see cref="CAiMarks"/> it
/// remembers from step to step what it kept last, so that a step costs one walk of the units and keeps only what moved.
/// </summary>
internal sealed class CSectorWatch
{
	private readonly Dictionary<int, ulong> _kept = new();
	private bool _begun;

	/// <summary>Before a step: the first time, what the units hold as the recording begins, which its start holds too.</summary>
	public void Begin(CGameState state)
	{
		if (!_begun && state.Rules.Chooses(EChoice.FrontSectors))
		{
			_begun = true;
			Changed(state);
		}
	}

	/// <summary>After a step: the units whose sector or day is no longer what was last kept, as the command that sets them.</summary>
	public void KeepChanged(CGameState state, List<CCommand> done)
	{
		if (_begun && Changed(state) is { Count: > 0 } changed)
		{
			done.Add(new CSetSectorsCommand(changed));
		}
	}

	private List<CUnit> Changed(CGameState state)
	{
		var changed = new List<CUnit>();
		foreach (CCountry country in state.Countries)
		{
			foreach (CUnit unit in country.AllUnits())
			{
				if (unit.Sector is null && unit.TheatreGivenDay == 0)
				{
					// Let go of, where it had one.
					if (_kept.Remove(unit.Id))
					{
						changed.Add(unit);
					}
					continue;
				}
				ulong mark = Of(unit);
				if (!_kept.TryGetValue(unit.Id, out ulong before) || before != mark)
				{
					_kept[unit.Id] = mark;
					changed.Add(unit);
				}
			}
		}
		return changed;
	}

	private static ulong Of(CUnit unit)
	{
		var hash = new CHasher();
		hash.Add(unit.TheatreGivenDay);
		hash.Add(unit.Sector is not null);
		if (unit.Sector is { } sector)
		{
			hash.Add(sector.CutDay);
			foreach (int province in sector.Provinces)
			{
				hash.Add(province);
			}
		}
		return hash.Value;
	}
}
