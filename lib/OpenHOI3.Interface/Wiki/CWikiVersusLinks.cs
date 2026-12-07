using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The ways to the lists of two's battles (<see cref="CWikiVersusPage"/>, <c>docs/mechanics/wiki.md</c>, section 4, *The
/// record book*) from the pages they belong to, each a "See also": a battle's, to the battles between its two camps'
/// first countries and between its leading commanders; a list of two commanders' or two units' battles, to the battles
/// between their countries.
/// </summary>
public static class CWikiVersusLinks
{
	/// <summary>How many pairs of countries a battle's "See also" leads to at most.</summary>
	public const int PairsSeen = 4;

	/// <summary>
	/// A battle's "See also": the battles between each country of one camp and each of the other - one that stood in both
	/// left out - in the order its belligerents are named, up to <see cref="PairsSeen"/>; and between each camp's leading
	/// commander (<paramref name="leaders1"/>, <paramref name="leaders2"/>, the most involved first, as its infobox names
	/// them: <see cref="CWikiBattleCommanders"/>). Each list holds this battle too.
	/// </summary>
	public static void AddToBattle(CWikiRecord r, CWikiPage page, int battle, List<int> leaders1, List<int> leaders2)
	{
		var see = new CWikiList();
		List<string> one = r.CampCountries(battle, 1), two = r.CampCountries(battle, 2);
		var pairs = one.Where(x => x.Length > 0 && !two.Contains(x))
			.SelectMany(x => two.Where(y => y.Length > 0 && !one.Contains(y)).Select(y => (x, y))).Take(PairsSeen);
		foreach ((string x, string y) in pairs)
		{
			see.Items.Add(Item(r, 'C', x, y));
		}
		if (leaders1.Count > 0 && leaders2.Count > 0 && leaders1[0] != leaders2[0])
		{
			see.Items.Add(Item(r, 'L', leaders1[0].ToString(CultureInfo.InvariantCulture), leaders2[0].ToString(CultureInfo.InvariantCulture)));
		}
		Add(r, page, see);
	}

	/// <summary>
	/// A list of two commanders' or two units' battles: the battles between their countries, each as it stood at their first
	/// meeting (<paramref name="first"/>), where the two were of different countries.
	/// </summary>
	public static void AddToVersus(CWikiRecord r, CWikiPage page, char kind, string one, string other, long first)
	{
		if (kind == 'C')
		{
			return;
		}
		string Of(string id) => kind == 'L'
			? CWikiAsOf.LeaderCountryAt(r, int.Parse(id, CultureInfo.InvariantCulture), first)
			: CWikiCountryTrivia.OwnerAt(r, int.Parse(id, CultureInfo.InvariantCulture), first);
		string x = Of(one), y = Of(other);
		var see = new CWikiList();
		if (x.Length > 0 && y.Length > 0 && x != y)
		{
			see.Items.Add(Item(r, 'C', x, y));
		}
		Add(r, page, see);
	}

	private static List<CWikiRun> Item(CWikiRecord r, char kind, string one, string other) =>
		new() { new CWikiRun(CWikiVersusPage.Title(r, kind, one, other), CWikiVersusPage.Address(kind, one, other)) };

	private static void Add(CWikiRecord r, CWikiPage page, CWikiList see)
	{
		if (see.Items.Count == 0)
		{
			return;
		}
		var section = new CWikiSection(r.Words.Text("WIKI_SECTION_SEE_ALSO", "See also"));
		section.Blocks.Add(new CWikiBlock { List = see });
		page.Sections.Add(section);
	}
}
