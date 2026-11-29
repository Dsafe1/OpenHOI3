using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Ai;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The allied objectives, as the original's top level keeps them: <c>allied_objectives</c>, whole numbers three to an
/// objective - the province, who asked and the asked country, a country by its number among the countries plus one -
/// written from the asked side's records alone, country by country in the countries' order, record by record and asker
/// by asker; not written where there are none. Read back by asking each in turn, so the askers' own lists are made
/// again in that order and an emptied record is gone. See <c>docs/mechanics/savegame.md</c>, section 25.
/// </summary>
public static class CSaveAlliedObjectives
{
	public const string Key = "allied_objectives";

	/// <summary>The key, after the three graph histories and before the strategic warfare.</summary>
	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		var numbers = new List<long>();
		foreach (CCountry country in state.Countries)
		{
			foreach (CAlliedObjective record in state.AlliedObjectives.RecordsAskedOf(country.Tag))
			{
				foreach (CCountryTag requester in record.Countries)
				{
					numbers.Add(record.Province);
					numbers.Add(Number(state, requester));
					numbers.Add(country.Index + 1);
				}
			}
		}
		if (numbers.Count > 0)
		{
			writer.Numbers(Key, numbers);
		}
	}

	/// <summary>Each objective asked again, in the save's order; one naming no country or no province is reported and left out.</summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		List<long> numbers = node.Children.Select(value => CSaveValues.Whole(value.Value)).ToList();
		if (numbers.Count % 3 != 0)
		{
			report.Unread("top", $"{Key}, {numbers.Count} numbers, not a whole number of objectives");
		}
		for (int i = 0; i + 2 < numbers.Count; i += 3)
		{
			long province = numbers[i];
			CCountry? requester = CountryOf(state, numbers[i + 1]);
			CCountry? asked = CountryOf(state, numbers[i + 2]);
			if (requester is null || asked is null || province < 0 || province >= state.Provinces.Count)
			{
				report.Unread("top", $"{Key}, an objective of no country or province known: {province} {numbers[i + 1]} {numbers[i + 2]}");
				continue;
			}
			state.AlliedObjectives.Set(asked.Tag, requester.Tag, (int)province, active: true);
		}
	}

	private static long Number(CGameState state, CCountryTag tag) => (state.Country(tag)?.Index ?? -1) + 1;

	private static CCountry? CountryOf(CGameState state, long number)
	{
		return number >= 1 && number <= state.Countries.Count ? state.Countries[(int)number - 1] : null;
	}
}
