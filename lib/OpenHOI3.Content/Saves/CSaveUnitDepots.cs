using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// Whose the depots of the stockpile of units are, an enhanced save's: one block at the top with a province's number and
/// the country's tag for each. The building itself is among its province's. See <c>docs/mechanics/savegame.md</c>,
/// section 35, and <c>unitstockpile.md</c>, section 9.
/// </summary>
public static class CSaveUnitDepots
{
	public const string Key = "openhoi_unit_depots";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (!state.Rules.Enhanced || state.UnitDepots.Count == 0)
		{
			return;
		}
		writer.Begin(Key);
		foreach ((int province, CCountryTag country) in state.UnitDepots)
		{
			writer.Quoted(province.ToString(System.Globalization.CultureInfo.InvariantCulture), country.Value);
		}
		writer.End();
	}

	/// <summary>Each read back; one of no province or no country known is reported and left out.</summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		foreach (ClausewitzNode entry in node.Children)
		{
			if (int.TryParse(entry.Key, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int province)
				&& state.Province(province).Id != 0 && CCountryTag.TryParse(entry.Value?.Trim('"') ?? "", out CCountryTag tag)
				&& state.Country(tag) is not null)
			{
				state.UnitDepots[province] = tag;
			}
			else
			{
				report.Unread("top", $"{Key}: '{entry.Key} = {entry.Value}'");
			}
		}
	}
}
