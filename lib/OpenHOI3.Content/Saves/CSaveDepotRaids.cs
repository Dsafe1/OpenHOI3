using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The port strikes going on that have hit ships in the stockpile of units, an enhanced save's: one block for each, with
/// whose depot, where, the bombers' countries and each ship hit with its strength before the first hit and after the last. One
/// that is over has been told of and is not kept, as an open event is not. See <c>docs/mechanics/savegame.md</c>, section 35.
/// </summary>
public static class CSaveDepotRaids
{
	public const string Key = "openhoi_depot_raid";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (!state.Rules.Enhanced)
		{
			return;
		}
		foreach (CDepotRaid raid in state.DepotRaids)
		{
			if (raid.IsOver)
			{
				continue;
			}
			writer.Begin(Key);
			writer.Quoted("tag", raid.Country.Value);
			writer.Int("location", raid.Province);
			foreach (CCountryTag attacker in raid.Attackers)
			{
				writer.Quoted("attacker", attacker.Value);
			}
			foreach (CDepotRaidHit hit in raid.Hits)
			{
				writer.Begin("ship");
				writer.IdPair("id", CSaveUnitWriter.Pair(state, hit.Ship.Id));
				writer.Fixed("before", hit.Before);
				writer.Fixed("after", hit.After);
				writer.End();
			}
			writer.End();
		}
	}

	/// <summary>One block, its ships found in the stockpile or among those sunk; what is unknown is reported and left out.</summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveIds ids, CSaveReport report)
	{
		int province = (int)CSaveValues.Whole(node, "location");
		if (!CCountryTag.TryParse(node.Get("tag")?.Value?.Trim('"') ?? "", out CCountryTag tag) || state.Country(tag) is not { } country
			|| state.Province(province).Id == 0)
		{
			report.Unread("top", $"{Key}, of no country or province known");
			return;
		}
		var raid = new CDepotRaid(tag, province);
		foreach (ClausewitzNode entry in node.Children)
		{
			if (entry.Key == "attacker" && CCountryTag.TryParse(entry.Value?.Trim('"') ?? "", out CCountryTag attacker))
			{
				raid.Attackers.Add(attacker);
			}
			else if (entry.Key == "ship" && entry.IsBlock)
			{
				int id = ids.Of(entry.Get("id"));
				if ((Stored(country, id) ?? CSunkShips.Find(state, id)) is { } ship)
				{
					raid.Hits.Add(new CDepotRaidHit(ship, CSaveValues.Fixed(entry.Get("before")?.Value))
					{
						After = CSaveValues.Fixed(entry.Get("after")?.Value),
					});
				}
				else
				{
					report.Unread(Key, "a ship of no id known, left out");
				}
			}
		}
		if (raid.Hits.Count > 0)
		{
			state.DepotRaids.Add(raid);
		}
	}

	private static CSubUnit? Stored(CCountry country, int id)
	{
		foreach (CUnit unit in country.StoredUnits)
		{
			if (unit.SubUnits.Find(ship => ship.Id == id) is { } found)
			{
				return found;
			}
		}
		return null;
	}
}
