using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Bearers of a name (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*): the units and ships that share a name,
/// told apart by their country and the year each was raised - on the disambiguation page, in that order, and in a hatnote
/// on each one's page ("This article is about the second British ship named HMS Exeter. For the others, see …").
/// </summary>
public static class CWikiNamesakes
{
	/// <summary>The other units of a unit's name now - those that held anything - in the order they were raised.</summary>
	public static List<int> Units(CWikiRecord r, int id)
	{
		string name = r.UnitName(id);
		int code = r.Record.Texts.Find(name);
		if (code == 0)
		{
			return new List<int>();
		}
		// A name told made or given, found by its text's number, then held to the name it has now.
		CPlaythroughTable created = r.T("unit_created"), renamed = r.T("unit_renamed");
		var found = new HashSet<int>();
		for (int row = 0; row < created.Count; row++)
		{
			if (created[row, CWikiRecord.C(created, "name")] == code)
			{
				found.Add(created[row, CWikiRecord.C(created, "unit")]);
			}
		}
		for (int row = 0; row < renamed.Count; row++)
		{
			if (renamed[row, CWikiRecord.C(renamed, "name")] == code)
			{
				found.Add(renamed[row, CWikiRecord.C(renamed, "unit")]);
			}
		}
		return found.Where(u => u == id || (r.HeldAny(u) && r.UnitName(u) == name)).OrderBy(u => Made(r, u)).ThenBy(u => u).ToList();
	}

	/// <summary>The ships of a ship's name, in the order they were raised.</summary>
	public static List<int> Ships(CWikiRecord r, int id)
	{
		(string name, _) = r.Brigade(id);
		int code = name.Length == 0 ? 0 : r.Record.Texts.Find(name);
		if (code == 0)
		{
			return new List<int>();
		}
		CPlaythroughTable brigades = r.T("brigade_created");
		var found = new List<(int Ship, long Hour)>();
		for (int row = 0; row < brigades.Count; row++)
		{
			if (brigades[row, CWikiRecord.C(brigades, "name")] == code && r.UnitKind(brigades[row, CWikiRecord.C(brigades, "unit")]) == EUnitKind.Navy)
			{
				found.Add((brigades[row, CWikiRecord.C(brigades, "brigade")], brigades.Hours[row]));
			}
		}
		return found.DistinctBy(f => f.Ship).OrderBy(f => f.Hour).ThenBy(f => f.Ship).Select(f => f.Ship).ToList();
	}

	/// <summary>When a unit was raised, as the record told it made.</summary>
	public static long Made(CWikiRecord r, int unit)
	{
		CPlaythroughTable created = r.T("unit_created");
		int row = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
		return row < 0 ? long.MaxValue : created.Hours[row];
	}

	/// <summary>When a ship was raised, and its country, as the record told it made.</summary>
	public static (long Hour, string Owner) ShipMade(CWikiRecord r, int ship)
	{
		CPlaythroughTable created = r.T("brigade_created");
		int row = created.Where(CWikiRecord.C(created, "brigade"), ship).FirstOrDefault(-1);
		return row < 0 ? (long.MaxValue, "") : (created.Hours[row], r.Text(created[row, CWikiRecord.C(created, "owner")]));
	}

	private static string OwnerOf(CWikiRecord r, int unit)
	{
		CPlaythroughTable created = r.T("unit_created");
		int row = created.Where(CWikiRecord.C(created, "unit"), unit).FirstOrDefault(-1);
		return row < 0 ? "" : r.Text(created[row, CWikiRecord.C(created, "owner")]);
	}

	/// <summary>"raised in 1939", or "in service at the start".</summary>
	private static string Raised(CWikiRecord r, long hour) => r.AtStart(hour)
		? r.Words.Text("WIKI_NAMESAKE_AT_START", "in service at the start")
		: r.Words.Text("WIKI_NAMESAKE_RAISED", "raised in $YEAR$", ("YEAR", CWikiRecord.DateOf(hour).Year.ToString(CultureInfo.InvariantCulture)));

