using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// What "Random article" may lead to (<c>docs/mechanics/wiki.md</c>, section 5): an article of the playthrough - a war, a
/// campaign, a battle, a unit, a ship, an encirclement, a country, an event, a politician - and a commander who fought a
/// battle or a province a battle was fought at, so that the thousands of commanders never in battle and provinces nobody
/// fought over do not drown the rest. No list, category, index, search, redirect or disambiguation.
/// </summary>
public static class CWikiRandom
{
	public static bool Takes(CWikiRecord r, CWikiAddress address)
	{
		switch (address.Kind)
		{
			case EWikiKind.War or EWikiKind.Campaign or EWikiKind.Battle or EWikiKind.Unit or EWikiKind.Ship or EWikiKind.Pocket
				or EWikiKind.Country or EWikiKind.Event or EWikiKind.Minister:
				return true;
			case EWikiKind.Leader:
				return int.TryParse(address.Id, out int leader) && r.LeaderBattles(leader).Count > 0;
			case EWikiKind.Province:
				return int.TryParse(address.Id, out int province) && r.Book.FoughtAt().Contains(province);
			default:
				return false;
		}
	}
}
