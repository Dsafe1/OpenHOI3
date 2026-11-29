using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Ai;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The markers of allied objectives on the map, as the played country sees them: one at a province where it has a
/// record of being asked - its own flag, framed 3 where it has also asked others there, else 2 - or else where it has
/// asked others - the flag of the first of them in the countries' order, framed 1 where it asked more than one, else
/// 0. An emptied record of the first kind still shows its marker, as the original keeps one. See
/// <c>docs/mechanics/provinceview.md</c>, section 6.
/// </summary>
public static class CObjectiveMarkers
{
	public const int AskingOne = 0;
	public const int AskingSeveral = 1;
	public const int Asked = 2;
	public const int AskedAndAsking = 3;

	/// <summary>Every marker the player sees, by province id.</summary>
	public static List<CObjectiveMarker> Build(CGameState state, CCountryTag player)
	{
		IReadOnlyList<CAlliedObjective> asked = state.AlliedObjectives.RecordsAskedOf(player);
		IReadOnlyList<CAlliedObjective> asking = state.AlliedObjectives.RecordsAsking(player);
		var provinces = new SortedSet<int>(asked.Select(record => record.Province).Concat(asking.Select(record => record.Province)));
		Dictionary<CCountryTag, int>? order = null;
		var markers = new List<CObjectiveMarker>();
		foreach (int province in provinces)
		{
			int askingCount = asking.FirstOrDefault(record => record.Province == province)?.Countries.Count ?? 0;
			if (asked.Any(record => record.Province == province))
			{
				markers.Add(new CObjectiveMarker(province, player, askingCount > 0 ? AskedAndAsking : Asked));
				continue;
			}
			if (askingCount == 0)
			{
				continue;
			}
			order ??= state.Countries.Select((country, index) => (country.Tag, index)).ToDictionary(pair => pair.Tag, pair => pair.index);
			CCountryTag first = asking.First(record => record.Province == province).Countries
				.MinBy(country => order.GetValueOrDefault(country, int.MaxValue));
			markers.Add(new CObjectiveMarker(province, first, askingCount > 1 ? AskingSeveral : AskingOne));
		}
		return markers;
	}
}
