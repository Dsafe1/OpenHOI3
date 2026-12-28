using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The stockpiles of units, an enhanced save's: one <c>openhoi_unit_stockpile</c> block for each country that stores any -
/// its <c>tag</c>, then each stored unit in its order, written as a unit waiting to be placed is. A brigade deployed out of
/// one bears what is left of its own equipment under <c>openhoi_equipment</c>, wherever it stands. See
/// <c>docs/mechanics/savegame.md</c>, section 35, and <c>unitstockpile.md</c>, section 9.
/// </summary>
public static class CSaveUnitStockpile
{
	public const string Key = "openhoi_unit_stockpile";

	/// <summary>The strength a brigade gets back for men alone.</summary>
	public const string EquipmentKey = "openhoi_equipment";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (!state.Rules.Enhanced)
		{
			return;
		}
		foreach (CCountry country in state.Countries)
		{
			if (country.StoredUnits.Count == 0)
			{
				continue;
			}
			writer.Begin(Key);
			writer.Quoted("tag", country.Tag.Value);
			foreach (CUnit unit in country.StoredUnits)
			{
				CSaveUnitWriter.Write(writer, state, unit);
			}
			writer.End();
		}
	}

	/// <summary>One block. Of no country known, it is reported and left out; so is a unit whose brigade's type is gone.</summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveUnitReader units, CSaveReport report)
	{
		string tag = node.Get("tag")?.Value?.Trim('"') ?? "";
		if (!CCountryTag.TryParse(tag, out CCountryTag owner) || state.Country(owner) is not { } country)
		{
			report.Unread("top", $"{Key}, of no country known: '{tag}'");
			return;
		}
		foreach (ClausewitzNode entry in node.Children)
		{
			if (entry.IsBlock && entry.Key is { } key && CSaveUnitReader.UnitKinds.TryGetValue(key, out EUnitKind kind)
				&& units.Read(entry, kind, country, parent: null, carriedBy: null, placed: false) is { SubUnits.Count: > 0 } unit)
			{
				// Its place among its country's units is a new unit's, as it would be with no load between.
				unit.ListOrder = long.MaxValue;
				country.StoredUnits.Add(unit);
			}
		}
	}
}
