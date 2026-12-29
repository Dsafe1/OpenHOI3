using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The scope of an event kept in an enhanced save, both ways: its country, its province and where it came from, each left
/// out where there is none (<c>docs/mechanics/savegame.md</c>, section 34). The state of chance is the caller's to write.
/// </summary>
internal static class CSaveEventScope
{
	public static void Write(CSaveTextWriter writer, CEventScope scope)
	{
		if (scope.Country is { } country)
		{
			writer.Quoted("country", country.Value);
		}
		if (scope.Province != 0)
		{
			writer.Int("province", scope.Province);
		}
		if (scope.FromCountry is { } from)
		{
			writer.Quoted("from", from.Value);
		}
		if (scope.FromProvince != 0)
		{
			writer.Int("from_province", scope.FromProvince);
		}
	}

	public static CEventScope Read(ClausewitzNode entry, uint seed)
	{
		return CEventScope.Start(Tag(entry, "country"), (int)CSaveValues.Whole(entry, "province"), Tag(entry, "from"),
			(int)CSaveValues.Whole(entry, "from_province"), seed);
	}

	/// <summary>The event of the number an entry gives, or null where the files have none.</summary>
	public static CEvent? Event(CGameState state, ClausewitzNode entry)
	{
		long id = CSaveValues.Whole(entry, "id");
		return state.Events.FirstOrDefault(each => each.Id == id);
	}

	public static CCountryTag? Tag(ClausewitzNode entry, string key)
	{
		return CCountryTag.TryParse(entry.Get(key)?.Value?.Trim('"'), out CCountryTag tag) ? tag : null;
	}
}