	/// <summary>
	/// What tells a unit or ship from its namesakes on their disambiguation page: "a German division, raised in 1939, lost
	/// in 1941", "a British destroyer, in service at the start". Null for another kind of page.
	/// </summary>
	public static string? Describe(CWikiRecord r, CWikiAddress address, bool article = true)
	{
		CWikiWords w = r.Words;
		if (!int.TryParse(address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id))
		{
			return null;
		}
		// Lost: the year, and the last commander - what tells apart two of one name both in service at the start and lost alike.
		string lost(CWikiLoss? loss) => loss is null ? ""
			: w.Text("WIKI_NAMESAKE_LOST", ", lost in $YEAR$", ("YEAR", CWikiRecord.DateOf(loss.Hour).Year.ToString(CultureInfo.InvariantCulture)))
				+ (loss.Leader != 0 ? w.Text("WIKI_NAMESAKE_LAST_LED", ", last led by $LEADER$", ("LEADER", r.Leader(loss.Leader))) : "");
		string A(string adjective) => article ? w.A(adjective) + " " : "";
		if (address.Kind == EWikiKind.Unit)
		{
			string adjective = r.Adjective(OwnerOf(r, id)), what = CWikiUnitPage.KindName(w, r.UnitKind(id));
			return (A(adjective) + w.Text("WIKI_DESCRIBE_UNIT_RAISED", "$ADJ$ $KIND$, $RAISED$", ("ADJ", adjective), ("KIND", what),
				("RAISED", Raised(r, Made(r, id))))).Trim() + lost(r.Fallen.OfUnit(id));
		}
		if (address.Kind == EWikiKind.Ship)
		{
			(long hour, string owner) = ShipMade(r, id);
			string adjective = r.Adjective(owner), type = ShipKind(w, r.Brigade(id).Type);
			return (A(adjective) + w.Text("WIKI_DESCRIBE_SHIP_RAISED", "$ADJ$ $TYPE$, $RAISED$", ("ADJ", adjective), ("TYPE", type),
				("RAISED", Raised(r, hour)))).Trim() + lost(r.Fallen.OfShip(id));
		}
		return null;
	}

	/// <summary>
	/// A unit's or ship's hatnote where others bear its name: "This article is about the second German ship named Z 1. For
	/// the others, see Z 1 (disambiguation)." - its place among its own country's of the name where there are several, else
	/// its country and kind; nothing where the name is its own.
	/// </summary>
	public static void AddHatnote(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		if (!int.TryParse(page.Address.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id))
		{
			return;
		}
		bool ship = page.Address.Kind == EWikiKind.Ship;
		List<int> all = ship ? Ships(r, id) : Units(r, id);
		if (all.Count < 2)
		{
			return;
		}
		string name = ship ? r.ShipName(id) : r.UnitName(id);
		string owner = ship ? ShipMade(r, id).Owner : OwnerOf(r, id);
		string adjective = r.Adjective(owner);
		var ours = all.Where(x => (ship ? ShipMade(r, x).Owner : OwnerOf(r, x)) == owner && (ship || r.UnitKind(x) == r.UnitKind(id))).ToList();
		string what = ship
			? ShipKind(w, r.Brigade(id).Type)
			: CWikiUnitPage.KindName(w, r.UnitKind(id));
		// Its place among its own country's of the name - where they were raised one after another: two in service at the start
		// have no order, and are told by when they were raised and, lost, who last led them.
		bool ordered = ours.Count(x => r.AtStart(ship ? ShipMade(r, x).Hour : Made(r, x))) <= 1;
		string about = ours.Count > 1 && !ordered
			? w.Text("WIKI_NAMESAKE_THE_DESCRIBED", "the $DESCRIBED$", ("DESCRIBED", Describe(r, page.Address, article: false)!))
			: ours.Count > 1
			? w.Text(ship ? "WIKI_NAMESAKE_NTH_SHIP" : "WIKI_NAMESAKE_NTH_UNIT", ship ? "the $ORD$ $ADJ$ ship named $NAME$" : "the $ORD$ $ADJ$ $KIND$ named $NAME$",
				("ORD", w.Ordinal(ours.IndexOf(id) + 1).ToLowerInvariant()), ("ADJ", adjective), ("KIND", what), ("NAME", name))
			: w.Text("WIKI_NAMESAKE_THE", "the $ADJ$ $KIND$", ("ADJ", adjective), ("KIND", what));
		page.Hatnotes.Add(w.Runs(all.Count == 2 ? "WIKI_NAMESAKE_HATNOTE_ONE" : "WIKI_NAMESAKE_HATNOTE",
			all.Count == 2 ? "This article is about $ABOUT$. For the other, see $LINK$." : "This article is about $ABOUT$. For the others, see $LINK$.",
			("ABOUT", Plain(about)), ("LINK", new List<CWikiRun> { new(w.Text("WIKI_DISAMBIGUATION_LINK", "$NAME$ (disambiguation)", ("NAME", name)),
				new CWikiAddress(EWikiKind.Disambiguation, name)) })));
	}

	/// <summary>
	/// A ship's kind after its country's adjective: "ship of the type Le Provence" - the type as the game words it, never put
	/// in lower case, for a mod's may be a class's name or a plural - or "ship" where it has none.
	/// </summary>
	private static string ShipKind(CWikiWords w, string type) => type.Length == 0 ? w.Text("WIKI_SHIP_LOWER", "ship")
		: w.Text("WIKI_SHIP_OF_TYPE", "ship of the type $TYPE$", ("TYPE", Stories.CWikiGiantKillerPattern.TypeWord(w, type)));
}
