using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Where a unit's battles were fought, for its history (<c>docs/mechanics/wiki.md</c>, section 4, <i>Unit</i>): by the
/// country that owned each battle's province as the battle began - <c>province_owner</c>'s first change at or after that
/// hour, the country it changed from, else the owner now - each with how many and the years from its first to its last,
/// in the order of its first: "It fought 24 battles in Italy (1944–1950), 62 in the Soviet Union (1945–1949) and 8 in
/// the Netherlands (1949)." A battle at sea is "at sea", one in land of no country's "in land of no country".
/// </summary>
public static class CWikiBattleLands
{
	/// <summary>The owner of a province as an hour began, by its tag: "" for none.</summary>
	public static string OwnerAsBegan(CWikiRecord r, CPlaythroughTable owners, int province, long hour)
	{
		foreach (int row in owners.Where(CWikiRecord.C(owners, "province"), province))
		{
			if (owners.Hours[row] >= hour)
			{
				return r.Text(owners[row, CWikiRecord.C(owners, "from")]);
			}
		}
		return r.State.Province(province).Owner?.Value ?? "";
	}

	/// <summary>
	/// The sentence of where the battles were fought, each battle by its id; nothing for none. A place is a country's tag, or
	/// "~sea" for the sea and "" for land of no country.
	/// </summary>
	public static List<CWikiRun> Sentence(CWikiRecord r, IEnumerable<int> battles)
	{
		CWikiWords w = r.Words;
		// The whole record's changes: a battle is over by the day a page is read as of, and its province's owner then a fact.
		CPlaythroughTable owners = r.Full("province_owner");
		var places = new List<(string Place, int Battles, int First, int Last, long Start)>();
		foreach (int battle in battles.OrderBy(b => r.Eng(b).Start).ThenBy(b => b))
		{
			var e = r.Eng(battle);
			if (e.Province <= 0 || e.Province >= r.State.Provinces.Count)
			{
				continue;
			}
			string place = r.State.Province(e.Province).IsSea ? "~sea" : OwnerAsBegan(r, owners, e.Province, e.Start);
			int year = CWikiRecord.DateOf(e.Start).Year;
			int at = places.FindIndex(p => p.Place == place);
			if (at < 0)
			{
				places.Add((place, 1, year, year, e.Start));
			}
			else
			{
				places[at] = (place, places[at].Battles + 1, places[at].First, year, places[at].Start);
			}
		}
		if (places.Count == 0)
		{
			return new List<CWikiRun>();
		}
		List<CWikiRun> At((string Place, int Battles, int First, int Last, long Start) p) => p.Place switch
		{
			"~sea" => Plain(w.Text("WIKI_AT_SEA", "at sea")),
			"" => Plain(w.Text("WIKI_IN_NO_COUNTRY", "in land of no country")),
			_ => Join(Plain(w.Text("WIKI_IN", "in") + " "), Prose(r, p.Place)),
		};
		string Years((string Place, int Battles, int First, int Last, long Start) p) => p.First == p.Last
			? p.First.ToString(CultureInfo.InvariantCulture)
			: p.First.ToString(CultureInfo.InvariantCulture) + "–" + p.Last.ToString(CultureInfo.InvariantCulture);
		if (places.Count == 1)
		{
			var only = places[0];
			return only.Battles == 1
				? w.Runs("WIKI_UNIT_FOUGHT_ONE_IN", "It fought its one battle $WHERE$, in $YEARS$. ", ("WHERE", At(only)), ("YEARS", Plain(Years(only))))
				: w.Runs("WIKI_UNIT_FOUGHT_ALL_IN", "It fought all its battles $WHERE$ ($YEARS$). ", ("WHERE", At(only)), ("YEARS", Plain(Years(only))));
		}
		var items = new List<List<CWikiRun>>();
		for (int i = 0; i < places.Count; i++)
		{
			var p = places[i];
			// The first names the battles; the rest are counted alone: "24 battles in Italy (1944–1950), 62 in the Soviet Union (1945–1949)".
			string n = i == 0 ? w.Counted(p.Battles, "WIKI_N_BATTLES", "battle", "battles") : w.Count(p.Battles);
			items.Add(w.Runs("WIKI_UNIT_FOUGHT_PLACE", "$N$ $WHERE$ ($YEARS$)", ("N", Plain(n)), ("WHERE", At(p)), ("YEARS", Plain(Years(p)))));
		}
		return w.Runs("WIKI_UNIT_FOUGHT_PLACES", "It fought $LIST$. ", ("LIST", List(w, items)));
	}
}
