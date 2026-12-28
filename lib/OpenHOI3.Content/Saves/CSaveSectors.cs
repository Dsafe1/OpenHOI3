using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The front sectors of the AI's commands and the days divisions were last given to another theatre, under the choice
/// <c>front_sectors</c>, in an enhanced game's save, both ways (<c>docs/mechanics/sectors.md</c>, section 7): a block of ours at
/// the top. Each <c>sector</c> is a command's number, the day it was last cut and its positions; <c>given</c> is a
/// division's number and the day, one after another. A game without the choice writes nothing.
/// </summary>
public static class CSaveSectors
{
	public const string Key = "openhoi_sectors";

	private const string SectorKey = "sector";

	private const string GivenKey = "given";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (!state.Rules.Chooses(EChoice.FrontSectors))
		{
			return;
		}
		List<CUnit> units = state.Countries.SelectMany(country => country.AllUnits()).Where(unit => !unit.IsRemoved
			&& (unit.Sector is not null || unit.TheatreGivenDay > 0)).OrderBy(unit => unit.Id).ToList();
		if (units.Count == 0)
		{
			return;
		}
		writer.Begin(Key);
		foreach (CUnit unit in units)
		{
			if (unit.Sector is { } sector)
			{
				writer.Numbers(SectorKey, new long[] { unit.Id, sector.CutDay }.Concat(sector.Provinces.Select(province => (long)province)));
			}
		}
		List<long> given = units.Where(unit => unit.TheatreGivenDay > 0).SelectMany(unit => new long[] { unit.Id, unit.TheatreGivenDay }).ToList();
		if (given.Count > 0)
		{
			writer.Numbers(GivenKey, given);
		}
		writer.End();
	}

	/// <summary>The block read back, once the units are; a unit that is not there, or a province, is passed over.</summary>
	public static void Read(CGameState state, ClausewitzNode block, IReadOnlyDictionary<int, CUnit> units)
	{
		foreach (ClausewitzNode node in block.Children.Where(child => child.IsBlock))
		{
			List<int> numbers = node.Children.Select(value => (int)CSaveValues.Whole(value.Value)).ToList();
			if (node.Key == SectorKey && numbers.Count >= 2 && units.TryGetValue(numbers[0], out CUnit? command))
			{
				command.Sector = new CSector
				{
					CutDay = numbers[1],
					Provinces = numbers.Skip(2).Where(id => id > 0 && id < state.Provinces.Count).ToList(),
				};
			}
			else if (node.Key == GivenKey)
			{
				for (int at = 0; at + 1 < numbers.Count; at += 2)
				{
					if (units.TryGetValue(numbers[at], out CUnit? division))
					{
						division.TheatreGivenDay = numbers[at + 1];
					}
				}
			}
		}
	}
}
