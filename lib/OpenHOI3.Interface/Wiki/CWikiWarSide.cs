using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A side of a war named as it stood at an hour (<c>docs/mechanics/wiki.md</c>, section 4, *War*): by its leader then
/// (<see cref="CWikiWarPage.SideLeader"/>), and by that leader's faction where it was in one - "the Allies", in the
/// faction's own name from the game's localisation - unless the other side's leader was in the same faction, two of one
/// faction at war being told apart by their countries. What a war's map, its course, a day's page, a paper and a video's
/// captions name a side by.
/// </summary>
public static class CWikiWarSide
{
	/// <summary>A side at an hour: its leader, and the faction it is named by; empty where it is named by its leader.</summary>
	public static (string Leader, string Faction) At(CWikiRecord r, int war, int side, long hour, ICollection<string>? passed = null)
	{
		string leader = CWikiWarPage.SideLeader(r, war, side, hour, passed);
		string faction = leader.Length > 0 ? FactionAt(r, leader, hour) : "";
		if (faction.Length > 0 && CWikiWarPage.SideLeader(r, war, 3 - side, hour) is { Length: > 0 } other && FactionAt(r, other, hour) == faction)
		{
			faction = "";
		}
		return (leader, faction);
	}

	/// <summary>
	/// The faction a country was in at an hour, its key: the last change of it by then (<c>faction</c>, told at a day's
	/// turn); before any, the first change's former faction; for a country the record never saw change, the game's now.
	/// Empty for none.
	/// </summary>
	public static string FactionAt(CWikiRecord r, string tag, long hour)
	{
		CPlaythroughTable t = r.Full("faction");
		int code = r.Record.Texts.Find(tag);
		if (code != 0)
		{
			int country = CWikiRecord.C(t, "country");
			List<int> before = t.Where(country, code, 0, hour + 1);
			if (before.Count > 0)
			{
				return r.Text(t[before[^1], CWikiRecord.C(t, "to")]);
			}
			List<int> after = t.Where(country, code);
			if (after.Count > 0)
			{
				return r.Text(t[after[0], CWikiRecord.C(t, "from")]);
			}
		}
		return r.State.Country(new CCountryTag(tag))?.Faction ?? "";
	}

	/// <summary>A faction's name as the game's localisation gives it; its key, untranslated, where none does.</summary>
	public static string FactionName(CWikiWords w, string faction) => w.Has(faction) ? w.Game(faction) : faction;

	/// <summary>A side as a sentence names whom one fought or joined: "the Allies", "Germany", "the United Kingdom".</summary>
	public static string Name(CWikiRecord r, (string Leader, string Faction) side) => side.Faction.Length > 0
		? r.Words.Text("WIKI_THE_FACTION", "the $F$", ("F", FactionName(r.Words, side.Faction)))
		: CWikiWarPage.NameText(r, side.Leader);

	/// <summary>The same in running text, a country's name a link.</summary>
	public static List<CWikiRun> NameRuns(CWikiRecord r, (string Leader, string Faction) side) => side.Faction.Length > 0
		? new List<CWikiRun> { CWikiRun.Plain(Name(r, side)) }
		: CWikiLinks.Prose(r, side.Leader);

	/// <summary>A side as a map's key and captions name it: "the Allies", or "Germany's side" for a leader in no faction.</summary>
	public static string Label(CWikiRecord r, (string Leader, string Faction) side) => side.Faction.Length > 0
		? Name(r, side)
		: r.Words.Text("WIKI_WAR_MAP_SIDE", "$C$'s side", ("C", CWikiWarPage.NameText(r, side.Leader)));

	/// <summary>
	/// A side as one joins the war on it, in running text: "the Allies' side" - a name ending in an s taking the
	/// apostrophe alone - or "Germany's side", its name a link.
	/// </summary>
	public static List<CWikiRun> Possessive(CWikiRecord r, (string Leader, string Faction) side)
	{
		if (side.Faction.Length == 0)
		{
			return r.Words.Runs("WIKI_COUNTRYS_SIDE", "$C$'s side", ("C", CWikiLinks.Prose(r, side.Leader)));
		}
		string name = FactionName(r.Words, side.Faction);
		return new List<CWikiRun> { CWikiRun.Plain(name.EndsWith('s') ? r.Words.Text("WIKI_FACTIONS_SIDE_S", "the $F$' side", ("F", name))
			: r.Words.Text("WIKI_FACTIONS_SIDE", "the $F$'s side", ("F", name))) };
	}
}
